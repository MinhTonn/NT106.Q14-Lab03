using System;
using System.Collections.Generic;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Tab;

namespace Lab03_Bai04
{
    public partial class Test : Form
    {
        public Test()
        {
            InitializeComponent();
        }

        private void Form2_Load(object sender, EventArgs e)
        {
            // Gán dữ liệu ban đầu
            comboBox1.Items.AddRange(new string[] { "Apple", "Banana", "Cherry" });
            comboBox1.DropDownStyle = ComboBoxStyle.DropDownList; // Không cho nhập tay
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(txtItem.Text))
            {
                comboBox1.Items.Add(txtItem.Text);
                txtItem.Clear();
            }
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex >= 0)
            {
                comboBox1.Items.RemoveAt(comboBox1.SelectedIndex);
            }
        }

        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            lblSelected.Text = "Bạn chọn: " + comboBox1.SelectedItem.ToString();
        }
    }
}