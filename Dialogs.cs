using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

namespace BelSekolah
{
    public class BaseDialog : Form
    {
        protected Button btnOk;
        protected Button btnCancel;

        public BaseDialog(string title, int w, int h)
        {
            Text = title;
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(w, h);

            btnOk = UI.Btn(this, "OK", w - 184, h - 42, 84, 30, null);
            btnCancel = UI.Btn(this, "Batal", w - 94, h - 42, 84, 30, null);
            btnCancel.DialogResult = DialogResult.Cancel;
            AcceptButton = btnOk;
            CancelButton = btnCancel;
            btnOk.Click += OkClicked;
        }

        void OkClicked(object sender, EventArgs e)
        {
            if (Collect()) DialogResult = DialogResult.OK;
        }

        // Validasi dan ambil isi form. Return false untuk menahan dialog tetap terbuka.
        protected virtual bool Collect()
        {
            return true;
        }
    }

    // ---------------------------------------------------------------- Bel
    public class BellDialog : BaseDialog
    {
        DateTimePicker dtpTime;
        TextBox txtName;
        TextBox txtSound;
        NumericUpDown numVol;
        NumericUpDown numRep;
        NumericUpDown numMax;
        ComboBox cmbLib;
        public Bell Result;

        public BellDialog(Bell b, bool isNew) : base(isNew ? "Tambah bel" : "Ubah bel", 490, 340)
        {
            UI.Lbl(this, "Jam bel (jam:menit:detik)", 15, 18, 170, 20);
            dtpTime = UI.TimePick(this, 190, 15, 110, "HH:mm:ss");
            dtpTime.Value = DateTime.Today.Add(b.TimeOfDay());

            UI.Lbl(this, "Nama bel", 15, 53, 170, 20);
            txtName = UI.Txt(this, 190, 50, 285);
            txtName.Text = b.Name;

            UI.Lbl(this, "Pilih dari Daftar Bel", 15, 90, 170, 20);
            cmbLib = UI.Combo(this, 190, 87, 285);
            cmbLib.Items.Add("(pilih manual / bel bawaan)");
            foreach (SoundItem si in Store.Cfg.Sounds) cmbLib.Items.Add(si.Name);

            UI.Lbl(this, "File suara (kosong = bel bawaan)", 15, 125, 300, 20);
            txtSound = UI.Txt(this, 15, 147, 355);
            txtSound.Text = b.Sound;
            UI.Btn(this, "Pilih...", 378, 145, 97, 27, delegate { PickSound(); });

            UI.Lbl(this, "Volume (0-100)", 15, 190, 100, 20);
            numVol = UI.Num(this, 115, 187, 60, 0, 100, b.Volume);
            UI.Lbl(this, "Diulang", 200, 190, 55, 20);
            numRep = UI.Num(this, 258, 187, 50, 1, 9, b.Repeat);
            UI.Lbl(this, "Maks. detik (0 = sampai selesai)", 15, 225, 230, 20);
            numMax = UI.Num(this, 250, 222, 70, 0, 3600, b.MaxSeconds);

            UI.Btn(this, "Tes bunyi", 15, 290, 90, 30, delegate { TestSound(); });
            UI.Btn(this, "Stop", 111, 290, 70, 30, delegate { Program.Player.StopTest(); });

            SoundItem match = Store.Cfg.FindSoundByFile(b.Sound);
            int idx = (match == null) ? 0 : cmbLib.Items.IndexOf(match.Name);
            cmbLib.SelectedIndex = (idx < 0) ? 0 : idx;
            cmbLib.SelectedIndexChanged += LibChanged;
        }

        void LibChanged(object sender, EventArgs e)
        {
            if (cmbLib.SelectedIndex <= 0) return;
            SoundItem si = Store.Cfg.FindSound((string)cmbLib.SelectedItem);
            if (si == null) return;
            txtSound.Text = si.FilePath;
            numVol.Value = si.Volume;
            numRep.Value = si.Repeat;
            numMax.Value = si.MaxSeconds;
            string cur = txtName.Text.Trim();
            if (cur.Length == 0 || cur == "Bel") txtName.Text = si.Name;
        }

        void PickSound()
        {
            string f = UI.PickSoundFile(this);
            if (f == null) return;
            txtSound.Text = f;
            cmbLib.SelectedIndex = 0;
        }

