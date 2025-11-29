using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace Lab03_Bai05
{
    public partial class ServerForm : Form
    {
        private TcpListener _listener;
        private bool _running;
        private readonly ConcurrentDictionary<TcpClient, string> _clients = new ConcurrentDictionary<TcpClient, string>();
        private readonly FoodsRepository _repo;
        private CancellationTokenSource _cts;

        private const int Port = 9000;

        public ServerForm()
        {
            InitializeComponent();
            _repo = new FoodsRepository("Server=LEGION-5-PRO\\SQLEXPRESS;Database=FoodDb;Trusted_Connection=True;");
            btnStop.Enabled = false;
        }

        private void ServerForm_Load(object sender, EventArgs e)
        {
            // Initialization code if needed
        }

        //====================================================
        // LOGGING
        //====================================================
        private void Log(string s)
        {
            if (InvokeRequired)
                Invoke(new Action(() => txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n")));
            else
                txtLog.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n");
        }

        private void UpdateClientList()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(UpdateClientList));
                return;
            }
            lstClients.Items.Clear();
            foreach (var kv in _clients)
                lstClients.Items.Add(kv.Value);
        }

        //====================================================
        // START / STOP SERVER
        //====================================================
        private void btnStart_Click(object sender, EventArgs e)
        {
            if (_running) return;

            _cts = new CancellationTokenSource();
            _listener = new TcpListener(IPAddress.Any, Port);
            _listener.Start();
            _running = true;

            btnStart.Enabled = false;
            btnStop.Enabled = true;

            Log($"Server started on port {Port}");
            _ = AcceptLoop(_cts.Token);
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            StopServer();
        }

        private void StopServer()
        {
            if (!_running) return;

            _cts.Cancel();
            _running = false;

            try { _listener.Stop(); } catch { }

            foreach (var c in _clients.Keys)
            {
                try { c.Close(); } catch { }
            }

            _clients.Clear();
            UpdateClientList();

            btnStart.Enabled = true;
            btnStop.Enabled = false;
            Log("Server stopped.");
        }

        //====================================================
        // ACCEPT CLIENT
        //====================================================
        private async Task AcceptLoop(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var tcp = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    var endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";

                    _clients[tcp] = endpoint;
                    Log($"Client connected: {endpoint}");
                    UpdateClientList();

                    // Handle client in background
                    _ = Task.Run(() => HandleClientAsync(tcp, token));
                }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    Log("Accept error: " + ex.Message);
                }
            }
        }

        //====================================================
        // CLIENT HANDLING
        //====================================================
        private async Task HandleClientAsync(TcpClient tcp, CancellationToken token)
        {
            var ns = tcp.GetStream();
            var endpoint = tcp.Client.RemoteEndPoint?.ToString() ?? "unknown";

            // Send list immediately when connected
            await SendAllFoodsToClientAsync(ns);

            var buffer = new byte[8192];

            try
            {
                while (!token.IsCancellationRequested && tcp.Connected)
                {
                    var sb = new StringBuilder();
                    int bytesRead;

                    do
                    {
                        bytesRead = await ns.ReadAsync(buffer, 0, buffer.Length, token);
                        if (bytesRead == 0) throw new Exception("Disconnected");

                        sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
                    }
                    while (!sb.ToString().Contains("\n"));

                    var raw = sb.ToString();
                    var lines = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var line in lines)
                    {
                        ProcessClientCommand(line.Trim(), tcp);
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"Client {endpoint} disconnected: {ex.Message}");
            }
            finally
            {
                _clients.TryRemove(tcp, out _);
                try { tcp.Close(); } catch { }
                UpdateClientList();
            }
        }

        //====================================================
        // PROCESS COMMAND
        //====================================================
        private void ProcessClientCommand(string cmdLine, TcpClient origin)
        {
            try
            {
                var parts = cmdLine.Split(new[] { '|' }, 3);
                var cmd = parts[0];

                switch (cmd)
                {
                    case "GET_ALL":
                        Log($"GET_ALL from {_clients[origin]}");
                        SendAllFoodsToClientAsync(origin.GetStream());
                        break;

                    case "ADD":
                        HandleAdd(parts, origin);
                        break;

                    case "REMOVE":
                        HandleRemove(parts);
                        break;

                    case "RANDOM":
                        HandleRandomGlobal(origin);
                        break;

                    case "RANDOM_SELF":
                        HandleRandomSelf(origin, parts.Length >= 2 ? parts[1] : "");
                        break;
                }
            }
            catch (Exception ex)
            {
                Log("ProcessClientCommand error: " + ex.Message);
            }
        }

        //====================================================
        // COMMAND HANDLERS
        //====================================================
        private void HandleAdd(string[] parts, TcpClient origin)
        {
            var foodName = parts.Length >= 2 ? parts[1] : "";
            var createdBy = parts.Length >= 3 ? parts[2] : _clients[origin];

            if (!string.IsNullOrWhiteSpace(foodName))
            {
                _repo.AddFood(foodName, createdBy);
                Log($"Added '{foodName}' by {createdBy}");
                BroadcastAllFoods();
            }
        }

        private void HandleRemove(string[] parts)
        {
            if (parts.Length >= 2 && int.TryParse(parts[1], out int id))
            {
                _repo.RemoveFood(id);
                Log($"Removed Id={id}");
                BroadcastAllFoods();
            }
        }

        private void HandleRandomGlobal(TcpClient origin)
        {
            var list = _repo.GetAllFoods();
            if (list.Count == 0)
            {
                SendString(origin.GetStream(), "RANDOM_RESULT|Danh sách trống!\n");
                return;
            }

            var rnd = new Random();
            var pick = list[rnd.Next(list.Count)];

            SendString(origin.GetStream(), $"RANDOM_RESULT|{pick.FoodName}\n");
        }

        private void HandleRandomSelf(TcpClient origin, string creator)
        {
            var list = _repo.GetFoodsByCreator(creator);
            if (list.Count == 0)
            {
                SendString(origin.GetStream(), "RANDOM_RESULT|Bạn chưa thêm món nào!\n");
                return;
            }

            var rnd = new Random();
            var pick = list[rnd.Next(list.Count)];

            SendString(origin.GetStream(), $"RANDOM_RESULT|{pick.FoodName}\n");
        }

        //====================================================
        // SEND / BROADCAST
        //====================================================
        private Task SendAllFoodsToClientAsync(System.IO.Stream stream)
        {
            var list = _repo.GetAllFoods();
            var json = JsonConvert.SerializeObject(list);
            return SendString(stream, "UPDATE_ALL|" + json + "\n");
        }

        private void BroadcastAllFoods()
        {
            var list = _repo.GetAllFoods();
            var json = JsonConvert.SerializeObject(list);
            var msg = Encoding.UTF8.GetBytes("UPDATE_ALL|" + json + "\n");

            foreach (var c in _clients.Keys)
            {
                try
                {
                    c.GetStream().Write(msg, 0, msg.Length);
                }
                catch { }
            }
        }

        private Task SendString(System.IO.Stream stream, string s)
        {
            try
            {
                var bytes = Encoding.UTF8.GetBytes(s);
                return stream.WriteAsync(bytes, 0, bytes.Length);
            }
            catch
            {
                return Task.CompletedTask;
            }
        }

        private void ServerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopServer();
        }
    }
}
