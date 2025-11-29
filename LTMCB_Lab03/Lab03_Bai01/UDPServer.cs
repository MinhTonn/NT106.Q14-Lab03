using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Lab03_Bai01
{
    public partial class UDPServer : Form
    {
        private UdpClient udpServer;
        private Thread serverThread;
        private bool isRunning = false;

        public UDPServer()
        {
            InitializeComponent();
        }

        private void btnListen_Click(object sender, EventArgs e)
        {
            try
            {
                int port = int.Parse(txtPort.Text);
                udpServer = new UdpClient(port);

                isRunning = true;
                serverThread = new Thread(ServerLoop);
                serverThread.IsBackground = true;
                serverThread.Start();

                btnListen.Enabled = false;
                btnStop.Enabled = true;

                lstMessages.Items.Add("Server listening on port " + port);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot start server: " + ex.Message);
            }
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            try
            {
                isRunning = false;
                udpServer?.Close();
                serverThread?.Join(200);

                btnListen.Enabled = true;
                btnStop.Enabled = false;

                lstMessages.Items.Add("Server stopped.");
            }
            catch
            {
                MessageBox.Show("Error stopping server!");
            }
        }

        private void ServerLoop()
        {
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);

            while (isRunning)
            {
                try
                {
                    byte[] data = udpServer.Receive(ref remote);
                    string msg = Encoding.UTF8.GetString(data);
                    AddMessage($"{remote.Address}: {msg}");
                }
                catch
                {
                    if (!isRunning) break;
                }
            }
        }

        private void AddMessage(string msg)
        {
            if (lstMessages.InvokeRequired)
            {
                lstMessages.Invoke(new Action(() =>
                {
                    lstMessages.Items.Add(msg);
                    lstMessages.TopIndex = lstMessages.Items.Count - 1;
                }));
            }
            else
            {
                lstMessages.Items.Add(msg);
                lstMessages.TopIndex = lstMessages.Items.Count - 1;
            }
        }

        private void UDPServer_FormClosing(object sender, FormClosingEventArgs e)
        {
            try
            {
                isRunning = false;
                udpServer?.Close();
                serverThread?.Join(200);
            }
            catch { }
        }
    }
}