        void TestSound()
        {
            string err;
            string file = AudioPlayer.ResolveSound(txtSound.Text.Trim());
            if (!Program.Player.PlayTest(file, (int)numVol.Value, (int)numRep.Value, (int)numMax.Value, out err))
                UI.Warn(this, err);
        }

        protected override bool Collect()
        {
            Bell r = new Bell();
            r.Time = dtpTime.Value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            r.Name = txtName.Text.Trim();
            if (r.Name.Length == 0) r.Name = "Bel";
            r.Sound = txtSound.Text.Trim();
            r.Volume = (int)numVol.Value;
            r.Repeat = (int)numRep.Value;
            r.MaxSeconds = (int)numMax.Value;
            Result = r;
            return true;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Program.Player.StopTest();
            base.OnFormClosed(e);
        }
    }

    // ---------------------------------------------------------------- Daftar Bel
    public class SoundDialog : BaseDialog
    {
        TextBox txtName;
        TextBox txtFile;
        NumericUpDown numVol;
        NumericUpDown numRep;
        NumericUpDown numMax;
        string originalName;
        public SoundItem Result;

        public SoundDialog(SoundItem s, bool isNew) : base(isNew ? "Tambah bel ke daftar" : "Ubah bel di daftar", 490, 300)
        {
            originalName = s.Name;

            UI.Lbl(this, "Nama bel", 15, 18, 170, 20);
            txtName = UI.Txt(this, 190, 15, 285);
            txtName.Text = s.Name;

            UI.Lbl(this, "File suara (kosong = bel bawaan)", 15, 53, 300, 20);
            txtFile = UI.Txt(this, 15, 75, 355);
            txtFile.Text = s.FilePath;
            UI.Btn(this, "Pilih...", 378, 73, 97, 27, delegate { PickFile(); });

            UI.Lbl(this, "Volume (0-100)", 15, 120, 100, 20);
            numVol = UI.Num(this, 115, 117, 60, 0, 100, s.Volume);
            UI.Lbl(this, "Diulang", 200, 120, 55, 20);
            numRep = UI.Num(this, 258, 117, 50, 1, 9, s.Repeat);
            UI.Lbl(this, "Maks. detik (0 = sampai selesai)", 15, 155, 230, 20);
            numMax = UI.Num(this, 250, 152, 70, 0, 3600, s.MaxSeconds);

            UI.Lbl(this, "Pengaturan ini ikut tersalin ke jadwal saat bel dipilih dari daftar.", 15, 190, 460, 20);

            UI.Btn(this, "Tes bunyi", 15, 250, 90, 30, delegate { TestSound(); });
            UI.Btn(this, "Stop", 111, 250, 70, 30, delegate { Program.Player.StopTest(); });
        }

        void PickFile()
        {
            string f = UI.PickSoundFile(this);
            if (f == null) return;
            txtFile.Text = f;
            if (txtName.Text.Trim().Length == 0) txtName.Text = Path.GetFileNameWithoutExtension(f);
        }

        void TestSound()
        {
            string err;
            string file = AudioPlayer.ResolveSound(txtFile.Text.Trim());
            if (!Program.Player.PlayTest(file, (int)numVol.Value, (int)numRep.Value, (int)numMax.Value, out err))
                UI.Warn(this, err);
        }

        protected override bool Collect()
        {
            string name = txtName.Text.Trim();
            if (name.Length == 0)
            {
                UI.Warn(this, "Isi nama bel dulu.");
                return false;
            }
            SoundItem other = Store.Cfg.FindSound(name);
            if (other != null && !string.Equals(name, originalName, StringComparison.OrdinalIgnoreCase))
            {
                UI.Warn(this, "Nama bel itu sudah ada di daftar. Pakai nama lain.");
                return false;
            }
            SoundItem r = new SoundItem();
            r.Name = name;
            r.FilePath = txtFile.Text.Trim();
            r.Volume = (int)numVol.Value;
            r.Repeat = (int)numRep.Value;
            r.MaxSeconds = (int)numMax.Value;
            Result = r;
            return true;
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            Program.Player.StopTest();
            base.OnFormClosed(e);
        }
    }

