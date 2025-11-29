namespace Lab03_Bai01
{
    partial class UDPServer
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TextBox txtPort;
        private System.Windows.Forms.Button btnListen;
        private System.Windows.Forms.Button btnStop;
        private System.Windows.Forms.ListBox lstMessages;
        private System.Windows.Forms.Label labelPort;
        private System.Windows.Forms.Label labelReceived;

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
            this.txtPort = new System.Windows.Forms.TextBox();
            this.btnListen = new System.Windows.Forms.Button();
            this.btnStop = new System.Windows.Forms.Button();
            this.lstMessages = new System.Windows.Forms.ListBox();
            this.labelPort = new System.Windows.Forms.Label();
            this.labelReceived = new System.Windows.Forms.Label();
            this.SuspendLayout();

            // txtPort
            this.txtPort.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F);
            this.txtPort.Location = new System.Drawing.Point(65, 18);
            this.txtPort.Size = new System.Drawing.Size(120, 30);
            this.txtPort.Text = "8080";

            // btnListen
            this.btnListen.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.btnListen.Location = new System.Drawing.Point(210, 18);
            this.btnListen.Size = new System.Drawing.Size(80, 30);
            this.btnListen.Text = "Listen";
            this.btnListen.Click += new System.EventHandler(this.btnListen_Click);

            // btnStop
            this.btnStop.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);
            this.btnStop.Location = new System.Drawing.Point(300, 18);
            this.btnStop.Size = new System.Drawing.Size(80, 30);
            this.btnStop.Text = "Stop";
            this.btnStop.Enabled = false;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);

            // labelPort
            this.labelPort.Text = "Port";
            this.labelPort.Location = new System.Drawing.Point(20, 22);
            this.labelPort.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F);

            // labelReceived
            this.labelReceived.Text = "Received messages";
            this.labelReceived.Location = new System.Drawing.Point(20, 60);
            this.labelReceived.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F);

            // lstMessages
            this.lstMessages.Font = new System.Drawing.Font("Microsoft Sans Serif", 11F);
            this.lstMessages.Location = new System.Drawing.Point(20, 85);
            this.lstMessages.Size = new System.Drawing.Size(430, 250);

            // UDPServer
            this.ClientSize = new System.Drawing.Size(480, 360);
            this.Controls.Add(this.txtPort);
            this.Controls.Add(this.btnListen);
            this.Controls.Add(this.btnStop);
            this.Controls.Add(this.lstMessages);
            this.Controls.Add(this.labelPort);
            this.Controls.Add(this.labelReceived);

            this.Text = "UDP Server";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.UDPServer_FormClosing);
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
