using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab03_Bai01
{
    public partial class MainFormBai01 : Form
    {
        public MainFormBai01()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void button1_Click(object sender, EventArgs e)
        {
            UDPServer f = new UDPServer();
            f.Show();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            UDPClient f = new UDPClient();
            f.Show();
        }
    }
}