    // ---------------------------------------------------------------- Aturan jadwal
    public class RuleDialog : BaseDialog
    {
        TextBox txtName;
        ComboBox cmbKind;
        ComboBox cmbTemplate;
        CheckBox[] chkDays = new CheckBox[7];
        CheckBox chkRange;
        DateTimePicker dtpStart;
        DateTimePicker dtpEnd;
        DateTimePicker dtpFrom;
        DateTimePicker dtpTo;
        ListBox lbDates;
        List<string> dates = new List<string>();
        public Rule Result;

        public RuleDialog(Rule r, bool isNew) : base(isNew ? "Tambah aturan jadwal" : "Ubah aturan jadwal", 560, 590)
        {
            UI.Lbl(this, "Nama aturan", 15, 18, 130, 20);
            txtName = UI.Txt(this, 150, 15, 395);
            txtName.Text = r.Name;

            UI.Lbl(this, "Jenis aturan", 15, 53, 130, 20);
            cmbKind = UI.Combo(this, 150, 50, 395);
            cmbKind.Items.Add("Reguler - jadwal harian/mingguan");
            cmbKind.Items.Add("Khusus - diutamakan, menimpa hari libur");
            cmbKind.SelectedIndex = (r.Kind == 1) ? 1 : 0;

            UI.Lbl(this, "Template yang dipakai", 15, 88, 130, 20);
            cmbTemplate = UI.Combo(this, 150, 85, 395);
            foreach (Template t in Store.Cfg.Templates) cmbTemplate.Items.Add(t.Name);
            int ti = cmbTemplate.Items.IndexOf(r.Template);
            if (ti < 0 && cmbTemplate.Items.Count > 0) ti = 0;
            cmbTemplate.SelectedIndex = ti;

            // --- hari
            GroupBox gbDays = UI.Group(this, "Berlaku pada hari", 15, 120, 530, 92);
            for (int i = 0; i < 7; i++)
            {
                int dow = Util.DayOrder[i];
                CheckBox c = UI.Chk(gbDays, Util.DayNames[dow], 10 + i * 73, 22, 72);
                c.Checked = (r.DaysMask & (1 << dow)) != 0;
                chkDays[i] = c;
            }
            UI.Btn(gbDays, "Sen-Jum", 10, 55, 80, 26, delegate { SetDays(0x3E); });
            UI.Btn(gbDays, "Sen-Sab", 96, 55, 80, 26, delegate { SetDays(0x7E); });
            UI.Btn(gbDays, "Setiap hari", 182, 55, 90, 26, delegate { SetDays(0x7F); });
            UI.Btn(gbDays, "Kosongkan", 278, 55, 90, 26, delegate { SetDays(0); });

            // --- periode
            GroupBox gbRange = UI.Group(this, "Periode berlaku (membatasi hari di atas)", 15, 220, 530, 62);
            chkRange = UI.Chk(gbRange, "Batasi periode", 10, 24, 120);
            UI.Lbl(gbRange, "Mulai", 140, 27, 40, 20);
            dtpStart = UI.DatePick(gbRange, 182, 23, 135);
            UI.Lbl(gbRange, "Sampai", 330, 27, 50, 20);
            dtpEnd = UI.DatePick(gbRange, 383, 23, 135);
            chkRange.Checked = r.HasRange;
            DateTime s, e;
            if (Util.TryParseDate(r.Start, out s)) dtpStart.Value = s;
            if (Util.TryParseDate(r.End, out e)) dtpEnd.Value = e;

            // --- tanggal tertentu
            GroupBox gbDates = UI.Group(this, "Tanggal tertentu (opsional, boleh banyak)", 15, 290, 530, 232);
            lbDates = new ListBox();
            lbDates.SetBounds(10, 22, 250, 198);
            lbDates.SelectionMode = SelectionMode.MultiExtended;
            gbDates.Controls.Add(lbDates);

            UI.Lbl(gbDates, "Dari", 275, 26, 40, 20);
            dtpFrom = UI.DatePick(gbDates, 320, 22, 135);
            UI.Lbl(gbDates, "Sampai", 275, 60, 45, 20);
            dtpTo = UI.DatePick(gbDates, 320, 56, 135);
            UI.Btn(gbDates, "Tambah tanggal/rentang", 275, 92, 180, 28, delegate { AddDates(); });
            UI.Btn(gbDates, "Hapus yang dipilih", 275, 126, 180, 28, delegate { RemoveSelectedDates(); });
            UI.Btn(gbDates, "Hapus semua", 275, 160, 180, 28, delegate { dates.Clear(); RefreshDates(); });
            UI.Lbl(gbDates, "Isi 'Dari' dan 'Sampai' sama untuk satu tanggal.", 275, 192, 245, 30);

            if (r.Dates != null) dates.AddRange(r.Dates);
            dates.Sort(StringComparer.Ordinal);
            RefreshDates();
        }

