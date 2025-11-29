using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace Lab03_Bai04
{
    public partial class ClientForm : Form
    {
        TcpClient client;
        NetworkStream ns;
        System.IO.StreamReader sr;
        System.IO.StreamWriter sw;
        Thread recvThread;

        Dictionary<string, Dictionary<string, string>> seats = new Dictionary<string, Dictionary<string, string>>();
        List<MovieInfo> movies = new List<MovieInfo>();
        List<string> selectedSeats = new List<string>();

        public ClientForm()
        {
            InitializeComponent();
            txtIP.Text = "127.0.0.1";
            txtPort.Text = "8080";
            foreach (var r in new[] { "1", "2", "3" }) seats[r] = new Dictionary<string, string>();
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                client = new TcpClient();
                client.Connect(txtIP.Text.Trim(), int.Parse(txtPort.Text.Trim()));
                ns = client.GetStream();
                sr = new System.IO.StreamReader(ns, Encoding.UTF8);
                sw = new System.IO.StreamWriter(ns, Encoding.UTF8) { AutoFlush = true };
                recvThread = new Thread(RecvLoop) { IsBackground = true };
                recvThread.Start();
                Log("Connected to server");
                btnConnect.Enabled = false;
                btnDisconnect.Enabled = true;
                Send("LIST");
            }
            catch (Exception ex) { Log("Connect error: " + ex.Message); }
        }

        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        void Disconnect()
        {
            try { client?.Close(); } catch { }
            client = null;
            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            Log("Disconnected");
        }

        void Send(string s)
        {
            try { sw.WriteLine(s); Log("SND: " + s); }
            catch { Log("Send failed"); }
        }

        void RecvLoop()
        {
            try
            {
                while (client != null && client.Connected)
                {
                    string line = sr.ReadLine();
                    if (line == null) break;
                    ProcessLine(line.Trim());
                }
            }
            catch (Exception ex) { Log("Recv error: " + ex.Message); }
            finally { BeginInvoke((Action)(() => Disconnect())); }
        }

        void ProcessLine(string line)
        {
            BeginInvoke((Action)(() => Log("RCV: " + line)));
            var p = line.Split('|');
            var cmd = p[0];
            if (cmd == "MOVIES")
            {
                var payload = line.Substring("MOVIES|".Length);
                var parts = payload.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                movies.Clear();
                foreach (var part in parts)
                {
                    var seg = part.Split('#');
                    if (seg.Length >= 3)
                    {
                        var title = seg[0];
                        var price = int.Parse(seg[1]);
                        var roomList = seg[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
                        movies.Add(new MovieInfo { Title = title, BasePrice = price, Rooms = roomList });
                    }
                }
                BeginInvoke((Action)(() =>
                {
                    cmbMovie.Items.Clear();
                    foreach (var m in movies) cmbMovie.Items.Add(m.Title);
                    if (cmbMovie.Items.Count > 0) cmbMovie.SelectedIndex = 0;
                    UpdateRoomsForSelectedMovie();
                }));
            }
            else if (cmd == "SEATS")
            {
                if (p.Length >= 3)
                {
                    var room = p[1];
                    var list = p[2].Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                    var dict = new Dictionary<string, string>();
                    foreach (var it in list)
                    {
                        var kv = it.Split(':');
                        if (kv.Length == 2) dict[kv[0]] = kv[1];
                    }
                    seats[room] = dict;
                    BeginInvoke((Action)(() => RenderSeatsForRoom(room)));
                }
            }
            else if (cmd == "UPDATE")
            {
                if (p.Length >= 4)
                {
                    var room = p[1]; var seat = p[2]; var status = p[3];
                    if (seats.ContainsKey(room))
                    {
                        seats[room][seat] = status;
                        BeginInvoke((Action)(() => RenderSeatsForRoom(room)));
                    }
                }
            }
            else if (cmd == "BOOK_OK")
            {
                if (p.Length >= 3)
                {
                    var room = p[1]; var seat = p[2];
                    BeginInvoke((Action)(() => MessageBox.Show($"Đặt vé thành công: {seat} (phòng {room})")));
                }
            }
            else if (cmd == "BOOK_FAIL")
            {
                var reason = p.Length >= 4 ? p[3] : "unknown";
                BeginInvoke((Action)(() => MessageBox.Show($"Đặt vé thất bại: {reason}")));
            }
        }

        void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => Log(s))); return; }
            dgvLog.Rows.Add(DateTime.Now.ToString("HH:mm:ss"), s);
            dgvLog.FirstDisplayedScrollingRowIndex = Math.Max(0, dgvLog.Rows.Count - 1);
        }

        private void cmbMovie_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateRoomsForSelectedMovie();
        }

        void UpdateRoomsForSelectedMovie()
        {
            cmbRoom.Items.Clear();
            if (cmbMovie.SelectedIndex >= 0)
            {
                var m = movies[cmbMovie.SelectedIndex];
                foreach (var r in m.Rooms) cmbRoom.Items.Add(r);
                if (cmbRoom.Items.Count > 0) cmbRoom.SelectedIndex = 0;
            }
        }

        private void cmbRoom_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbRoom.SelectedItem != null)
            {
                var room = cmbRoom.SelectedItem.ToString();
                Send("SEATS|" + room);
            }
        }

        void RenderSeatsForRoom(string room)
        {
            if (cmbRoom.SelectedItem == null || cmbRoom.SelectedItem.ToString() != room) return;
            panelSeats.Controls.Clear();
            if (!seats.ContainsKey(room)) return;
            var seatDict = seats[room];
            int y = 10;
            foreach (var row in new[] { "A", "B", "C" })
            {
                int x = 10;
                for (int idx = 1; idx <= 5; idx++)
                {
                    var id = row + idx;
                    string status = seatDict.ContainsKey(id) ? seatDict[id] : "free";
                    var btn = new Button();
                    btn.Text = id;
                    btn.Tag = new SeatTag { Room = room, Seat = id };
                    btn.Size = new System.Drawing.Size(50, 30);
                    btn.Location = new System.Drawing.Point(x, y);
                    if (status == "booked")
                    {
                        btn.Enabled = false;
                        btn.BackColor = System.Drawing.Color.LightGray;
                    }
                    else
                    {
                        btn.Enabled = true;
                        btn.BackColor = System.Drawing.Color.White;
                    }
                    btn.Click += SeatButton_Click;
                    panelSeats.Controls.Add(btn);
                    x += 60;
                }
                y += 40;
            }
        }

        private void SeatButton_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            var t = btn.Tag as SeatTag;
            string seat = t.Seat;
            if (selectedSeats.Contains(seat))
            {
                selectedSeats.Remove(seat);
                btn.BackColor = System.Drawing.Color.White;
            }
            else
            {
                selectedSeats.Add(seat);
                btn.BackColor = System.Drawing.Color.LightGreen;
            }
            UpdateSelectionUI();
        }

        void UpdateSelectionUI()
        {
            txtSelected.Text = string.Join(",", selectedSeats);
            double total = 0;
            if (cmbMovie.SelectedIndex >= 0)
            {
                var basePrice = movies[cmbMovie.SelectedIndex].BasePrice;
                foreach (var s in selectedSeats) total += basePrice * GetSeatMultiplier(s);
            }
            lblTotal.Text = "Tổng: " + ((int)total).ToString("N0") + " VNĐ";
        }

        double GetSeatMultiplier(string seatId)
        {
            if (new[] { "A1", "A5", "C1", "C5" }.Contains(seatId)) return 0.25;
            if (new[] { "B2", "B3", "B4" }.Contains(seatId)) return 2.0;
            return 1.0;
        }

        private void btnBook_Click(object sender, EventArgs e)
        {
            if (client == null || !client.Connected) { MessageBox.Show("Chưa kết nối server"); return; }
            if (selectedSeats.Count == 0) { MessageBox.Show("Chưa chọn ghế"); return; }
            if (cmbMovie.SelectedIndex < 0 || cmbRoom.SelectedIndex < 0) { MessageBox.Show("Chọn phim và phòng"); return; }
            var movie = movies[cmbMovie.SelectedIndex].Title;
            var room = cmbRoom.SelectedItem.ToString();
            var name = txtCustomer.Text.Trim();
            if (string.IsNullOrEmpty(name)) { MessageBox.Show("Nhập tên khách hàng"); return; }
            foreach (var seat in selectedSeats.ToList())
            {
                Send($"BOOK|{movie}|{room}|{seat}|{name}");
            }
            selectedSeats.Clear();
            UpdateSelectionUI();
        }

        private void btnCancelSelection_Click(object sender, EventArgs e)
        {
            selectedSeats.Clear();
            UpdateSelectionUI();
            if (cmbRoom.SelectedItem != null) RenderSeatsForRoom(cmbRoom.SelectedItem.ToString());
        }

        class MovieInfo { public string Title; public int BasePrice; public List<string> Rooms; }
        class SeatTag { public string Room; public string Seat; }

        private void dgvLog_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}
