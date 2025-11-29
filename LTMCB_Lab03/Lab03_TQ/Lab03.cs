using Lab03_TQ;
using Lab03_Bai01;
using Lab03_Bai02;
using Lab03_Bai03;
using Lab03_Bai04;
using Lab03_Bai05;
using Lab03_Bai06;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab03_TQ
{
    public partial class Lab03 : Form
    {
        public Lab03()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }

        private void btn1_Click(object sender, EventArgs e)
        {
            MainFormBai01 f = new MainFormBai01();
            f.ShowDialog();
        }

        private void btn2_Click(object sender, EventArgs e)
        {
            Bai02 f = new Bai02();
            f.ShowDialog();
        }

        private void btn3_Click(object sender, EventArgs e)
        {
            MainFormBai03 f = new MainFormBai03();
            f.ShowDialog();
        }

        private void btn4_Click(object sender, EventArgs e)
        {
            MainFormBai04 f = new MainFormBai04();
            f.ShowDialog();
        }

        private void btn5_Click(object sender, EventArgs e)
        {
            MainFormBai05 f = new MainFormBai05();
            f.ShowDialog();
        }

        private void btn6_Click(object sender, EventArgs e)
        {
            MainFormBai06 f = new MainFormBai06();
            f.ShowDialog();
        }
    }
}