        void SetDays(int mask)
        {
            for (int i = 0; i < 7; i++)
            {
                int dow = Util.DayOrder[i];
                chkDays[i].Checked = (mask & (1 << dow)) != 0;
            }
        }

        void RefreshDates()
        {
            lbDates.Items.Clear();
            foreach (string k in dates)
            {
                DateTime d;
                if (Util.TryParseDate(k, out d)) lbDates.Items.Add(Util.NiceDate(d));
            }
        }

        void AddDates()
        {
            DateTime a = dtpFrom.Value.Date;
            DateTime b = dtpTo.Value.Date;
            if (b < a)
            {
                DateTime tmp = a;
                a = b;
                b = tmp;
            }
            if ((b - a).TotalDays > 400)
            {
                UI.Warn(this, "Rentang terlalu panjang (maksimal 400 hari). Gunakan 'Periode berlaku' untuk rentang panjang.");
                return;
            }
            for (DateTime d = a; d <= b; d = d.AddDays(1))
            {
                string k = Util.DateKey(d);
                if (!dates.Contains(k)) dates.Add(k);
            }
            dates.Sort(StringComparer.Ordinal);
            RefreshDates();
        }

        void RemoveSelectedDates()
        {
            List<int> idx = new List<int>();
            foreach (int i in lbDates.SelectedIndices) idx.Add(i);
            idx.Sort();
            for (int j = idx.Count - 1; j >= 0; j--) dates.RemoveAt(idx[j]);
            RefreshDates();
        }

        protected override bool Collect()
        {
            if (cmbTemplate.SelectedIndex < 0)
            {
                UI.Warn(this, "Pilih template yang akan dipakai.");
                return false;
            }
            int mask = 0;
            for (int i = 0; i < 7; i++)
            {
                if (chkDays[i].Checked) mask |= (1 << Util.DayOrder[i]);
            }
            if (mask == 0 && dates.Count == 0)
            {
                UI.Warn(this, "Pilih minimal satu hari atau satu tanggal tertentu.");
                return false;
            }
            if (chkRange.Checked && dtpEnd.Value.Date < dtpStart.Value.Date)
            {
                UI.Warn(this, "Tanggal 'Sampai' tidak boleh lebih awal dari 'Mulai'.");
                return false;
            }
            Rule r = new Rule();
            r.Template = (string)cmbTemplate.SelectedItem;
            r.Name = txtName.Text.Trim();
            if (r.Name.Length == 0) r.Name = r.Template;
            r.Kind = cmbKind.SelectedIndex;
            r.DaysMask = mask;
            r.HasRange = chkRange.Checked;
            r.Start = Util.DateKey(dtpStart.Value);
            r.End = Util.DateKey(dtpEnd.Value);
            r.Dates = new List<string>(dates);
            Result = r;
            return true;
        }
    }

    // ---------------------------------------------------------------- Libur
    public class HolidayDialog : BaseDialog
    {
        TextBox txtName;
        DateTimePicker dtpStart;
        DateTimePicker dtpEnd;
        public Holiday Result;

        public HolidayDialog(Holiday h, bool isNew) : base(isNew ? "Tambah hari libur" : "Ubah hari libur", 430, 190)
        {
            UI.Lbl(this, "Nama libur", 15, 18, 100, 20);
            txtName = UI.Txt(this, 120, 15, 295);
            txtName.Text = h.Name;

            UI.Lbl(this, "Mulai tanggal", 15, 55, 100, 20);
            dtpStart = UI.DatePick(this, 120, 52, 140);
            UI.Lbl(this, "Sampai tanggal", 15, 90, 100, 20);
            dtpEnd = UI.DatePick(this, 120, 87, 140);

            DateTime s, e;
            if (Util.TryParseDate(h.Start, out s)) dtpStart.Value = s;
            if (Util.TryParseDate(h.End, out e)) dtpEnd.Value = e;
        }

