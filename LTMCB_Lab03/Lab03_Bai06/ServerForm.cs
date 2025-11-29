using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab03_Bai06
{
    public partial class ServerForm : Form
    {
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private readonly ConcurrentDictionary<string, TcpClient> _users = new ConcurrentDictionary<string, TcpClient>();
        private readonly ConcurrentDictionary<TcpClient, string> _clientToUser = new ConcurrentDictionary<TcpClient, string>();
        private int Port = 9000;

        public ServerForm()
        {
            InitializeComponent();
            btnStop.Enabled = false;
        }

        private void Log(string s)
        {
            if (InvokeRequired) Invoke(new Action(() => txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n")));
            else txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n");
        }

        private void UpdateUserListUI()
        {
            if (InvokeRequired) { Invoke(new Action(UpdateUserListUI)); return; }
            lstClients.Items.Clear();
            foreach (var name in _users.Keys) lstClients.Items.Add(name);
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            _cts = new CancellationTokenSource();
            if (!int.TryParse(txtPort.Text.Trim(), out Port))
            {
                MessageBox.Show("Port không hợp lệ!");
                return;
            }

            _listener = new TcpListener(IPAddress.Any, Port);
            _listener.Start();
            btnStart.Enabled = false;
            btnStop.Enabled = true;
            Log($"Server started on port {Port}.");
            _ = Task.Run(() => AcceptLoop(_cts.Token));
        }

        private void btnStop_Click(object sender, EventArgs e) => StopServer();

        private void StopServer()
        {
            try { _cts?.Cancel(); _listener?.Stop(); } catch { }
            foreach (var kv in _users) { try { kv.Value.Close(); } catch { } }
            _users.Clear();
            _clientToUser.Clear();
            UpdateUserListUI();
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            Log("Server stopped.");
        }

        private async Task AcceptLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    Log($"Incoming connection from {client.Client.RemoteEndPoint}");
                    _ = Task.Run(() => HandleClient(client, token));
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex) { Log("Accept error: " + ex.Message); }
            }
        }

        private async Task HandleClient(TcpClient client, CancellationToken token)
        {
            var ns = client.GetStream();
            var buffer = new byte[8192];
            var sb = new StringBuilder();

            try
            {
                // Expect client to send LOGIN|username\n as first message
                while (!token.IsCancellationRequested && client.Connected)
                {
                    int read = await ns.ReadAsync(buffer, 0, buffer.Length, token);
                    if (read == 0) break;
                    sb.Append(Encoding.UTF8.GetString(buffer, 0, read));
                    if (!sb.ToString().Contains("\n")) continue;

                    var lines = sb.ToString().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var raw in lines)
                    {
                        var msg = raw.Trim();
                        if (string.IsNullOrEmpty(msg)) continue;

                        // If client not logged: process LOGIN
                        if (!_clientToUser.ContainsKey(client))
                        {
                            if (msg.StartsWith("LOGIN|"))
                            {
                                var uname = msg.Substring(6).Trim();
                                if (string.IsNullOrEmpty(uname))
                                {
                                    await SendToClient(ns, "LOGIN_FAIL|empty\n");
                                    client.Close();
                                    return;
                                }

                                if (_users.ContainsKey(uname))
                                {
                                    await SendToClient(ns, "LOGIN_FAIL|taken\n");
                                    client.Close();
                                    return;
                                }

                                // register
                                _users[uname] = client;
                                _clientToUser[client] = uname;
                                Log($"User logged in: {uname}");
                                await SendToClient(ns, "LOGIN_OK|\n");

                                // broadcast user list update
                                BroadcastUserList();
                                UpdateUserListUI();
                            }
                            else
                            {
                                // expect login first
                                await SendToClient(ns, "LOGIN_FAIL|need_login\n");
                                client.Close();
                                return;
                            }
                        }
                        else
                        {
                            // already logged in: handle messages (format explained)
                            await ProcessMessage(msg, client);
                        }
                    }

                    sb.Clear();
                }
            }
            catch (Exception ex)
            {
                // ignore for disconnect
                Log($"Client error: {ex.Message}");
            }
            finally
            {
                // cleanup on disconnect
                if (_clientToUser.TryRemove(client, out var removedName))
                {
                    _users.TryRemove(removedName, out _);
                    Log($"User disconnected: {removedName}");
                    BroadcastUserList();
                    UpdateUserListUI();
                }
                try { client.Close(); } catch { }
            }
        }

        private async Task ProcessMessage(string msg, TcpClient fromClient)
        {
            // messages are pipe-separated; we don't trust payload length here
            // formats:
            // MSG_ALL|from|text
            // MSG_PM|from|to|text
            // IMG_ALL|from|filename|base64
            // IMG_PM|from|to|filename|base64
            // FILE_ALL|from|filename|base64
            // FILE_PM|from|to|filename|base64

            await Task.Yield(); // Ensures the method is truly asynchronous

            try
            {
                var parts = msg.Split(new[] { '|' });
                if (parts.Length == 0) return;
                var cmd = parts[0];

                switch (cmd)
                {
                    case "MSG_ALL":
                        if (parts.Length >= 3)
                        {
                            var from = parts[1];
                            var text = string.Join("|", parts, 2, parts.Length - 2);
                            Broadcast($"MSG_ALL|{from}|{text}\n");
                            Log($"[ALL] {from}: {text}");
                        }
                        break;

                    case "MSG_PM":
                        if (parts.Length >= 4)
                        {
                            var from = parts[1];
                            var to = parts[2];
                            var text = string.Join("|", parts, 3, parts.Length - 3);
                            SendPrivate(to, $"MSG_PM|{from}|{text}\n");
                            Log($"[PM] {from} -> {to}: {text}");
                        }
                        break;

                    case "IMG_ALL":
                        if (parts.Length >= 4)
                        {
                            var from = parts[1];
                            var filename = parts[2];
                            var base64 = string.Join("|", parts, 3, parts.Length - 3);
                            Broadcast($"IMG_ALL|{from}|{filename}|{base64}\n");
                            Log($"[IMG_ALL] {from} sent {filename} (len {base64.Length})");
                        }
                        break;

                    case "IMG_PM":
                        if (parts.Length >= 5)
                        {
                            var from = parts[1];
                            var to = parts[2];
                            var filename = parts[3];
                            var base64 = string.Join("|", parts, 4, parts.Length - 4);
                            SendPrivate(to, $"IMG_PM|{from}|{filename}|{base64}\n");
                            Log($"[IMG_PM] {from} -> {to}: {filename} (len {base64.Length})");
                        }
                        break;

                    case "FILE_ALL":
                        if (parts.Length >= 4)
                        {
                            var from = parts[1];
                            var filename = parts[2];
                            var base64 = string.Join("|", parts, 3, parts.Length - 3);
                            Broadcast($"FILE_ALL|{from}|{filename}|{base64}\n");
                            Log($"[FILE_ALL] {from} sent {filename} (len {base64.Length})");
                        }
                        break;

                    case "FILE_PM":
                        if (parts.Length >= 5)
                        {
                            var from = parts[1];
                            var to = parts[2];
                            var filename = parts[3];
                            var base64 = string.Join("|", parts, 4, parts.Length - 4);
                            SendPrivate(to, $"FILE_PM|{from}|{filename}|{base64}\n");
                            Log($"[FILE_PM] {from} -> {to}: {filename} (len {base64.Length})");
                        }
                        break;

                    default:
                        Log("Unknown cmd: " + msg);
                        break;
                }
            }
            catch (Exception ex)
            {
                Log("ProcessMessage error: " + ex.Message);
            }
        }

        private void Broadcast(string message)
        {
            var bytes = Encoding.UTF8.GetBytes(message);
            foreach (var kv in _users)
            {
                try
                {
                    var ns = kv.Value.GetStream();
                    ns.Write(bytes, 0, bytes.Length);
                }
                catch { /* ignore per-client error */ }
            }
        }

        private void BroadcastUserList()
        {
            var names = string.Join(",", _users.Keys);
            Broadcast($"USER_LIST|{names}\n");
        }

        private void SendPrivate(string toUser, string message)
        {
            if (_users.TryGetValue(toUser, out var client))
            {
                try
                {
                    var ns = client.GetStream();
                    var b = Encoding.UTF8.GetBytes(message);
                    ns.Write(b, 0, b.Length);
                }
                catch { }
            }
        }

        private async Task SendToClient(NetworkStream ns, string message)
        {
            try
            {
                var b = Encoding.UTF8.GetBytes(message);
                await ns.WriteAsync(b, 0, b.Length);
            }
            catch { }
        }

        private void ServerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopServer();
        }

        private void ServerForm_Load(object sender, EventArgs e)
        {

        }
    }
}
