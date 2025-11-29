using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Lab03_Bai02
{
    public partial class Bai02 : Form
    {
        private Socket listenerSocket;
        private Thread serverThread;
        private volatile bool isRunning = false;
        private const int DEFAULT_PORT = 8080;

        public Bai02()
        {
            InitializeComponent();
            this.Text = "Lab 03 - Bài 02: TCP Server (Telnet Listener)";

            this.btnListen.Click += BtnListen_Click;
            this.Load += Lab03_Bai02_Load;
            this.FormClosing += Lab03_Bai02_FormClosing;
        }

        private void Lab03_Bai02_Load(object sender, EventArgs e)
        {
            lvLog.View = View.Details;
            lvLog.Columns.Clear();
            lvLog.Columns.Add("Time", 120);
            lvLog.Columns.Add("Message", 500);

            tbPort.Text = DEFAULT_PORT.ToString();
        }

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
            if (btnListen.Text == "Listen")
            {
                int port = int.Parse(tbPort.Text);
                isRunning = true;

                serverThread = new Thread(() => StartListenThread(port));
                serverThread.IsBackground = true;
                serverThread.Start();

                btnListen.Text = "Stop";
                tbPort.Enabled = false;
            }
            else
            {
                StopListen();
            }
        }

        private void StartListenThread(int port)
        {
            try
            {
                listenerSocket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
                listenerSocket.Bind(new IPEndPoint(IPAddress.Parse("127.0.0.1"), port));
                listenerSocket.Listen(10);

                LogMessage($"Server is listening at 127.0.0.1:{port}");

                while (isRunning)
                {
                    Socket clientSocket = null;

                    try
                    {
                        clientSocket = listenerSocket.Accept();
                    }
                    catch
                    {
                        if (!isRunning) break;
                        continue;
                    }

                    Thread clientThread = new Thread(() => HandleClient(clientSocket));
                    clientThread.IsBackground = true;
                    clientThread.Start();
                }
            }
            catch (Exception ex)
            {
                LogMessage("Server Thread Error: " + ex.Message);
            }
        }

        private void HandleClient(Socket clientSocket)
        {
            LogMessage($"New client connected from: {clientSocket.RemoteEndPoint}");

            try
            {
                byte[] buffer = new byte[1024];
                StringBuilder sb = new StringBuilder();

                while (clientSocket.Connected)
                {
                    int recv = clientSocket.Receive(buffer);

                    if (recv > 0)
                    {
                        string text = Encoding.UTF8.GetString(buffer, 0, recv);
                        sb.Append(text);

                        if (text.Contains("\n"))
                        {
                            string final = sb.ToString().TrimEnd('\n', '\r');
                            LogMessage($"[RECEIVED] {final}");
                            sb.Clear();
                        }
                    }
                    else break;
                }
            }
            catch { }
            finally
            {
                LogMessage($"Client {clientSocket.RemoteEndPoint} disconnected.");
                clientSocket.Close();
            }
        }

        private void StopListen()
        {
            isRunning = false;

            try
            {
                listenerSocket?.Close();
            }
            catch { }

            LogMessage("Server stopped listening.");

            btnListen.Text = "Listen";
            tbPort.Enabled = true;
        }

        private void Lab03_Bai02_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopListen();
        }

        private void tbPort_TextChanged(object sender, EventArgs e) { }

        private void label1_Click(object sender, EventArgs e)
        {
        
        }
    }
}
