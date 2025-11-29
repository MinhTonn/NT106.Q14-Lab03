using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;

namespace Lab03_Bai03
{
    public partial class Server : Form
    {
        private TcpListener tcpListener;
        private Thread listenThread;
        private const int DEFAULT_PORT = 8080;

        public Server()
        {
            InitializeComponent();
            this.btnListen.Click += new System.EventHandler(this.BtnListen_Click);
            this.Load += Lab03_Bai03_server_Load;
            this.FormClosing += Lab03_Bai03_server_FormClosing;
        }

        private void Lab03_Bai03_server_Load(object sender, EventArgs e)
        {
            // Thiết lập ListView
            lvLog.View = View.Details;
            lvLog.Columns.Clear();
            lvLog.Columns.Add("Time", 120);
            lvLog.Columns.Add("Message", 500);

            // Thiết lập giá trị mặc định cho Port
            tbPort.Text = DEFAULT_PORT.ToString();
            btnListen.Text = "Start Listen";
        }

        // Thread-safe method to log messages
        private void LogMessage(string message)
        {
            if (lvLog.InvokeRequired)
            {
                this.Invoke(new Action<string>(LogMessage), message);
                return;
            }

            ListViewItem item = new ListViewItem(DateTime.Now.ToLongTimeString());
            item.SubItems.Add(message);
            lvLog.Items.Add(item);
            lvLog.EnsureVisible(lvLog.Items.Count - 1);
        }

        private void BtnListen_Click(object sender, EventArgs e)
        {
            if (btnListen.Text == "Start Listen")
            {
                try
                {
                    int listeningPort = int.Parse(tbPort.Text);
                    listenThread = new Thread(() => StartServer(listeningPort));
                    listenThread.IsBackground = true;
                    listenThread.Start();
                    btnListen.Text = "Stop Listen";
                    tbPort.Enabled = false;
                }
                catch (Exception ex)
                {
                    LogMessage($"Server start error: {ex.Message}");
                }
            }
            else
            {
                StopServer();
            }
        }

        private void StartServer(int port)
        {
            try
            {
                // 1. Initialize TcpListener at 127.0.0.1 (Loopback)
                IPAddress ipAddress = IPAddress.Any;
                tcpListener = new TcpListener(ipAddress, port);
                tcpListener.Start();
                LogMessage($"Server listening on ALL IPs at port {port}...");

                while (true)
                {
                    // 2. Accept connection (Blocking)
                    TcpClient client = tcpListener.AcceptTcpClient();

                    // 3. Handle Client in a dedicated thread
                    Thread clientThread = new Thread(() => HandleClientComm(client));
                    clientThread.IsBackground = true;
                    clientThread.Start();
                }
            }
            catch (SocketException sex)
            {
                // Catch error when Server is stopped
                if (sex.ErrorCode != 10004)
                {
                    LogMessage($"Socket Server Error: {sex.Message}");
                }
            }
            catch (Exception ex)
            {
                LogMessage($"Server Thread Error: {ex.Message}");
            }
            finally
            {
                if (tcpListener != null) tcpListener.Stop();
            }
        }

        private void HandleClientComm(TcpClient client)
        {
            string clientEndPoint = client.Client.RemoteEndPoint.ToString(); // Lưu trước
            bool disconnectedByQuitCommand = false;
            NetworkStream clientStream = client.GetStream();
            byte[] message = new byte[4096];
            int bytesRead;
            LogMessage($"New client connected from: {clientEndPoint}");
            while (client.Connected)
            {
                bytesRead = 0;
                try
                {
                    bytesRead = clientStream.Read(message, 0, message.Length);
                }
                catch
                {
                    break;
                }
                if (bytesRead == 0)
                    break;
                string receivedText = Encoding.UTF8.GetString(message, 0, bytesRead)
                                        .TrimEnd('\n', '\r');
                if (!receivedText.Equals("quit", StringComparison.OrdinalIgnoreCase))
                {
                    LogMessage($"[RECEIVED] from {client.Client.RemoteEndPoint}: {receivedText}");
                }
                if (receivedText.ToLower().Contains("quit"))
                {
                    disconnectedByQuitCommand = true;
                    break;
                }
            }
            client.Close();
            LogMessage($"Client {clientEndPoint} disconnected.");
        }


        private void StopServer()
        {
            try
            {
                tcpListener?.Stop();   // ép AcceptTcpClient ném lỗi → thoát thread an toàn
            }
            catch { }

            LogMessage("Server stopped listening.");
            btnListen.Text = "Start Listen";
            tbPort.Enabled = true;
        }

        private void Lab03_Bai03_server_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopServer();
        }

        // Unused events defined in Designer (keep them if they exist)
        private void tbPort_TextChanged(object sender, EventArgs e) { }
        private void lvLog_SelectedIndexChanged(object sender, EventArgs e) { }

        private void lvLog_SelectedIndexChanged_1(object sender, EventArgs e)
        {

        }

        private void btnListen_Click_1(object sender, EventArgs e)
        {

        }

        private void UDPServer_Load(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}