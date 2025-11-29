using System;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;

namespace Lab03_Bai01
{
    public partial class UDPClient : Form
    {
        public UDPClient()
        {
            InitializeComponent();
        }

        private async void btnSend_Click(object sender, EventArgs e)
        {
            try
            {
                string ip = txtIP.Text.Trim();
                int port = int.Parse(txtPort.Text);
                string msg = txtMessage.Text.Trim();

                if (string.IsNullOrWhiteSpace(msg))
                {
                    MessageBox.Show("Message is empty!");
                    return;
                }

                using (UdpClient client = new UdpClient())
                {
                    byte[] data = Encoding.UTF8.GetBytes(msg);
                    await client.SendAsync(data, data.Length, ip, port);
                }

                MessageBox.Show("Sent!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error sending: " + ex.Message);
            }
        }
    }
}
