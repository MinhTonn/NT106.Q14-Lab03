using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab03_Bai06
{
    public partial class ClientForm : Form
    {
        private TcpClient _client;
        private NetworkStream _ns;
        private CancellationTokenSource _cts;

        public ClientForm()
        {
            InitializeComponent();
            btnDisconnect.Enabled = false;
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            var username = txtUser.Text.Trim();
            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("Enter username");
                return;
            }

            // Lấy Host + Port người dùng nhập
            string host = txtHost.Text.Trim();
            if (string.IsNullOrWhiteSpace(host))
            {
                MessageBox.Show("Enter host address");
                return;
            }

            if (!int.TryParse(txtPort.Text.Trim(), out int port))
            {
                MessageBox.Show("Invalid port number!");
                return;
            }

            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(host, port);

                _ns = _client.GetStream();
                _cts = new CancellationTokenSource();

                // Gửi LOGIN
                await SendRawAsync($"LOGIN|{username}\n");

                // Bắt đầu nhận dữ liệu
                _ = Task.Run(() => ReceiveLoop(_cts.Token));

                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connect error: " + ex.Message);
            }
        }

        private async Task ReceiveLoop(CancellationToken token)
        {
            var buffer = new byte[8192];
            var sb = new StringBuilder();

            try
            {
                while (!token.IsCancellationRequested && _client?.Connected == true)
                {
                    int read = await _ns.ReadAsync(buffer, 0, buffer.Length, token);
                    if (read == 0) break;

                    sb.Append(Encoding.UTF8.GetString(buffer, 0, read));
                    if (!sb.ToString().Contains("\n")) continue;

                    var lines = sb.ToString().Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var raw in lines)
                    {
                        HandleServerMessage(raw.Trim());
                    }
                    sb.Clear();
                }
            }
            catch
            {
                // Ngắt kết nối
            }
            finally
            {
                SafeUI(() =>
                {
                    btnConnect.Enabled = true;
                    btnDisconnect.Enabled = false;
                });
            }
        }

        private void HandleServerMessage(string msg)
        {
            var parts = msg.Split(new[] { '|' }, 4);
            var cmd = parts[0];

            switch (cmd)
            {
                case "LOGIN_OK":
                    SafeUI(() => rtbChat.AppendText("[System] Login OK\r\n"));
                    break;

                case "LOGIN_FAIL":
                    var reason = parts.Length >= 2 ? parts[1] : "unknown";
                    SafeUI(() => MessageBox.Show("Login failed: " + reason));
                    break;

                case "USER_LIST":
                    var names = parts.Length >= 2 ? parts[1] : "";
                    SafeUI(() =>
                    {
                        lstUsers.Items.Clear();
                        if (!string.IsNullOrEmpty(names))
                        {
                            foreach (var n in names.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                                lstUsers.Items.Add(n);
                        }
                    });
                    break;

                case "MSG_ALL":
                    if (parts.Length >= 3)
                    {
                        var from = parts[1];
                        var text = parts[2];
                        SafeUI(() => rtbChat.AppendText($"{from}: {text}\r\n"));
                    }
                    break;

                case "MSG_PM":
                    if (parts.Length >= 3)
                    {
                        var from = parts[1];
                        var text = parts[2];
                        SafeUI(() => rtbChat.AppendText($"[PM] {from}: {text}\r\n"));
                    }
                    break;

                case "IMG_ALL":
                case "IMG_PM":
                    {
                        var pr = msg.Split(new[] { '|' }, 4);
                        if (pr.Length >= 4)
                        {
                            var from = pr[1];
                            var filename = pr[2];
                            var base64 = pr[3];
                            SaveAndShowFile(base64, filename, from, cmd == "IMG_PM");
                        }
                    }
                    break;

                case "FILE_ALL":
                case "FILE_PM":
                    {
                        var pr = msg.Split(new[] { '|' }, 4);
                        if (pr.Length >= 4)
                        {
                            var from = pr[1];
                            var filename = pr[2];
                            var base64 = pr[3];
                            SaveAndShowFile(base64, filename, from, cmd == "FILE_PM");
                        }
                    }
                    break;
            }
        }

        private void SaveAndShowFile(string base64, string filename, string from, bool isPrivate)
        {
            try
            {
                var bytes = Convert.FromBase64String(base64);
                var safe = MakeSafeFilename(filename);
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "ChatDownloads");
                Directory.CreateDirectory(folder);
                var path = Path.Combine(folder, $"{DateTime.Now:yyyyMMddHHmmss}_{safe}");
                File.WriteAllBytes(path, bytes);

                SafeUI(() =>
                {
                    if (IsImageFile(safe))
                        rtbChat.AppendText($"[{(isPrivate ? "PM" : "ALL")}] {from} sent image saved: {path}\r\n");
                    else
                        rtbChat.AppendText($"[{(isPrivate ? "PM" : "ALL")}] {from} sent file: {path}\r\n");
                });
            }
            catch (Exception ex)
            {
                SafeUI(() => rtbChat.AppendText("[Error] Save file: " + ex.Message + "\r\n"));
            }
        }

        private static bool IsImageFile(string name)
        {
            var ext = Path.GetExtension(name).ToLower();
            return ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".bmp" || ext == ".gif";
        }

        private static string MakeSafeFilename(string name)
        {
            foreach (var c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            var text = txtMessage.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            var from = txtUser.Text.Trim();

            if (rbPrivate.Checked)
            {
                if (lstUsers.SelectedItem == null)
                {
                    MessageBox.Show("Select a user to PM");
                    return;
                }

                var to = lstUsers.SelectedItem.ToString();
                await SendRawAsync($"MSG_PM|{from}|{to}|{text}\n");
                SafeUI(() => rtbChat.AppendText($"[PM to {to}] {from}: {text}\r\n"));
            }
            else
            {
                await SendRawAsync($"MSG_ALL|{from}|{text}\n");
                SafeUI(() => rtbChat.AppendText($"[Me] {from}: {text}\r\n"));
            }

            txtMessage.Clear();
        }

        private async void btnSendImage_Click(object sender, EventArgs e)
        {
            if (lstUsers.SelectedItem == null && rbPrivate.Checked)
            {
                MessageBox.Show("Select user to send private image");
                return;
            }

            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                var bytes = File.ReadAllBytes(ofd.FileName);
                var base64 = Convert.ToBase64String(bytes);
                var filename = Path.GetFileName(ofd.FileName);
                var from = txtUser.Text.Trim();

                if (rbPrivate.Checked)
                {
                    var to = lstUsers.SelectedItem.ToString();
                    await SendRawAsync($"IMG_PM|{from}|{to}|{filename}|{base64}\n");
                    SafeUI(() => rtbChat.AppendText($"[You -> {to}] sent image {filename}\r\n"));
                }
                else
                {
                    await SendRawAsync($"IMG_ALL|{from}|{filename}|{base64}\n");
                    SafeUI(() => rtbChat.AppendText($"[You] sent image {filename}\r\n"));
                }
            }
        }

        private async void btnSendFile_Click(object sender, EventArgs e)
        {
            if (lstUsers.SelectedItem == null && rbPrivate.Checked)
            {
                MessageBox.Show("Select user to send private file");
                return;
            }

            using (var ofd = new OpenFileDialog())
            {
                ofd.Filter = "Text files|*.txt";
                if (ofd.ShowDialog() != DialogResult.OK) return;

                var bytes = File.ReadAllBytes(ofd.FileName);
                var base64 = Convert.ToBase64String(bytes);
                var filename = Path.GetFileName(ofd.FileName);
                var from = txtUser.Text.Trim();

                if (rbPrivate.Checked)
                {
                    var to = lstUsers.SelectedItem.ToString();
                    await SendRawAsync($"FILE_PM|{from}|{to}|{filename}|{base64}\n");
                    SafeUI(() => rtbChat.AppendText($"[You -> {to}] sent file {filename}\r\n"));
                }
                else
                {
                    await SendRawAsync($"FILE_ALL|{from}|{filename}|{base64}\n");
                    SafeUI(() => rtbChat.AppendText($"[You] sent file {filename}\r\n"));
                }
            }
        }

        private async Task SendRawAsync(string s)
        {
            if (_ns == null) return;

            var b = Encoding.UTF8.GetBytes(s);
            try
            {
                await _ns.WriteAsync(b, 0, b.Length);
            }
            catch
            {
                SafeUI(() =>
                {
                    btnConnect.Enabled = true;
                    btnDisconnect.Enabled = false;
                });
            }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                _cts?.Cancel();
                _ns?.Close();
                _client?.Close();
            }
            catch { }
            finally
            {
                btnConnect.Enabled = true;
                btnDisconnect.Enabled = false;
            }
        }

        private void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                _cts?.Cancel();
                _ns?.Close();
                _client?.Close();
            }
            catch { }
        }

        private void SafeUI(Action a)
        {
            if (InvokeRequired)
                Invoke(a);
            else a();
        }

        private void ClientForm_Load(object sender, EventArgs e)
        {

        }
    }
}
