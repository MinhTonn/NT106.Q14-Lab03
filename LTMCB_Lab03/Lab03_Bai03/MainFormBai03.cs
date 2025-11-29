using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab03_Bai03
{
    public partial class MainFormBai03 : Form
    {
        public MainFormBai03()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            Server f = new Server();
            f.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            Client f = new Client();
            f.Show();
        }
    }
}
