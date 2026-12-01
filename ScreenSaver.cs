using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace BelSekolah
{
    // Data yang digambar screensaver (diperbarui tiap detik oleh form utama).
    public class SsInfo
    {
        public DateTime Now;
        public DayPlan Plan;
        public int NextIndex = -1;
        public string PauseText = "";
    }

    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [DllImport("user32.dll")]
        static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("user32.dll")]
        static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        // Detik sejak input terakhir (mouse/keyboard) di seluruh Windows.
        public static double IdleSeconds()
        {
            try
            {
                LASTINPUTINFO li = new LASTINPUTINFO();
                li.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
                if (!GetLastInputInfo(ref li)) return 0;
                uint nowTick = unchecked((uint)Environment.TickCount);
                uint idle = unchecked(nowTick - li.dwTime);
                return idle / 1000.0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        // Matikan layar monitor (WM_SYSCOMMAND, SC_MONITORPOWER, 2). Monitor menyala lagi saat mouse/keyboard disentuh.
        public static void MonitorOff(IntPtr hwnd)
        {
            SendMessage(hwnd, 0x0112, (IntPtr)0xF170, (IntPtr)2);
        }
    }

    public static class SsRenderer
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static readonly StringFormat GT = StringFormat.GenericTypographic;
        static readonly StringFormat GTrim = MakeTrim();

        static StringFormat MakeTrim()
        {
            StringFormat sf = new StringFormat(StringFormat.GenericTypographic);
            sf.Trimming = StringTrimming.EllipsisCharacter;
            sf.FormatFlags = StringFormatFlags.NoWrap;
            return sf;
        }

        public static Color ParseColor(string s, Color fallback)
        {
            try
            {
                if (!string.IsNullOrEmpty(s)) return ColorTranslator.FromHtml(s);
            }
            catch (Exception)
            {
            }
            return fallback;
        }

        public static string ColorText(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        // t = 0 -> warna a, t = 1 -> warna b
        public static Color Blend(Color a, Color b, double t)
        {
            int r = (int)(a.R * (1 - t) + b.R * t);
            int g = (int)(a.G * (1 - t) + b.G * t);
            int bl = (int)(a.B * (1 - t) + b.B * t);
            return Color.FromArgb(r, g, bl);
        }

        static Font MakeFont(string name, float px)
        {
            if (px < 8f) px = 8f;
            try
            {
                return new Font(name, px, FontStyle.Regular, GraphicsUnit.Pixel);
            }
            catch (Exception)
            {
                return new Font(FontFamily.GenericSansSerif, px, FontStyle.Regular, GraphicsUnit.Pixel);
            }
        }

        static float MeasureW(Graphics g, string s, Font f)
        {
            SizeF sz = g.MeasureString(s, f, 100000, GT);
            return sz.Width;
        }

        static void DrawC(Graphics g, string s, Font f, Brush b, float cx, float y)
        {
            float w = MeasureW(g, s, f);
            g.DrawString(s, f, b, cx - w / 2f, y, GT);
        }

        static void NextTexts(SsInfo info, out string next, out string sub)
        {
            DayPlan p = info.Plan;
            sub = "";
            if (info.NextIndex >= 0 && info.NextIndex < p.Bells.Count)
            {
                Bell b = p.Bells[info.NextIndex];
                next = "Bel berikutnya " + b.Time.Substring(0, 5) + "  -  " + b.Name;
                sub = "dalam " + Util.Hms(info.Now.Date + b.TimeOfDay() - info.Now);
            }
            else if (p.Bells.Count > 0)
            {
                next = "Semua bel hari ini sudah selesai";
            }
            else if (p.Kind == "holiday")
            {
                next = p.Source;
            }
            else
            {
                next = "Tidak ada bel hari ini";
            }
        }

        static string StatusText(SsInfo info)
        {
            List<string> parts = new List<string>();
            if (!string.IsNullOrEmpty(info.PauseText)) parts.Add(info.PauseText);
            if (info.Plan != null && info.Plan.DelaySteps > 0) parts.Add("Jadwal ditunda " + info.Plan.DelayMinutes + " menit");
            return string.Join("   |   ", parts.ToArray());
        }

        public static void Draw(Graphics g, Rectangle r, SsInfo info, Config c, bool drift)
        {
            Color back = ParseColor(c.SsBackColor, Color.Black);
            using (SolidBrush bb = new SolidBrush(back)) g.FillRectangle(bb, r);
            if (c.SsStyle == 2 || info == null || info.Plan == null) return;

            try
            {
                Color text = ParseColor(c.SsTextColor, Color.FromArgb(232, 230, 224));
                Color accent = ParseColor(c.SsAccentColor, Color.FromArgb(239, 159, 39));
                Color muted = Blend(text, back, 0.5);
                string fn = string.IsNullOrEmpty(c.SsFontName) ? "Segoe UI" : c.SsFontName;

                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

                float ox = 0f;
                float oy = 0f;
                if (drift)
                {
                    // geser posisi pelan tiap menit agar layar tidak "terbakar"
                    int step = info.Now.Hour * 60 + info.Now.Minute;
                    ox = (float)(Math.Sin(step * 0.7) * r.Width * 0.05);
                    oy = (float)(Math.Cos(step * 1.3) * r.Height * 0.05);
                }

                if (c.SsStyle == 1) DrawBoard(g, r, info, c, fn, back, text, muted, accent, ox, oy);
                else DrawClock(g, r, info, fn, text, muted, accent, ox, oy);
            }
            catch (Exception)
            {
            }
        }

        static void DrawClock(Graphics g, Rectangle r, SsInfo info, string fn, Color text, Color muted, Color accent, float ox, float oy)
        {
            float W = r.Width;
            float H = r.Height;
            float cx = r.Left + W / 2f + ox;
            string nextText;
            string subText;
            NextTexts(info, out nextText, out subText);
            string status = StatusText(info);
            string hm = info.Now.ToString("HH:mm", Inv);
            string sec = info.Now.ToString("ss", Inv);
            string dateText = Util.NiceDate(info.Now);

            using (Font fTime = MakeFont(fn, H * 0.22f))
            using (Font fSec = MakeFont(fn, H * 0.07f))
            using (Font fDate = MakeFont(fn, H * 0.045f))
            using (Font fNext = MakeFont(fn, H * 0.05f))
            using (Font fSub = MakeFont(fn, H * 0.036f))
            using (SolidBrush bText = new SolidBrush(text))
            using (SolidBrush bMuted = new SolidBrush(muted))
            using (SolidBrush bAccent = new SolidBrush(accent))
            {
                float hTime = fTime.GetHeight(g);
                float hSec = fSec.GetHeight(g);
                float hDate = fDate.GetHeight(g);
                float hNext = fNext.GetHeight(g);
                float hSub = fSub.GetHeight(g);

                float total = hTime + H * 0.02f + hDate + H * 0.06f + hNext + hSub;
                if (status.Length > 0) total += H * 0.05f + hSub;
                float y = r.Top + (H - total) / 2f + oy;

                float wHm = MeasureW(g, hm, fTime);
                float wSec = MeasureW(g, sec, fSec);
                float gap = H * 0.015f;
                float x = cx - (wHm + gap + wSec) / 2f;
                g.DrawString(hm, fTime, bText, x, y, GT);
                g.DrawString(sec, fSec, bMuted, x + wHm + gap, y + (hTime - hSec) * 0.78f, GT);

                y += hTime + H * 0.02f;
                DrawC(g, dateText, fDate, bMuted, cx, y);

                y += hDate + H * 0.06f;
                DrawC(g, nextText, fNext, bText, cx, y);

                y += hNext;
                if (subText.Length > 0) DrawC(g, subText, fSub, bMuted, cx, y);

                y += hSub;
                if (status.Length > 0)
                {
                    y += H * 0.05f;
                    DrawC(g, status, fSub, bAccent, cx, y);
                }
            }
        }

        static void DrawBoard(Graphics g, Rectangle r, SsInfo info, Config c, string fn, Color back, Color text, Color muted, Color accent, float ox, float oy)
        {
            float W = r.Width;
            float H = r.Height;
            float lx = r.Left + W * 0.06f + ox;
            float top = r.Top + H * 0.08f + oy;
            string nextText;
            string subText;
            NextTexts(info, out nextText, out subText);
            string status = StatusText(info);
            string hm = info.Now.ToString("HH:mm", Inv);
            string sec = info.Now.ToString("ss", Inv);
            string dateText = Util.NiceDate(info.Now);
            string school = (c.SsSchoolName == null) ? "" : c.SsSchoolName;
            DayPlan plan = info.Plan;

            using (Font fSchool = MakeFont(fn, H * 0.04f))
            using (Font fTime = MakeFont(fn, H * 0.17f))
            using (Font fSec = MakeFont(fn, H * 0.06f))
            using (Font fDate = MakeFont(fn, H * 0.042f))
            using (Font fNext = MakeFont(fn, H * 0.04f))
            using (Font fSub = MakeFont(fn, H * 0.034f))
            using (Font fTitle = MakeFont(fn, H * 0.036f))
            using (Font fRow = MakeFont(fn, H * 0.036f))
            using (SolidBrush bText = new SolidBrush(text))
            using (SolidBrush bMuted = new SolidBrush(muted))
            using (SolidBrush bAccent = new SolidBrush(accent))
            using (SolidBrush bHi = new SolidBrush(Blend(accent, back, 0.82)))
            {
                // ---- kolom kiri: jam, tanggal, bel berikutnya
                float y = top;
                if (school.Length > 0) g.DrawString(school, fSchool, bMuted, new RectangleF(lx, y, W * 0.46f, fSchool.GetHeight(g) * 1.3f), GTrim);
                y += H * 0.10f;

                float hTime = fTime.GetHeight(g);
                float wHm = MeasureW(g, hm, fTime);
                g.DrawString(hm, fTime, bText, lx, y, GT);
                g.DrawString(sec, fSec, bMuted, lx + wHm + H * 0.012f, y + (hTime - fSec.GetHeight(g)) * 0.78f, GT);

                y += hTime + H * 0.01f;
                g.DrawString(dateText, fDate, bMuted, lx, y, GT);

                y += fDate.GetHeight(g) + H * 0.07f;
                g.DrawString(nextText, fNext, bText, new RectangleF(lx, y, W * 0.46f, fNext.GetHeight(g) * 1.3f), GTrim);

                y += fNext.GetHeight(g);
                if (subText.Length > 0) g.DrawString(subText, fSub, bMuted, lx, y, GT);

                y += fSub.GetHeight(g);
                if (status.Length > 0)
                {
                    y += H * 0.04f;
                    g.DrawString(status, fSub, bAccent, new RectangleF(lx, y, W * 0.46f, fSub.GetHeight(g) * 1.3f), GTrim);
                }

                // ---- kolom kanan: daftar bel hari ini
                float rx = r.Left + W * 0.55f + ox;
                float rw = W * 0.39f;
                float ry = top;
                g.DrawString("Jadwal hari ini", fTitle, bMuted, rx, ry, GT);
                ry += H * 0.085f;

                List<Bell> bells = plan.Bells;
                if (bells.Count == 0)
                {
                    g.DrawString(plan.Source, fRow, bMuted, new RectangleF(rx, ry, rw, H * 0.3f));
                    return;
                }

                float rowH = H * 0.07f;
                int maxRows = (int)((r.Bottom - H * 0.06f - ry) / rowH);
                if (maxRows < 1) maxRows = 1;
                int first = 0;
                if (info.NextIndex >= 0) first = Math.Max(0, info.NextIndex - 2);
                if (first + maxRows > bells.Count) first = Math.Max(0, bells.Count - maxRows);
                float rowFontH = fRow.GetHeight(g);

                for (int i = 0; i < maxRows && first + i < bells.Count; i++)
                {
                    int idx = first + i;
                    Bell b = bells[idx];
                    bool isNext = (idx == info.NextIndex);
                    bool passed = (info.Now.Date + b.TimeOfDay() <= info.Now);
                    float yy = ry + i * rowH;
                    if (isNext) g.FillRectangle(bHi, rx - H * 0.02f, yy - (rowH - rowFontH) / 2f, rw + H * 0.04f, rowH);
                    Brush br = isNext ? (Brush)bAccent : (passed ? (Brush)bMuted : (Brush)bText);
                    g.DrawString(b.Time.Substring(0, 5), fRow, br, rx, yy, GT);
                    g.DrawString(b.Name, fRow, br, new RectangleF(rx + W * 0.08f, yy, rw - W * 0.08f, rowFontH * 1.3f), GTrim);
                }
            }
        }
    }

    // Layar penuh screensaver (satu per monitor).
    public class ScreenSaverForm : Form
    {
        SsInfo info;
        readonly bool preview;
        Point firstMouse;
        bool gotFirst;
        Timer autoClose;
        bool cursorHidden;
        public event EventHandler DismissRequested;

        public ScreenSaverForm(Rectangle bounds, bool preview, SsInfo info)
        {
            this.preview = preview;
            this.info = info;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = bounds;
            TopMost = true;
            ShowInTaskbar = false;
            KeyPreview = true;
            BackColor = SsRenderer.ParseColor(Store.Cfg.SsBackColor, Color.Black);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            if (preview)
            {
                autoClose = new Timer();
                autoClose.Interval = 20000;
                autoClose.Tick += delegate { Dismiss(); };
                autoClose.Start();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (!cursorHidden)
            {
                cursorHidden = true;
                System.Windows.Forms.Cursor.Hide();
            }
        }

        void Dismiss()
        {
            if (DismissRequested != null) DismissRequested(this, EventArgs.Empty);
            else Close();
        }

        public void SetInfo(SsInfo i)
        {
            info = i;
            Invalidate();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            Dismiss();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Dismiss();
        }

        // Gerakan mouse kecil (senggolan) diabaikan; baru menutup bila bergeser >= 12 piksel.
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (preview) return;
            Point p = Control.MousePosition;
            if (!gotFirst)
            {
                gotFirst = true;
                firstMouse = p;
                return;
            }
            if (Math.Abs(p.X - firstMouse.X) >= 12 || Math.Abs(p.Y - firstMouse.Y) >= 12) Dismiss();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            SsRenderer.Draw(e.Graphics, ClientRectangle, info, Store.Cfg, !preview);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (autoClose != null) autoClose.Dispose();
            if (cursorHidden)
            {
                cursorHidden = false;
                System.Windows.Forms.Cursor.Show();
            }
            base.OnFormClosed(e);
        }
    }

    // Panel pratinjau kecil di tab Screensaver.
    public class SsPreviewPanel : Panel
    {
        public SsInfo Info;

        public SsPreviewPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            SsRenderer.Draw(e.Graphics, ClientRectangle, Info, Store.Cfg, false);
        }
    }
}
