namespace Lab03_Bai01
{
    partial class UDPClient
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtIP;
        private System.Windows.Forms.TextBox txtPort;
        private System.Windows.Forms.TextBox txtMessage;
        private System.Windows.Forms.Button btnSend;
        private System.Windows.Forms.Label labelIP;
        private System.Windows.Forms.Label labelPort;
        private System.Windows.Forms.Label labelMsg;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.txtIP = new System.Windows.Forms.TextBox();
            this.txtPort = new System.Windows.Forms.TextBox();
            this.txtMessage = new System.Windows.Forms.TextBox();
            this.btnSend = new System.Windows.Forms.Button();
            this.labelIP = new System.Windows.Forms.Label();
            this.labelPort = new System.Windows.Forms.Label();
            this.labelMsg = new System.Windows.Forms.Label();

            this.SuspendLayout();

            this.labelIP.Text = "IP Remote host";
            this.labelIP.Location = new System.Drawing.Point(20, 20);

            this.txtIP.Location = new System.Drawing.Point(140, 18);
            this.txtIP.Size = new System.Drawing.Size(220, 26);
            this.txtIP.Text = "127.0.0.1";

            this.labelPort.Text = "Port";
            this.labelPort.Location = new System.Drawing.Point(380, 20);

            this.txtPort.Location = new System.Drawing.Point(420, 18);
            this.txtPort.Size = new System.Drawing.Size(60, 26);
            this.txtPort.Text = "8080";

            this.labelMsg.Text = "Message";
            this.labelMsg.Location = new System.Drawing.Point(20, 65);

            this.txtMessage.Location = new System.Drawing.Point(20, 90);
            this.txtMessage.Multiline = true;
            this.txtMessage.Size = new System.Drawing.Size(460, 140);

            this.btnSend.Text = "Send";
            this.btnSend.Location = new System.Drawing.Point(200, 240);
            this.btnSend.Size = new System.Drawing.Size(100, 35);
            this.btnSend.Click += new System.EventHandler(this.btnSend_Click);

            this.ClientSize = new System.Drawing.Size(500, 300);
            this.Controls.Add(this.txtIP);
            this.Controls.Add(this.txtPort);
            this.Controls.Add(this.txtMessage);
            this.Controls.Add(this.btnSend);
            this.Controls.Add(this.labelIP);
            this.Controls.Add(this.labelPort);
            this.Controls.Add(this.labelMsg);

            this.Text = "UDP Client";
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
