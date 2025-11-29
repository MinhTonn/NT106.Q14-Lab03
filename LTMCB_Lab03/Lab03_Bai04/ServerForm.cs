using Lab03_Bai04;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.Window;

namespace Lab03_Bai04
{
    public partial class ServerForm : Form
    {
        TcpListener listener;
        bool isRunning = false;
        List<TcpClient> clients = new List<TcpClient>();
        object clientsLock = new object();

        public ServerForm()
        {
            InitializeComponent();
            txtPort.Text = "8080";
        }

        private void btnListen_Click(object sender, EventArgs e)
        {
            if (isRunning) return;
            int port = int.Parse(txtPort.Text);
            listener = new TcpListener(IPAddress.Any, port);
            listener.Start();
            isRunning = true;

            Log("Server đang lắng nghe...");

            Thread t = new Thread(ListenLoop) { IsBackground = true };
            t.Start();

            btnListen.Enabled = false;
            btnStop.Enabled = true;
        }

        private void ListenLoop()
        {
            try
            {
                while (isRunning)
                {
                    var client = listener.AcceptTcpClient();
                    lock (clientsLock) clients.Add(client);
                    Log("Client connected: " + client.Client.RemoteEndPoint.ToString());
                    Thread clientThread = new Thread(() => HandleClient(client)) { IsBackground = true };
                    clientThread.Start();
                }
            }
            catch (SocketException) { /* stopped */ }
            catch (Exception ex) { Log("ListenLoop error: " + ex.Message); }
        }

        private void HandleClient(object obj)
        {
            TcpClient client = (TcpClient)obj;
            try
            {
                var ns = client.GetStream();
                var sr = new System.IO.StreamReader(ns, Encoding.UTF8);
                var sw = new System.IO.StreamWriter(ns, Encoding.UTF8) { AutoFlush = true };

                // send initial state
                SendMoviesToClient(sw);
                SendAllSeatsToClient(sw);

                string line;
                while ((line = sr.ReadLine()) != null)
                {
                    ProcessLine(line.Trim(), sw);
                }
            }
            catch (Exception ex)
            {
                Log("HandleClient error: " + ex.Message);
            }
            finally
            {
                try { client.Close(); } catch { }
                lock (clientsLock) clients.Remove(client);
                Log("Client disconnected");
            }
        }

        void SendMoviesToClient(System.IO.StreamWriter sw)
        {
            var parts = new List<string>();
            foreach (var m in TicketData.Movies)
            {
                parts.Add($"{m.Title}#{m.BasePrice}#{string.Join(",", m.Rooms)}");
            }
            sw.WriteLine("MOVIES|" + string.Join(";", parts));
        }

        void SendAllSeatsToClient(System.IO.StreamWriter sw)
        {
            lock (TicketData.DataLock)
            {
                foreach (var r in TicketData.Rooms.Values)
                {
                    var arr = r.Seats.Values;
                    var list = new List<string>();
                    foreach (var s in arr) list.Add($"{s.Id}:{s.Status}");
                    sw.WriteLine("SEATS|" + r.Name + "|" + string.Join(",", list));
                }
            }
        }

        private void ProcessLine(string line, System.IO.StreamWriter sw)
        {
            Log("RCV: " + line);
            var parts = line.Split('|');
            var cmd = parts[0];
            if (cmd == "SEATS")
            {
                if (parts.Length >= 2)
                {
                    var room = parts[1];
                    if (TicketData.Rooms.ContainsKey(room))
                    {
                        var r = TicketData.Rooms[room];
                        var list = new List<string>();
                        lock (TicketData.DataLock)
                        {
                            foreach (var s in r.Seats.Values) list.Add($"{s.Id}:{s.Status}");
                        }
                        sw.WriteLine("SEATS|" + room + "|" + string.Join(",", list));
                    }
                }
            }
            else if (cmd == "BOOK")
            {
                // BOOK|movie|room|seat|clientname
                if (parts.Length >= 5)
                {
                    var movie = parts[1];
                    var room = parts[2];
                    var seat = parts[3];
                    var cname = parts[4];
                    var res = TicketData.TryBook(room, seat);
                    if (res)
                    {
                        sw.WriteLine($"BOOK_OK|{room}|{seat}");
                        Broadcast($"UPDATE|{room}|{seat}|booked");
                        Log($"Booked {seat}@{room} by {cname} for {movie}");
                    }
                    else
                    {
                        sw.WriteLine($"BOOK_FAIL|{room}|{seat}|already_booked_or_missing");
                        Log($"Booking failed {seat}@{room}");
                    }
                }
            }
            else if (cmd == "LIST")
            {
                SendMoviesToClient(sw);
                SendAllSeatsToClient(sw);
            }
        }

        void Broadcast(string msg)
        {
            lock (clientsLock)
            {
                foreach (var c in clients.ToArray())
                {
                    try
                    {
                        if (!c.Connected) continue;
                        var ns = c.GetStream();
                        var sw = new System.IO.StreamWriter(ns, Encoding.UTF8) { AutoFlush = true };
                        sw.WriteLine(msg);
                    }
                    catch { }
                }
            }
            Log("Broadcast: " + msg);
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
            isRunning = false;
            try { listener?.Stop(); } catch { }
            lock (clientsLock)
            {
                foreach (var c in clients) try { c.Close(); } catch { }
                clients.Clear();
            }
            btnListen.Enabled = true;
            btnStop.Enabled = false;
            Log("Server stopped");
        }

        void Log(string s)
        {
            if (InvokeRequired) { BeginInvoke((Action)(() => Log(s))); return; }
            dgvLog.Rows.Add(DateTime.Now.ToString("HH:mm:ss"), s);
            dgvLog.FirstDisplayedScrollingRowIndex = Math.Max(0, dgvLog.Rows.Count - 1);
        }

        private void txtPort_TextChanged(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }
    }
}