        protected override bool Collect()
        {
            if (dtpEnd.Value.Date < dtpStart.Value.Date)
            {
                UI.Warn(this, "Tanggal 'Sampai' tidak boleh lebih awal dari 'Mulai'.");
                return false;
            }
            Holiday h = new Holiday();
            h.Name = txtName.Text.Trim();
            if (h.Name.Length == 0) h.Name = "Libur";
            h.Start = Util.DateKey(dtpStart.Value);
            h.End = Util.DateKey(dtpEnd.Value);
            Result = h;
            return true;
        }
    }

    // ---------------------------------------------------------------- Input teks sederhana
    public class PromptDialog : BaseDialog
    {
        TextBox txt;
        public string Value;

        public PromptDialog(string title, string label, string initial) : base(title, 400, 130)
        {
            UI.Lbl(this, label, 15, 15, 370, 20);
            txt = UI.Txt(this, 15, 40, 370);
            txt.Text = initial;
            txt.SelectAll();
        }

        protected override bool Collect()
        {
            string v = txt.Text.Trim();
            if (v.Length == 0) return false;
            Value = v;
            return true;
        }

        public static string Ask(IWin32Window owner, string title, string label, string initial)
        {
            using (PromptDialog d = new PromptDialog(title, label, initial))
            {
                if (d.ShowDialog(owner) == DialogResult.OK) return d.Value;
            }
            return null;
        }
    }

    // ---------------------------------------------------------------- Edit jadwal satu tanggal
    public class OverrideDialog : BaseDialog
    {
        BellListEditor editor;
        List<Bell> work;
        public List<Bell> Result;

        public OverrideDialog(DateTime date, string source, List<Bell> bells) : base("Edit jadwal khusus tanggal ini", 660, 640)
        {
            work = bells;
            Label l1 = UI.Lbl(this, Util.NiceDate(date), 15, 10, 630, 24);
            l1.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            UI.Lbl(this, "Asal jadwal: " + source, 15, 36, 630, 20);
            UI.Lbl(this, "Perubahan di sini HANYA berlaku untuk tanggal ini. Template tidak ikut berubah.", 15, 58, 630, 20);

            editor = new BellListEditor();
            editor.Location = new Point(15, 85);
            editor.Size = new Size(630, 450);
            Controls.Add(editor);
            editor.SetBells(work);
            btnOk.Text = "Simpan";
        }

        protected override bool Collect()
        {
            Result = Config.SortedCopy(work);
            return true;
        }
    }

    // ---------------------------------------------------------------- Tunda jadwal hari ini
    public class DelayDialog : BaseDialog
    {
        NumericUpDown numMin;
        RadioButton rbUnrung;
        RadioButton rbAll;
        Label lblWarn;
        Label lblPrev;
        DateTime now;
        List<Bell> bells;
        int rungCount;
        public int Action;       // 0 = terapkan, 1 = batalkan penundaan terakhir, 2 = kembalikan semua
        public int Minutes;
        public bool OnlyUnrung;

        public DelayDialog(DateTime nowTime, DayPlan plan) : base("Tunda jadwal hari ini", 620, 430)
        {
            now = nowTime;
            bells = plan.Bells;
            rungCount = bells.Count(b => now.Date + b.TimeOfDay() <= now);

            Label l1 = UI.Lbl(this, Util.NiceDate(now), 15, 12, 590, 24);
            l1.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            string status = (plan.DelaySteps > 0)
                ? "Jadwal hari ini sedang ditunda (total " + plan.DelayMinutes + " menit, " + plan.DelaySteps + " kali). Penundaan baru ditambahkan di atasnya."
                : "Jadwal hari ini belum ditunda.";
            UI.Lbl(this, status, 15, 40, 590, 36);

            UI.Lbl(this, "Tunda selama (menit)", 15, 90, 150, 20);
            numMin = UI.Num(this, 170, 87, 70, 1, 600, 30);
            int[] quick = new int[] { 5, 10, 15, 30, 45, 60 };
            int qx = 260;
            foreach (int q in quick)
            {
                int val = q;
                UI.Btn(this, "+" + q, qx, 85, 52, 27, delegate { numMin.Value = val; });
                qx += 58;
            }

            GroupBox gb = UI.Group(this, "Bel yang ditunda", 15, 125, 590, 96);
            rbUnrung = new RadioButton();
            rbUnrung.Text = "Hanya bel yang belum berbunyi dan seterusnya";
            rbUnrung.SetBounds(12, 26, 560, 22);
            rbUnrung.Checked = true;
            gb.Controls.Add(rbUnrung);
            rbAll = new RadioButton();
            rbAll.Text = "Semua bel hari ini (termasuk yang sudah berbunyi)";
            rbAll.SetBounds(12, 58, 560, 22);
            gb.Controls.Add(rbAll);

            lblWarn = UI.Lbl(this, "", 15, 230, 590, 40);
            lblWarn.ForeColor = Color.Firebrick;
            lblPrev = UI.Lbl(this, "", 15, 278, 590, 40);

            UI.Btn(this, "Kembalikan jam asli", 15, 388, 170, 30, delegate { Finish(2); }).Enabled = (plan.DelaySteps > 0);
            UI.Btn(this, "Batalkan penundaan terakhir", 191, 388, 200, 30, delegate { Finish(1); }).Enabled = (plan.DelaySteps > 0);
            btnOk.Text = "Terapkan";
            btnCancel.Text = "Tutup";

            numMin.ValueChanged += delegate { UpdateInfo(); };
            rbUnrung.CheckedChanged += delegate { UpdateInfo(); };
            rbAll.CheckedChanged += delegate { UpdateInfo(); };
            UpdateInfo();
        }

