using System;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Remoting.Messaging;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Lab03_Bai03
{
    public partial class Client : Form
    {
        private TcpClient tcpClient;
        private NetworkStream clientStream;
        private const int DEFAULT_PORT = 8080;

        public Client()
        {
            InitializeComponent();
            this.btnConnect.Click += new System.EventHandler(this.BtnConnect_Click);
            this.btnSend.Click += new System.EventHandler(this.BtnSend_Click);
            this.btnDisconnect.Click += new System.EventHandler(this.BtnDisconnect_Click);
            this.Load += Lab03_Bai03_client_Load;
            this.FormClosing += Lab03_Bai03_client_FormClosing;
        }

        private void Lab03_Bai03_client_Load(object sender, EventArgs e)
        {
            // Thiết lập ListView
            lvLogClient.View = View.Details;
            lvLogClient.Columns.Clear();
            lvLogClient.Columns.Add("Time", 120);
            lvLogClient.Columns.Add("Message", 600);

            // Thiết lập giá trị mặc định
            tbIP.Text = "127.0.0.1";
            tbPort.Text = DEFAULT_PORT.ToString();
            btnSend.Enabled = false;
            btnDisconnect.Enabled = false;
        }

        // Thread-safe method to log messages
        private void LogMessage(string message)
        {
            if (lvLogClient.InvokeRequired)
            {
                this.Invoke(new Action<string>(LogMessage), message);
                return;
            }

            ListViewItem item = new ListViewItem(DateTime.Now.ToLongTimeString());
            item.SubItems.Add(message);
            lvLogClient.Items.Add(item);
            lvLogClient.EnsureVisible(lvLogClient.Items.Count - 1);
        }

        // --- HÀM CONNECT (BƯỚC 1 & 2) ---
        private void BtnConnect_Click(object sender, EventArgs e)
        {
            if (btnConnect.Text == "Connect")
            {
                ConnectToServer();
            }
            else
            {
                DisconnectClient();
            }
        }

        private void ConnectToServer()
        {
            try
            {
                // 1. Tạo đối tượng TcpClient
                tcpClient = new TcpClient();

                string ip = tbIP.Text;
                int port = int.Parse(tbPort.Text);

                // 2. Kết nối đến server
                tcpClient.Connect(ip, port);

                // 3. Lấy luồng giao tiếp
                clientStream = tcpClient.GetStream();

                btnConnect.Text = "Disconnect";
                btnSend.Enabled = true;
                btnDisconnect.Enabled = true;
                LogMessage($"Successfully connected to {ip}:{port}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Connection Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnConnect.Text = "Connect";
            }
        }

        // --- HÀM SEND (BƯỚC 4) ---
        private void BtnSend_Click(object sender, EventArgs e)
        {
            if (clientStream == null || !clientStream.CanWrite || string.IsNullOrWhiteSpace(tbMessage.Text))
            {
                MessageBox.Show("Client not connected or message is empty.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Lấy dữ liệu và thêm ký tự kết thúc (\n) cho Server dễ xử lý
                string message = tbMessage.Text + "\n";

                // Dùng UTF8
                Byte[] data = Encoding.UTF8.GetBytes(message);

                // Gửi dữ liệu qua luồng
                clientStream.Write(data, 0, data.Length);
                clientStream.Flush();

                LogMessage($"[SENT] {tbMessage.Text}");
                tbMessage.Clear();
            }
            catch (Exception ex)
            {
                LogMessage("Send Error: " + ex.Message);
                DisconnectClient();
            }
        }

        // --- HÀM DISCONNECT (BƯỚC 5) ---
        private void BtnDisconnect_Click(object sender, EventArgs e)
        {
            DisconnectClient();
        }

        private void DisconnectClient()
        {
            // Gửi tín hiệu đóng (quit) cho Server biết trước khi đóng luồng
            if (clientStream != null && clientStream.CanWrite)
            {
                try
                {
                    Byte[] quitData = Encoding.UTF8.GetBytes("quit\n");
                    clientStream.Write(quitData, 0, quitData.Length);
                }
                catch { /* Ignore error during closure */ }
            }

            if (clientStream != null) clientStream.Close();
            if (tcpClient != null) tcpClient.Close();

            clientStream = null;
            tcpClient = null;

            btnConnect.Text = "Connect";
            btnSend.Enabled = false;
            btnDisconnect.Enabled = false;
            LogMessage("Disconnected from server.");
        }

        private void Lab03_Bai03_client_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Disconnect nếu Form bị đóng bất ngờ
            DisconnectClient();
        }

        // Unused events defined in Designer (keep them if they exist)
        private void tbIP_TextChanged(object sender, EventArgs e) { }

        private void UDPClient_Load(object sender, EventArgs e)
        {

        }
    }
}