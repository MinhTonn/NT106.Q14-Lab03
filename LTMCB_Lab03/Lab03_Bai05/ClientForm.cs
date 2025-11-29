using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;

namespace Lab03_Bai05
{
    public partial class ClientForm : Form
    {
        private TcpClient _client;
        private NetworkStream _ns;
        private CancellationTokenSource _cts;
        private readonly List<FoodDto> _foods = new List<FoodDto>();

        public ClientForm()
        {
            InitializeComponent();
            btnDisconnect.Enabled = false;
            lblStatus.Text = "Disconnected";
        }

        // ================================================================
        // KẾT NỐI SERVER
        // ================================================================
        private async void btnConnect_Click(object sender, EventArgs e)
        {
            if (_client != null && _client.Connected) return;

            try
            {
                string host = txtHost.Text.Trim();
                int port = int.Parse(txtPort.Text.Trim());

                _client = new TcpClient();
                await _client.ConnectAsync(host, port);

                _ns = _client.GetStream();
                _cts = new CancellationTokenSource();

                // Start background receiving
                _ = Task.Run(() => ReceiveLoop(_cts.Token));

                UpdateUIConnected();

                // Request all foods
                await SendAsync("GET_ALL|\n");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connect error: " + ex.Message);
                UpdateUIDisconnected();
            }
        }

        // ================================================================
        // VÒNG LẶP NHẬN DỮ LIỆU
        // ================================================================
        private async Task ReceiveLoop(CancellationToken token)
        {
            byte[] buffer = new byte[8192];

            try
            {
                while (!token.IsCancellationRequested && _client?.Connected == true)
                {
                    StringBuilder sb = new StringBuilder();
                    int bytesRead;

                    do
                    {
                        bytesRead = await _ns.ReadAsync(buffer, 0, buffer.Length, token);
                        if (bytesRead == 0)
                            throw new Exception("Server disconnected.");

                        sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
                    }
                    while (!sb.ToString().Contains("\n"));

                    string raw = sb.ToString();
                    string[] lines = raw.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (string line in lines)
                        HandleServer(line.Trim());
                }
            }
            catch
            {
                SafeInvoke(UpdateUIDisconnected);
            }
        }

        // ================================================================
        // XỬ LÝ MESSAGE TỪ SERVER
        // ================================================================
        private void HandleServer(string msg)
        {
            var parts = msg.Split(new[] { '|' }, 2);
            string cmd = parts[0];

            switch (cmd)
            {
                case "UPDATE_ALL":
                    if (parts.Length >= 2)
                    {
                        var list = JsonConvert.DeserializeObject<List<FoodDto>>(parts[1]);

                        _foods.Clear();
                        _foods.AddRange(list);

                        SafeInvoke(UpdateListBox);
                    }
                    break;

                case "RANDOM_RESULT":
                    string result = (parts.Length >= 2) ? parts[1] : "";
                    SafeInvoke(() => txtResult.Text = result);
                    break;
            }
        }

        // ================================================================
        // UPDATE LISTBOX
        // ================================================================
        private void UpdateListBox()
        {
            listBoxFoods.DataSource = null;
            listBoxFoods.DataSource = new List<FoodDto>(_foods);
            listBoxFoods.DisplayMember = "FoodName";
            listBoxFoods.ValueMember = "Id";
        }

        // ================================================================
        // THÊM MÓN
        // ================================================================
        private async void btnAdd_Click(object sender, EventArgs e)
        {
            if (!_client?.Connected ?? true)
            {
                MessageBox.Show("Chưa kết nối!");
                return;
            }

            string name = txtNewFood.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Nhập tên món!");
                return;
            }

            string by = _client.Client.LocalEndPoint.ToString();
            await SendAsync($"ADD|{name}|{by}\n");

            txtNewFood.Clear();
        }

        // ================================================================
        // XÓA MÓN
        // ================================================================
        private async void btnRemove_Click(object sender, EventArgs e)
        {
            if (listBoxFoods.SelectedItem == null)
            {
                MessageBox.Show("Hãy chọn món cần xóa!");
                return;
            }

            var dto = (FoodDto)listBoxFoods.SelectedItem;
            await SendAsync($"REMOVE|{dto.Id}\n");
        }

        // ================================================================
        // RANDOM
        // ================================================================
        private async void btnRandom_Click(object sender, EventArgs e)
        {
            if (rbSelf.Checked)
            {
                string ip = _client.Client.LocalEndPoint.ToString();
                await SendAsync($"RANDOM_SELF|{ip}\n");
            }
            else
            {
                await SendAsync("RANDOM|\n");
            }
        }

        // ================================================================
        // GỬI DỮ LIỆU
        // ================================================================
        private async Task SendAsync(string s)
        {
            if (_ns == null) return;

            byte[] bytes = Encoding.UTF8.GetBytes(s);

            try
            {
                await _ns.WriteAsync(bytes, 0, bytes.Length);
            }
            catch
            {
                SafeInvoke(UpdateUIDisconnected);
            }
        }

        // ================================================================
        // NGẮT KẾT NỐI
        // ================================================================
        private void btnDisconnect_Click(object sender, EventArgs e) => Disconnect();

        private void Disconnect()
        {
            try
            {
                _cts?.Cancel();
                _ns?.Close();
                _client?.Close();
            }
            catch { }

            UpdateUIDisconnected();
        }

        private void ClientForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            Disconnect();
        }

        // ================================================================
        // UI UPDATE
        // ================================================================
        private void UpdateUIConnected()
        {
            btnConnect.Enabled = false;
            btnDisconnect.Enabled = true;
            lblStatus.Text = "Connected";
        }

        private void UpdateUIDisconnected()
        {
            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            lblStatus.Text = "Disconnected";
        }

        private void SafeInvoke(Action a)
        {
            if (InvokeRequired) Invoke(a);
            else a();
        }

        private void ClientForm_Load(object sender, EventArgs e) { }
    }

    // DTO
    public class FoodDto
    {
        public int Id { get; set; }
        public string FoodName { get; set; }
        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; }
        public override string ToString() => FoodName;
    }
}