        void Finish(int action)
        {
            Action = action;
            DialogResult = DialogResult.OK;
        }

        void UpdateInfo()
        {
            int m = (int)numMin.Value;
            lblWarn.Text = (rbAll.Checked && rungCount > 0)
                ? "Perhatian: " + rungCount + " bel sudah berbunyi hari ini. Jika jam barunya masih di depan, bel itu akan berbunyi lagi."
                : "";

            Bell target = null;
            foreach (Bell b in bells)
            {
                bool unrung = (now.Date + b.TimeOfDay() > now);
                if (rbAll.Checked || unrung)
                {
                    target = b;
                    break;
                }
            }
            if (target == null)
            {
                lblPrev.Text = "Tidak ada bel yang terpengaruh.";
                return;
            }
            TimeSpan t = target.TimeOfDay();
            TimeSpan t2 = t + TimeSpan.FromMinutes(m);
            lblPrev.Text = "Contoh: \"" + target.Name + "\" " + Util.Hms(t) + " menjadi " + Util.Hms(t2) +
                (t2 >= TimeSpan.FromHours(24) ? " (melewati tengah malam, bel dilewati)" : "");
        }

        protected override bool Collect()
        {
            if (bells.Count == 0)
            {
                UI.Warn(this, "Tidak ada bel hari ini yang bisa ditunda.");
                return false;
            }
            Action = 0;
            Minutes = (int)numMin.Value;
            OnlyUnrung = rbUnrung.Checked;
            return true;
        }
    }

    // ---------------------------------------------------------------- Hitung mundur shutdown
    public class CountdownForm : Form
    {
        int remaining;
        Label lbl;
        Timer timer;

        public CountdownForm(int seconds, Icon icon)
        {
            remaining = seconds;
            Text = "Bel Sekolah - Komputer akan dimatikan";
            Font = new Font("Segoe UI", 9F);
            if (icon != null) Icon = icon;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            ControlBox = false;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 150);

            lbl = UI.Lbl(this, "", 15, 15, 410, 70);
            lbl.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lbl.TextAlign = ContentAlignment.MiddleCenter;
            UI.Btn(this, "Batalkan shutdown hari ini", 110, 98, 220, 36, delegate { CancelShutdown(); });

            timer = new Timer();
            timer.Interval = 1000;
            timer.Tick += OnTick;
            timer.Start();
            UpdateText();
        }

        void UpdateText()
        {
            lbl.Text = "Komputer akan dimatikan dalam " + remaining + " detik";
        }

        void OnTick(object sender, EventArgs e)
        {
            remaining--;
            if (remaining <= 0)
            {
                timer.Stop();
                Log.Write("Auto shutdown: komputer dimatikan");
                Util.ShutdownNow();
                Close();
                return;
            }
            UpdateText();
            if (remaining % 10 == 0) SystemSounds.Beep.Play();
        }

        void CancelShutdown()
        {
            timer.Stop();
            Log.Write("Auto shutdown dibatalkan oleh pengguna");
            Close();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Dispose();
            base.OnFormClosed(e);
        }
    }
}
