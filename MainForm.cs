using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace BelSekolah
{
    public partial class MainForm : Form
    {
        readonly bool startHidden;
        readonly DateTime appStart;
        bool firstShow = true;
        bool reallyExit;
        DateTime lastCheck;
        DateTime pausedUntil = DateTime.MinValue;
        string shutdownDoneKey = "";
        DayPlan cachedPlan;
        string cachedKey = "";
        int cachedVersion = -1;
        string homeStamp = "";
        string loggedDay = "";
        readonly List<ScreenSaverForm> ssForms = new List<ScreenSaverForm>();
        bool ssPreview;
        bool ssWasActive;
        DateTime ssStartedAt;
        DateTime ssShownAt;
        DateTime ssSuppressUntil = DateTime.MinValue;
        double ssIdleAtShow;
        Point ssCursor;
        bool ssMonitorOffDone;
        int ssLastSecond = -1;
        string lastTrayText = "";
        bool updating;
        FormWindowState lastState = FormWindowState.Normal;
        bool maxBeforeMin;
        Icon appIcon;
        Font boldFont;
        Timer clockTimer;
        NotifyIcon tray;
        ContextMenuStrip trayMenu;
        ToolStripMenuItem miNext;
        ToolStripMenuItem miResume;
        System.Threading.EventWaitHandle showEvent;
        CountdownForm countdown;

        public MainForm(bool startHidden)
        {
            this.startHidden = startHidden;
            appStart = DateTime.Now;

            Text = "Bel Sekolah";
            Font = new Font("Segoe UI", 9F);
            boldFont = new Font("Segoe UI", 9F, FontStyle.Bold);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(900, 620);
            MinimumSize = new Size(860, 600);
            RestoreWindowBounds();
            appIcon = MakeIcon();
            Icon = appIcon;

            BuildTray();
            BuildUi();

            DateTime now = DateTime.Now;
            lastCheck = now.AddSeconds(-Store.Cfg.ToleranceSeconds);
            if (lastCheck.Date != now.Date) lastCheck = now.Date;

            clockTimer = new Timer();
            clockTimer.Interval = 500;
            clockTimer.Tick += OnTick;
            clockTimer.Start();

            if (Store.Cfg.Autostart) StartupRegistry.Set(true);
            SetupShowEvent();
            RefreshAll();
            Log.Write(startHidden ? "Aplikasi dimulai (di system tray)" : "Aplikasi dimulai");
        }

        // ------------------------------------------------------------ tampil / sembunyi
        protected override void SetVisibleCore(bool value)
        {
            if (firstShow)
            {
                firstShow = false;
                if (startHidden)
                {
                    if (!IsHandleCreated) CreateHandle();
                    value = false;
                }
            }
            base.SetVisibleCore(value);
        }

        public void ShowWindow()
        {
            if (!Visible) Show();
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            Activate();
            BringToFront();
            RefreshAll();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!reallyExit && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                SaveWindowBounds();
                Hide();
                if (!Store.Cfg.TrayHintShown)
                {
                    Store.Cfg.TrayHintShown = true;
                    Store.Save();
                    tray.ShowBalloonTip(4000, "Bel Sekolah", "Aplikasi tetap berjalan di system tray. Klik kanan ikon untuk menu atau keluar.", ToolTipIcon.Info);
                }
                return;
            }
            SaveWindowBounds();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            CloseScreensaver();
            Program.Player.Stop();
            tray.Visible = false;
            tray.Dispose();
            base.OnFormClosed(e);
        }

        // ------------------------------------------------------------ posisi jendela
        void RestoreWindowBounds()
        {
            Config c = Store.Cfg;
            if (c.WinW < 400 || c.WinH < 300) return;
            Rectangle r = new Rectangle(c.WinX, c.WinY, c.WinW, c.WinH);
            bool onScreen = false;
            foreach (Screen sc in Screen.AllScreens)
            {
                Rectangle inter = Rectangle.Intersect(sc.WorkingArea, r);
                if (inter.Width >= 120 && inter.Height >= 60) onScreen = true;
            }
            if (!onScreen) return;
            StartPosition = FormStartPosition.Manual;
            Bounds = r;
            if (c.WinMaximized) WindowState = FormWindowState.Maximized;
        }

        void SaveWindowBounds()
        {
            Config c = Store.Cfg;
            if (c == null) return;
            Rectangle r = (WindowState == FormWindowState.Normal) ? Bounds : RestoreBounds;
            bool max = (WindowState == FormWindowState.Maximized) || (WindowState == FormWindowState.Minimized && maxBeforeMin);
            if (r.Width < 400 || r.Height < 300) return;
            if (c.WinX == r.X && c.WinY == r.Y && c.WinW == r.Width && c.WinH == r.Height && c.WinMaximized == max) return;
            c.WinX = r.X;
            c.WinY = r.Y;
            c.WinW = r.Width;
            c.WinH = r.Height;
            c.WinMaximized = max;
            Store.Save();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Maximized) maxBeforeMin = true;
            else if (WindowState == FormWindowState.Normal) maxBeforeMin = false;
            if (WindowState != lastState)
            {
                lastState = WindowState;
                if (Visible && Store.Cfg != null) SaveWindowBounds();
            }
        }

        protected override void OnResizeEnd(EventArgs e)
        {
            base.OnResizeEnd(e);
            SaveWindowBounds();
        }

        void ExitApp()
        {
            IWin32Window owner = Visible ? (IWin32Window)this : null;
            if (!UI.Confirm(owner, "Jika aplikasi ditutup, bel TIDAK akan berbunyi lagi sampai dijalankan kembali. Yakin ingin keluar?")) return;
            reallyExit = true;
            Log.Write("Aplikasi ditutup oleh pengguna");
            Program.Player.Stop();
            tray.Visible = false;
            Application.Exit();
        }

        void SetupShowEvent()
        {
            try
            {
                showEvent = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, "BelSekolah_Show_7F3A");
                System.Threading.ThreadPool.RegisterWaitForSingleObject(
                    showEvent,
                    delegate(object state, bool timedOut) { OnShowSignal(); },
                    null, -1, false);
            }
            catch (Exception ex)
            {
                Log.Write("Gagal menyiapkan sinyal instance tunggal: " + ex.Message);
            }
        }

        void OnShowSignal()
        {
            try
            {
                if (IsHandleCreated) BeginInvoke(new MethodInvoker(ShowWindow));
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ tray
        static Icon MakeIcon()
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush gold = new SolidBrush(Color.FromArgb(245, 185, 25)))
                using (SolidBrush dark = new SolidBrush(Color.FromArgb(160, 105, 0)))
                {
                    g.FillEllipse(gold, 7, 3, 18, 18);
                    g.FillPolygon(gold, new Point[] { new Point(7, 12), new Point(25, 12), new Point(29, 24), new Point(3, 24) });
                    g.FillEllipse(dark, 12, 23, 8, 7);
                    g.FillEllipse(dark, 14, 1, 4, 4);
                }
            }
            IntPtr h = bmp.GetHicon();
            Icon ic = Icon.FromHandle(h);
            bmp.Dispose();
            return ic;
        }

        void BuildTray()
        {
            trayMenu = new ContextMenuStrip();

            ToolStripMenuItem miOpen = new ToolStripMenuItem("Buka Bel Sekolah");
            miOpen.Click += delegate { ShowWindow(); };

            miNext = new ToolStripMenuItem("Bel berikutnya: -");
            miNext.Enabled = false;

            ToolStripMenuItem miPause1 = new ToolStripMenuItem("Jeda bel 1 jam");
            miPause1.Click += delegate { PauseBells(60); };

            ToolStripMenuItem miPauseInf = new ToolStripMenuItem("Jeda bel sampai dilanjutkan");
            miPauseInf.Click += delegate { PauseBells(0); };

            miResume = new ToolStripMenuItem("Lanjutkan bel");
            miResume.Visible = false;
            miResume.Click += delegate { ResumeBells(); };

            ToolStripMenuItem miStop = new ToolStripMenuItem("Hentikan suara yang sedang berbunyi");
            miStop.Click += delegate { Program.Player.Stop(); };

            ToolStripMenuItem miExit = new ToolStripMenuItem("Keluar");
            miExit.Click += delegate { ExitApp(); };

            trayMenu.Items.Add(miOpen);
            trayMenu.Items.Add(miNext);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(miPause1);
            trayMenu.Items.Add(miPauseInf);
            trayMenu.Items.Add(miResume);
            trayMenu.Items.Add(miStop);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(miExit);

            tray = new NotifyIcon();
            tray.Icon = appIcon;
            tray.Text = "Bel Sekolah";
            tray.ContextMenuStrip = trayMenu;
            tray.DoubleClick += delegate { ShowWindow(); };
            tray.Visible = true;
        }

        // ------------------------------------------------------------ penjadwal
        DayPlan GetPlan(DateTime date)
        {
            string key = Util.DateKey(date);
            if (cachedPlan == null || cachedKey != key || cachedVersion != Store.Version)
            {
                cachedPlan = Store.Cfg.Resolve(date);
                cachedKey = key;
                cachedVersion = Store.Version;
            }
            return cachedPlan;
        }

        int NextIndex(DayPlan plan, DateTime now)
        {
            for (int i = 0; i < plan.Bells.Count; i++)
            {
                if (now.Date + plan.Bells[i].TimeOfDay() > now) return i;
            }
            return -1;
        }

        void OnTick(object sender, EventArgs e)
        {
            try
            {
                Tick();
            }
            catch (Exception ex)
            {
                Log.Write("Error pada penjadwal: " + ex.Message);
            }
        }

        void Tick()
        {
            DateTime now = DateTime.Now;
            if (lastCheck.Date != now.Date) lastCheck = now.Date;
            if (now < lastCheck) lastCheck = now;

            if (pausedUntil != DateTime.MinValue && pausedUntil <= now) ResumeBells();

            DayPlan plan = GetPlan(now.Date);
            if (loggedDay != cachedKey)
            {
                loggedDay = cachedKey;
                Log.Write("Jadwal tanggal " + cachedKey + ": " + plan.Source + " (" + plan.Bells.Count + " bel)");
            }

            // Bel yang jamnya jatuh di (lastCheck, now] dibunyikan.
            // Batas bawah dibatasi toleransi supaya komputer lemot/telat tetap membunyikan bel.
            DateTime windowStart = lastCheck;
            DateTime minStart = now.AddSeconds(-Store.Cfg.ToleranceSeconds);
            if (windowStart < minStart) windowStart = minStart;
            if (windowStart.Date != now.Date) windowStart = now.Date;

            Bell due = null;
            int dueCount = 0;
            foreach (Bell b in plan.Bells)
            {
                DateTime t = now.Date + b.TimeOfDay();
                if (t > windowStart && t <= now)
                {
                    due = b;
                    dueCount++;
                }
            }
            lastCheck = now;

            if (due != null)
            {
                if (dueCount > 1) Log.Write("Ada " + dueCount + " bel pada waktu yang sama; hanya yang terakhir dibunyikan");
                if (pausedUntil > now)
                {
                    Log.Write("Bel dilewati karena sedang dijeda: " + due.Time + " " + due.Name);
                }
                else
                {
                    string err;
                    Ring(due, "jadwal", out err);
                }
            }

            CheckShutdown(now);
            HandleScreensaver(now, plan);
            UpdateTray(now, plan);
            if (Visible && WindowState != FormWindowState.Minimized) UpdateHome(now, plan);
            UpdateSsPreview(now, plan);
        }

        bool Ring(Bell b, string reason, out string err)
        {
            string file = AudioPlayer.ResolveSound(b.Sound);
            bool ok = Program.Player.Play(file, b.Volume, b.Repeat, b.MaxSeconds, out err);
            if (ok) Log.Write("BEL [" + reason + "] " + b.Time + " " + b.Name);
            else Log.Write("BEL GAGAL [" + reason + "] " + b.Name + ": " + err);
            return ok;
        }

        void CheckShutdown(DateTime now)
        {
            Config c = Store.Cfg;
            if (!c.ShutdownEnabled) return;
            if (countdown != null && !countdown.IsDisposed) return;
            string key = Util.DateKey(now);
            if (shutdownDoneKey == key) return;
            if ((c.ShutdownDays & (1 << (int)now.DayOfWeek)) == 0) return;
            if ((now - appStart).TotalMinutes < 3) return;

            DateTime target = now.Date + Util.ParseHM(c.ShutdownTime);
            if (now >= target && now < target.AddMinutes(2))
            {
                shutdownDoneKey = key;
                Log.Write("Auto shutdown: hitung mundur dimulai (" + c.ShutdownCountdown + " detik)");
                countdown = new CountdownForm(c.ShutdownCountdown, appIcon);
                countdown.Show();
            }
        }

        void UpdateTray(DateTime now, DayPlan plan)
        {
            int ni = NextIndex(plan, now);
            string next = (ni >= 0) ? plan.Bells[ni].Time.Substring(0, 5) + " " + plan.Bells[ni].Name : "tidak ada bel lagi";
            string text = "Bel Sekolah" + (pausedUntil > now ? " [DIJEDA]" : "") + " - " + next;
            if (text != lastTrayText)
            {
                lastTrayText = text;
                tray.Text = Util.Trunc(text, 63);
                miNext.Text = "Bel berikutnya: " + next;
            }
        }

        // ------------------------------------------------------------ screensaver
        SsInfo BuildSsInfo(DateTime now, DayPlan plan)
        {
            SsInfo i = new SsInfo();
            i.Now = now;
            i.Plan = plan;
            i.NextIndex = NextIndex(plan, now);
            if (pausedUntil > now)
            {
                i.PauseText = (pausedUntil == DateTime.MaxValue)
                    ? "Bel dijeda"
                    : "Bel dijeda sampai " + pausedUntil.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
            return i;
        }

        bool SsActive()
        {
            for (int i = ssForms.Count - 1; i >= 0; i--)
            {
                if (ssForms[i].IsDisposed) ssForms.RemoveAt(i);
            }
            return ssForms.Count > 0;
        }

        void HandleScreensaver(DateTime now, DayPlan plan)
        {
            Config c = Store.Cfg;
            bool active = SsActive();

            if (!active)
            {
                if (ssWasActive)
                {
                    ssWasActive = false;
                    ssSuppressUntil = now.AddSeconds(5);
                    Log.Write("Screensaver ditutup");
                }
                if (!c.SsEnabled) return;
                if (now < ssSuppressUntil) return;
                if (countdown != null && !countdown.IsDisposed) return;
                double idleNow = Native.IdleSeconds();
                if (idleNow >= c.SsIdleMinutes * 60.0) StartScreensaver(false, now, plan, idleNow);
                return;
            }

            if (now.Second != ssLastSecond)
            {
                ssLastSecond = now.Second;
                UpdateSsForms(now, plan);
            }

            if (ssPreview) return;

            if (!c.SsEnabled || (countdown != null && !countdown.IsDisposed))
            {
                CloseScreensaver();
                return;
            }

            // Cadangan bila form tidak menerima input langsung (mis. tidak punya fokus keyboard):
            // bandingkan waktu idle Windows dengan yang seharusnya bila tidak ada input.
            double idle = Native.IdleSeconds();
            double expected = ssIdleAtShow + (now - ssShownAt).TotalSeconds;
            if (idle + 1.5 < expected)
            {
                Point pos = Control.MousePosition;
                int dist = Math.Max(Math.Abs(pos.X - ssCursor.X), Math.Abs(pos.Y - ssCursor.Y));
                if (dist >= 12 || Control.MouseButtons != System.Windows.Forms.MouseButtons.None || dist == 0)
                {
                    CloseScreensaver();
                    return;
                }
                // senggolan kecil pada mouse: abaikan dan mulai hitung dari titik ini
                ssIdleAtShow = idle;
                ssShownAt = now;
                ssCursor = pos;
            }

            if (c.SsMonitorOffMinutes > 0 && !ssMonitorOffDone && (now - ssStartedAt).TotalMinutes >= c.SsMonitorOffMinutes)
            {
                ssMonitorOffDone = true;
                try
                {
                    if (ssForms.Count > 0) Native.MonitorOff(ssForms[0].Handle);
                    Log.Write("Layar monitor dimatikan oleh screensaver");
                }
                catch (Exception ex)
                {
                    Log.Write("Gagal mematikan layar monitor: " + ex.Message);
                }
            }
        }

        void UpdateSsForms(DateTime now, DayPlan plan)
        {
            SsInfo info = BuildSsInfo(now, plan);
            foreach (ScreenSaverForm f in ssForms)
            {
                if (!f.IsDisposed) f.SetInfo(info);
            }
        }

        void StartScreensaver(bool preview, DateTime now, DayPlan plan, double idleSec)
        {
            CloseScreensaver();
            ssPreview = preview;
            ssStartedAt = now;
            ssShownAt = now;
            ssIdleAtShow = idleSec;
            ssCursor = Control.MousePosition;
            ssMonitorOffDone = false;
            ssLastSecond = now.Second;
            ssWasActive = true;

            SsInfo info = BuildSsInfo(now, plan);
            Screen[] screens = Store.Cfg.SsAllMonitors ? Screen.AllScreens : new Screen[] { Screen.PrimaryScreen };
            foreach (Screen sc in screens)
            {
                ScreenSaverForm sf = new ScreenSaverForm(sc.Bounds, preview, info);
                sf.DismissRequested += delegate { CloseScreensaver(); };
                ssForms.Add(sf);
                sf.Show();
            }
            if (ssForms.Count > 0) ssForms[0].Activate();
            Log.Write(preview ? "Screensaver (contoh) ditampilkan" : "Screensaver ditampilkan (tidak disentuh " + (int)(idleSec / 60.0) + " menit)");
        }

        void CloseScreensaver()
        {
            List<ScreenSaverForm> copy = new List<ScreenSaverForm>(ssForms);
            ssForms.Clear();
            foreach (ScreenSaverForm f in copy)
            {
                try
                {
                    if (!f.IsDisposed) f.Close();
                }
                catch (Exception)
                {
                }
            }
        }

        void ShowSsPreview()
        {
            DateTime now = DateTime.Now;
            StartScreensaver(true, now, GetPlan(now.Date), 0);
        }

        // ------------------------------------------------------------ jeda
        void PauseBells(int minutes)
        {
            pausedUntil = (minutes <= 0) ? DateTime.MaxValue : DateTime.Now.AddMinutes(minutes);
            Log.Write((minutes <= 0) ? "Bel dijeda sampai dilanjutkan" : ("Bel dijeda " + minutes + " menit"));
            UpdatePauseUi();
        }

        void ResumeBells()
        {
            if (pausedUntil != DateTime.MinValue) Log.Write("Bel dilanjutkan");
            pausedUntil = DateTime.MinValue;
            UpdatePauseUi();
        }

        void UpdatePauseUi()
        {
            bool paused = pausedUntil > DateTime.Now;
            miResume.Visible = paused;
            lastTrayText = "";
            if (lblPause != null)
            {
                if (!paused) lblPause.Text = "";
                else if (pausedUntil == DateTime.MaxValue) lblPause.Text = "BEL SEDANG DIJEDA sampai dilanjutkan";
                else lblPause.Text = "BEL SEDANG DIJEDA sampai " + pausedUntil.ToString("HH:mm", CultureInfo.InvariantCulture);
            }
        }

        // ------------------------------------------------------------ edit jadwal satu tanggal
        void EditOverride(DateTime date)
        {
            DayPlan plan = Store.Cfg.Resolve(date);
            List<Bell> work = Config.SortedCopy(plan.Bells);
            if (plan.DelaySteps > 0 && !UI.Confirm(this,
                "Jadwal tanggal ini sedang ditunda.\n\nJika Anda mengedit, jam yang tampil sekarang (sudah ditunda) dijadikan jadwal khusus dan " +
                "penundaan dihapus, sehingga tidak bisa dikembalikan ke jam asli.\n\nLanjutkan mengedit?")) return;
            using (OverrideDialog d = new OverrideDialog(date, plan.Source, work))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Overrides[Util.DateKey(date)] = d.Result;
                    Store.Cfg.Delays.Remove(Util.DateKey(date));
                    if (!Store.Save())
                        UI.Warn(this, "Perubahan GAGAL disimpan ke file, sehingga akan hilang jika aplikasi ditutup. Lihat tab Riwayat untuk penyebabnya.");
                    Log.Write("Jadwal tanggal " + Util.DateKey(date) + " diubah khusus (" + d.Result.Count + " bel)");
                    RefreshAll();
                }
            }
        }

        void DelayToday()
        {
            DateTime now = DateTime.Now;
            string key = Util.DateKey(now);
            DayPlan plan = Store.Cfg.Resolve(now.Date);
            using (DelayDialog d = new DelayDialog(now, plan))
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                List<DelayStep> steps;
                if (!Store.Cfg.Delays.TryGetValue(key, out steps) || steps == null)
                {
                    steps = new List<DelayStep>();
                    Store.Cfg.Delays[key] = steps;
                }
                if (d.Action == 0)
                {
                    DelayStep st = new DelayStep();
                    st.Minutes = d.Minutes;
                    st.OnlyUnrung = d.OnlyUnrung;
                    st.Cutoff = Util.TimeKey(DateTime.Now);
                    steps.Add(st);
                    Log.Write("Jadwal hari ini DITUNDA " + st.Minutes + " menit (" + (st.OnlyUnrung ? "bel yang belum berbunyi dan seterusnya, setelah " + st.Cutoff : "semua bel") + ")");
                }
                else if (d.Action == 1)
                {
                    if (steps.Count > 0) steps.RemoveAt(steps.Count - 1);
                    Log.Write("Penundaan terakhir hari ini dibatalkan");
                }
                else
                {
                    steps.Clear();
                    Log.Write("Penundaan hari ini dikembalikan ke jam asli");
                }
                if (steps.Count == 0) Store.Cfg.Delays.Remove(key);
                Store.Save();
                RefreshAll();
            }
        }

        void ClearOverride(DateTime date, string from)
        {
            string key = Util.DateKey(date);
            if (!Store.Cfg.Overrides.ContainsKey(key)) return;
            int n = (Store.Cfg.Overrides[key] == null) ? 0 : Store.Cfg.Overrides[key].Count;
            if (!UI.Confirm(this, "Kembalikan tanggal " + Util.NiceDate(date) + " ke jadwal normal?\n\nPerubahan khusus tanggal itu (" + n + " bel) akan DIHAPUS dan diganti jadwal dari aturan.")) return;
            Store.Backup("hapus-perubahan-tanggal");
            Store.Cfg.Overrides.Remove(key);
            Store.Save();
            Log.Write("Perubahan khusus tanggal " + key + " dihapus lewat tombol di tab " + from + " (cadangan tersimpan di folder backup)");
            RefreshAll();
        }
    }
}
