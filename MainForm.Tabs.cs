using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BelSekolah
{
    public partial class MainForm
    {
        TabControl tabs;

        // Beranda
        Label lblClock, lblDate, lblSource, lblNext, lblPause, lblPlaying;
        ListView lvToday;
        Button btnClearToday;
        Button btnDelay;
        TextBox txtManual;
        NumericUpDown numManualVol, numManualRep;
        ComboBox cmbPause;
        ComboBox cmbManualLib;
        bool libFilling;
        ListView lvSounds;
        static readonly int[] PauseMinutes = { 15, 30, 60, 120, 240, 0 };

        // Template
        ListBox lbTemplates;
        BellListEditor tplEditor;

        // Aturan & libur
        ListView lvRules, lvHolidays;

        // Kalender
        MonthCalendar cal;
        Label lblCalSource;
        ListView lvCal;
        Button btnCalClear;

        // Pengaturan
        CheckBox chkAutostart, chkShutdown;
        DateTimePicker dtpShutdown;
        CheckBox[] chkShutDays = new CheckBox[7];
        NumericUpDown numTol, numCountdown;
        Label lblDataDir;

        // Riwayat
        TextBox txtLog;

        static string SoundName(string s)
        {
            return string.IsNullOrEmpty(s) ? "(bel bawaan)" : Path.GetFileName(s);
        }

        TabPage AddTab(string title)
        {
            TabPage p = new TabPage(title);
            p.UseVisualStyleBackColor = true;
            tabs.TabPages.Add(p);
            return p;
        }

        void BuildUi()
        {
            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            Controls.Add(tabs);

            TabPage pHome = AddTab("Beranda");
            TabPage pSnd = AddTab("Daftar Bel");
            TabPage pTpl = AddTab("Template Jadwal");
            TabPage pRules = AddTab("Aturan Jadwal");
            TabPage pHol = AddTab("Hari Libur");
            TabPage pCal = AddTab("Kalender");
            TabPage pSet = AddTab("Pengaturan");
            TabPage pSs = AddTab("Screensaver");
            pageSs = pSs;
            TabPage pLog = AddTab("Riwayat");

            BuildHome(pHome);
            BuildSounds(pSnd);
            BuildTemplates(pTpl);
            BuildRules(pRules);
            BuildHolidays(pHol);
            BuildCalendar(pCal);
            BuildSettings(pSet);
            BuildScreensaver(pSs);
            BuildLog(pLog);

            tabs.SelectedIndexChanged += delegate
            {
                if (tabs.SelectedTab == null) return;
                if (tabs.SelectedTab.Text == "Riwayat") RefreshLog();
                if (tabs.SelectedTab.Text == "Kalender") RefreshCalendarView();
            };
        }

        void RefreshAll()
        {
            RefreshSounds();
            RefreshManualLib();
            RefreshTemplates();
            RefreshRules();
            RefreshHolidays();
            RefreshCalendarView();
            PopulateSettings();
            PopulateScreensaver();
            homeStamp = "";
            UpdatePauseUi();
            DateTime now = DateTime.Now;
            UpdateHome(now, GetPlan(now.Date));
        }

        // ================================================================ BERANDA
        void BuildHome(TabPage p)
        {
            p.Padding = new Padding(10, 0, 10, 10);

            lvToday = UI.List(p, 0, 0, 100, 100,
                new string[] { "Jam", "Nama bel", "Suara", "Status" },
                new int[] { 80, 200, 160, 80 });
            lvToday.Dock = DockStyle.Fill;

            Panel pRight = UI.DockPanel(p, DockStyle.Right, 310);
            Panel pBottom = UI.DockPanel(p, DockStyle.Bottom, 52);
            Panel pTop = UI.DockPanel(p, DockStyle.Top, 172);

            lblClock = UI.Lbl(pTop, "", 0, 8, 400, 60);
            lblClock.Font = new Font("Segoe UI", 34F, FontStyle.Bold);
            lblDate = UI.Lbl(pTop, "", 4, 70, 600, 24);
            lblDate.Font = new Font("Segoe UI", 12F);
            lblSource = UI.Lbl(pTop, "", 4, 98, 850, 22);
            lblSource.Font = boldFont;
            lblNext = UI.Lbl(pTop, "", 4, 122, 850, 22);
            lblPause = UI.Lbl(pTop, "", 4, 146, 850, 22);
            lblPause.Font = boldFont;
            lblPause.ForeColor = Color.Firebrick;

            UI.Btn(pBottom, "Edit jadwal hari ini saja...", 0, 10, 240, 32, delegate { EditOverride(DateTime.Today); });
            btnClearToday = UI.Btn(pBottom, "Kembalikan ke jadwal normal", 250, 10, 230, 32, delegate { ClearOverride(DateTime.Today, "Beranda"); });
            btnDelay = UI.Btn(pBottom, "Tunda jadwal hari ini...", 490, 10, 200, 32, delegate { DelayToday(); });

            GroupBox gm = UI.Group(pRight, "Bunyikan bel sekarang (sekali, tanpa jadwal)", 10, 0, 295, 222);
            UI.Lbl(gm, "Pilih dari Daftar Bel", 10, 22, 270, 18);
            cmbManualLib = UI.Combo(gm, 10, 42, 276);
            UI.Lbl(gm, "atau pilih file manual (kosong = bel bawaan)", 10, 74, 275, 18);
            txtManual = UI.Txt(gm, 10, 94, 190);
            txtManual.Text = Store.Cfg.ManualSound;
            UI.Btn(gm, "Pilih...", 206, 92, 80, 27, delegate { PickManualSound(); });
            UI.Lbl(gm, "Volume", 10, 134, 50, 20);
            numManualVol = UI.Num(gm, 62, 131, 58, 0, 100, Store.Cfg.ManualVolume);
            UI.Lbl(gm, "Diulang", 135, 134, 55, 20);
            numManualRep = UI.Num(gm, 192, 131, 50, 1, 9, Store.Cfg.ManualRepeat);
            UI.Btn(gm, "Bunyikan sekarang", 10, 164, 170, 34, delegate { RingManual(); });
            UI.Btn(gm, "Stop", 188, 164, 98, 34, delegate { Program.Player.Stop(); });
            lblPlaying = UI.Lbl(gm, "", 10, 202, 270, 18);
            lblPlaying.ForeColor = Color.DarkGreen;
            cmbManualLib.SelectedIndexChanged += delegate { ManualLibChanged(); };

            GroupBox gp = UI.Group(pRight, "Jeda bel (misalnya saat ujian/upacara)", 10, 232, 295, 105);
            cmbPause = UI.Combo(gp, 10, 26, 180);
            cmbPause.Items.Add("15 menit");
            cmbPause.Items.Add("30 menit");
            cmbPause.Items.Add("1 jam");
            cmbPause.Items.Add("2 jam");
            cmbPause.Items.Add("4 jam");
            cmbPause.Items.Add("Sampai saya lanjutkan");
            cmbPause.SelectedIndex = 2;
            UI.Btn(gp, "Jeda", 198, 24, 88, 27, delegate { PauseBells(PauseMinutes[cmbPause.SelectedIndex]); });
            UI.Btn(gp, "Lanjutkan bel", 10, 62, 276, 30, delegate { ResumeBells(); });
        }

        void PickManualSound()
        {
            string f = UI.PickSoundFile(this);
            if (f == null) return;
            txtManual.Text = f;
            if (cmbManualLib.Items.Count > 0) cmbManualLib.SelectedIndex = 0;
        }

        void ManualLibChanged()
        {
            if (libFilling || cmbManualLib.SelectedIndex <= 0) return;
            SoundItem si = Store.Cfg.FindSound((string)cmbManualLib.SelectedItem);
            if (si == null) return;
            txtManual.Text = si.FilePath;
            numManualVol.Value = si.Volume;
            numManualRep.Value = si.Repeat;
        }

        void RefreshManualLib()
        {
            libFilling = true;
            string cur = (cmbManualLib.SelectedIndex > 0) ? (string)cmbManualLib.SelectedItem : null;
            cmbManualLib.Items.Clear();
            cmbManualLib.Items.Add("(pilih bel dari daftar...)");
            foreach (SoundItem si in Store.Cfg.Sounds) cmbManualLib.Items.Add(si.Name);
            int idx = (cur == null) ? 0 : cmbManualLib.Items.IndexOf(cur);
            cmbManualLib.SelectedIndex = (idx < 0) ? 0 : idx;
            libFilling = false;
        }

        void RingManual()
        {
            Bell b = new Bell();
            b.Name = "Bel manual";
            b.Time = Util.TimeKey(DateTime.Now);
            b.Sound = txtManual.Text.Trim();
            b.Volume = (int)numManualVol.Value;
            b.Repeat = (int)numManualRep.Value;
            SoundItem libItem = Store.Cfg.FindSoundByFile(b.Sound);
            if (libItem != null)
            {
                b.MaxSeconds = libItem.MaxSeconds;
                b.Name = "Manual: " + libItem.Name;
            }
            Store.Cfg.ManualSound = b.Sound;
            Store.Cfg.ManualVolume = b.Volume;
            Store.Cfg.ManualRepeat = b.Repeat;
            Store.Save();
            string err;
            if (!Ring(b, "manual", out err)) UI.Warn(this, err);
        }

        void UpdateHome(DateTime now, DayPlan plan)
        {
            lblClock.Text = Util.TimeKey(now);
            lblDate.Text = Util.NiceDate(now);
            lblSource.Text = plan.Source;

            int ni = NextIndex(plan, now);
            if (ni >= 0)
            {
                Bell nb = plan.Bells[ni];
                lblNext.Text = "Bel berikutnya: " + nb.Time + "  -  " + nb.Name + "   (dalam " + Util.Hms(now.Date + nb.TimeOfDay() - now) + ")";
            }
            else
            {
                lblNext.Text = (plan.Bells.Count > 0) ? "Semua bel hari ini sudah selesai." : "Tidak ada bel hari ini.";
            }

            lblPlaying.Text = Program.Player.IsPlaying ? "Sedang berbunyi..." : "";
            btnClearToday.Enabled = (plan.Kind == "override");
            btnDelay.Enabled = (plan.Bells.Count > 0 || plan.DelaySteps > 0);
            lblSource.ForeColor = (plan.DelaySteps > 0) ? Color.DarkOrange : SystemColors.ControlText;

            string stamp = cachedKey + "|" + cachedVersion + "|" + ni;
            if (stamp != homeStamp)
            {
                homeStamp = stamp;
                FillToday(now, plan, ni);
            }
        }

        void FillToday(DateTime now, DayPlan plan, int ni)
        {
            lvToday.BeginUpdate();
            lvToday.Items.Clear();
            for (int i = 0; i < plan.Bells.Count; i++)
            {
                Bell b = plan.Bells[i];
                bool passed = (now.Date + b.TimeOfDay() <= now);
                string status = (ni == i) ? "Berikutnya" : (passed ? "Sudah" : "Menunggu");
                ListViewItem it = new ListViewItem(b.Time);
                it.SubItems.Add(b.Name);
                it.SubItems.Add(SoundName(b.Sound));
                it.SubItems.Add(status);
                if (ni == i) it.Font = boldFont;
                if (passed && ni != i) it.ForeColor = Color.Gray;
                lvToday.Items.Add(it);
            }
            lvToday.EndUpdate();
        }

        // ================================================================ DAFTAR BEL
        void BuildSounds(TabPage p)
        {
            p.Padding = new Padding(10);

            lvSounds = UI.List(p, 0, 0, 100, 100,
                new string[] { "Nama bel", "File suara", "Volume", "Ulang", "Maks (dtk)" },
                new int[] { 200, 400, 70, 60, 80 });
            lvSounds.Dock = DockStyle.Fill;
            lvSounds.DoubleClick += delegate { EditSound(); };

            Panel bar = UI.DockPanel(p, DockStyle.Bottom, 46);
            UI.Btn(bar, "Tambah", 0, 8, 90, 32, delegate { AddSound(); });
            UI.Btn(bar, "Tambah banyak file...", 96, 8, 170, 32, delegate { AddManySounds(); });
            UI.Btn(bar, "Ubah", 272, 8, 80, 32, delegate { EditSound(); });
            UI.Btn(bar, "Hapus", 358, 8, 80, 32, delegate { DeleteSound(); });
            UI.Btn(bar, "Tes bunyi", 456, 8, 100, 32, delegate { TestSound(); });
            UI.Btn(bar, "Stop", 562, 8, 70, 32, delegate { Program.Player.Stop(); });

            Label info = UI.Lbl(p, "Daftar Bel berisi nama bel + file suara. Tambahkan sekali di sini, lalu tinggal dipilih saat membuat/mengubah bel di jadwal " +
                "atau saat membunyikan bel manual di Beranda. Saat dipilih, pengaturannya disalin ke bel tersebut (mengubah daftar tidak mengubah jadwal yang sudah ada).", 0, 0, 100, 48);
            info.Dock = DockStyle.Top;
        }

        int SelectedSoundIndex()
        {
            return (lvSounds.SelectedIndices.Count > 0) ? lvSounds.SelectedIndices[0] : -1;
        }

        void RefreshSounds()
        {
            int sel = SelectedSoundIndex();
            lvSounds.BeginUpdate();
            lvSounds.Items.Clear();
            foreach (SoundItem si in Store.Cfg.Sounds)
            {
                bool hasFile = !string.IsNullOrEmpty(si.FilePath);
                bool missing = hasFile && !File.Exists(si.FilePath);
                ListViewItem it = new ListViewItem(si.Name);
                it.SubItems.Add(!hasFile ? "(bel bawaan)" : (missing ? si.FilePath + "  (FILE TIDAK DITEMUKAN)" : si.FilePath));
                it.SubItems.Add(si.Volume.ToString());
                it.SubItems.Add(si.Repeat.ToString());
                it.SubItems.Add(si.MaxSeconds == 0 ? "penuh" : si.MaxSeconds.ToString());
                if (missing) it.ForeColor = Color.Firebrick;
                lvSounds.Items.Add(it);
            }
            lvSounds.EndUpdate();
            if (sel >= 0 && sel < lvSounds.Items.Count) lvSounds.Items[sel].Selected = true;
        }

        void AddSound()
        {
            using (SoundDialog d = new SoundDialog(new SoundItem(), true))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Sounds.Add(d.Result);
                    Store.Cfg.SortSounds();
                    Store.Save();
                    RefreshAll();
                }
            }
        }

        void AddManySounds()
        {
            string[] files = UI.PickSoundFiles(this);
            if (files == null || files.Length == 0) return;
            foreach (string f in files)
            {
                SoundItem si = new SoundItem();
                si.FilePath = f;
                si.Name = Store.Cfg.UniqueSoundName(Path.GetFileNameWithoutExtension(f));
                Store.Cfg.Sounds.Add(si);
            }
            Store.Cfg.SortSounds();
            Store.Save();
            RefreshAll();
            UI.Info(this, files.Length + " bel ditambahkan ke daftar. Gunakan tombol 'Ubah' untuk mengganti nama atau pengaturannya.");
        }

        void EditSound()
        {
            int i = SelectedSoundIndex();
            if (i < 0) return;
            using (SoundDialog d = new SoundDialog(Store.Cfg.Sounds[i].Clone(), false))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Sounds[i] = d.Result;
                    Store.Cfg.SortSounds();
                    Store.Save();
                    RefreshAll();
                }
            }
        }

        void DeleteSound()
        {
            int i = SelectedSoundIndex();
            if (i < 0) return;
            if (!UI.Confirm(this, "Hapus bel \"" + Store.Cfg.Sounds[i].Name + "\" dari daftar?\nBel yang sudah dipakai di jadwal tidak ikut terhapus.")) return;
            Store.Cfg.Sounds.RemoveAt(i);
            Store.Save();
            RefreshAll();
        }

        void TestSound()
        {
            int i = SelectedSoundIndex();
            if (i < 0) return;
            SoundItem si = Store.Cfg.Sounds[i];
            Bell b = new Bell();
            b.Name = "Tes: " + si.Name;
            b.Time = Util.TimeKey(DateTime.Now);
            b.Sound = si.FilePath;
            b.Volume = si.Volume;
            b.Repeat = si.Repeat;
            b.MaxSeconds = si.MaxSeconds;
            string err;
            if (!Program.Player.PlayTest(AudioPlayer.ResolveSound(b.Sound), b.Volume, b.Repeat, b.MaxSeconds, out err)) UI.Warn(this, err);
        }

        // ================================================================ TEMPLATE
        void BuildTemplates(TabPage p)
        {
            p.Padding = new Padding(10);

            tplEditor = new BellListEditor();
            tplEditor.Dock = DockStyle.Fill;
            p.Controls.Add(tplEditor);
            tplEditor.Changed += delegate
            {
                Store.Save();
                RefreshCalendarView();
            };

            Label cap = UI.Lbl(p, "Bel dalam template terpilih (perubahan langsung berlaku)", 0, 0, 100, 26);
            cap.Dock = DockStyle.Top;
            cap.TextAlign = ContentAlignment.MiddleLeft;

            Panel left = UI.DockPanel(p, DockStyle.Left, 255);
            left.Padding = new Padding(0, 0, 10, 0);

            lbTemplates = new ListBox();
            lbTemplates.Dock = DockStyle.Fill;
            left.Controls.Add(lbTemplates);
            lbTemplates.SelectedIndexChanged += delegate { BindTemplate(); };

            Panel btns = UI.DockPanel(left, DockStyle.Bottom, 84);
            UI.Btn(btns, "Baru", 0, 8, 112, 30, delegate { NewTemplate(); });
            UI.Btn(btns, "Salin", 122, 8, 112, 30, delegate { CopyTemplate(); });
            UI.Btn(btns, "Ubah nama", 0, 46, 112, 30, delegate { RenameTemplate(); });
            UI.Btn(btns, "Hapus", 122, 46, 112, 30, delegate { DeleteTemplate(); });

            Label title = UI.Lbl(left, "Template jadwal", 0, 0, 100, 26);
            title.Dock = DockStyle.Top;
            title.TextAlign = ContentAlignment.MiddleLeft;
        }

        Template SelectedTemplate()
        {
            int i = lbTemplates.SelectedIndex;
            if (i < 0 || i >= Store.Cfg.Templates.Count) return null;
            return Store.Cfg.Templates[i];
        }

        void BindTemplate()
        {
            Template t = SelectedTemplate();
            tplEditor.SetBells(t == null ? null : t.Bells);
        }

        void RefreshTemplates()
        {
            Template current = SelectedTemplate();
            string currentName = (current == null) ? null : current.Name;
            lbTemplates.Items.Clear();
            foreach (Template t in Store.Cfg.Templates) lbTemplates.Items.Add(t.Name);
            int idx = (currentName == null) ? -1 : lbTemplates.Items.IndexOf(currentName);
            if (idx < 0 && lbTemplates.Items.Count > 0) idx = 0;
            lbTemplates.SelectedIndex = idx;
            BindTemplate();
        }

        void NewTemplate()
        {
            string name = PromptDialog.Ask(this, "Template baru", "Nama template (mis. Senin, Jumat, Ujian):", "");
            if (name == null) return;
            if (Store.Cfg.FindTemplate(name) != null)
            {
                UI.Warn(this, "Nama template itu sudah dipakai.");
                return;
            }
            Template t = new Template();
            t.Name = name;
            Store.Cfg.Templates.Add(t);
            Store.Save();
            RefreshAll();
            lbTemplates.SelectedIndex = Store.Cfg.Templates.Count - 1;
        }

        void CopyTemplate()
        {
            Template sel = SelectedTemplate();
            if (sel == null) return;
            string name = PromptDialog.Ask(this, "Salin template", "Nama template baru:", "Salinan " + sel.Name);
            if (name == null) return;
            if (Store.Cfg.FindTemplate(name) != null)
            {
                UI.Warn(this, "Nama template itu sudah dipakai.");
                return;
            }
            Template t = sel.Clone();
            t.Name = name;
            Store.Cfg.Templates.Add(t);
            Store.Save();
            RefreshAll();
            lbTemplates.SelectedIndex = Store.Cfg.Templates.Count - 1;
        }

        void RenameTemplate()
        {
            Template sel = SelectedTemplate();
            if (sel == null) return;
            string oldName = sel.Name;
            string name = PromptDialog.Ask(this, "Ubah nama template", "Nama baru:", oldName);
            if (name == null || name == oldName) return;
            Template other = Store.Cfg.FindTemplate(name);
            if (other != null && other != sel)
            {
                UI.Warn(this, "Nama template itu sudah dipakai.");
                return;
            }
            foreach (Rule r in Store.Cfg.Rules)
            {
                if (string.Equals(r.Template, oldName, StringComparison.OrdinalIgnoreCase)) r.Template = name;
            }
            sel.Name = name;
            Store.Save();
            RefreshAll();
        }

        void DeleteTemplate()
        {
            Template sel = SelectedTemplate();
            if (sel == null) return;
            List<string> used = new List<string>();
            foreach (Rule r in Store.Cfg.Rules)
            {
                if (string.Equals(r.Template, sel.Name, StringComparison.OrdinalIgnoreCase)) used.Add(r.Name);
            }
            if (used.Count > 0)
            {
                UI.Warn(this, "Template ini masih dipakai oleh aturan: " + string.Join(", ", used.ToArray()) + ".\nUbah atau hapus aturan tersebut terlebih dahulu.");
                return;
            }
            if (!UI.Confirm(this, "Hapus template \"" + sel.Name + "\" beserta semua belnya?")) return;
            Store.Cfg.Templates.Remove(sel);
            Store.Save();
            RefreshAll();
        }

        // ================================================================ ATURAN
        void BuildRules(TabPage p)
        {
            p.Padding = new Padding(10);

            lvRules = UI.List(p, 0, 0, 100, 100,
                new string[] { "Nama aturan", "Jenis", "Template", "Hari", "Periode", "Tanggal tertentu" },
                new int[] { 170, 70, 150, 120, 150, 190 });
            lvRules.Dock = DockStyle.Fill;
            lvRules.DoubleClick += delegate { EditRule(); };

            Panel bar = UI.DockPanel(p, DockStyle.Bottom, 46);
            UI.Btn(bar, "Tambah", 0, 8, 100, 32, delegate { AddRule(); });
            UI.Btn(bar, "Ubah", 106, 8, 100, 32, delegate { EditRule(); });
            UI.Btn(bar, "Hapus", 212, 8, 100, 32, delegate { DeleteRule(); });
            UI.Btn(bar, "Naik", 330, 8, 80, 32, delegate { MoveRule(-1); });
            UI.Btn(bar, "Turun", 416, 8, 80, 32, delegate { MoveRule(1); });

            Label info = UI.Lbl(p, "Aturan menentukan template mana yang dipakai pada hari/tanggal tertentu. Aturan paling atas yang cocok dipakai lebih dulu. " +
                "Jenis 'Khusus' diutamakan dan menimpa hari libur; jenis 'Reguler' tidak berlaku pada hari libur.", 0, 0, 100, 48);
            info.Dock = DockStyle.Top;
        }

        int SelectedRuleIndex()
        {
            return (lvRules.SelectedIndices.Count > 0) ? lvRules.SelectedIndices[0] : -1;
        }

        void RefreshRules()
        {
            int sel = SelectedRuleIndex();
            lvRules.BeginUpdate();
            lvRules.Items.Clear();
            foreach (Rule r in Store.Cfg.Rules)
            {
                bool ok = (Store.Cfg.FindTemplate(r.Template) != null);
                ListViewItem it = new ListViewItem(r.Name);
                it.SubItems.Add(r.Kind == 1 ? "Khusus" : "Reguler");
                it.SubItems.Add(ok ? r.Template : r.Template + " (HILANG)");
                it.SubItems.Add(Util.DaysText(r.DaysMask));
                it.SubItems.Add(r.PeriodText());
                it.SubItems.Add(r.DatesText());
                if (!ok) it.ForeColor = Color.Firebrick;
                lvRules.Items.Add(it);
            }
            lvRules.EndUpdate();
            SelectRule(sel);
        }

        void SelectRule(int i)
        {
            if (i >= 0 && i < lvRules.Items.Count)
            {
                lvRules.Items[i].Selected = true;
                lvRules.Items[i].EnsureVisible();
            }
        }

        void AddRule()
        {
            if (Store.Cfg.Templates.Count == 0)
            {
                UI.Warn(this, "Buat template jadwal dulu di tab 'Template Jadwal'.");
                return;
            }
            Rule r = new Rule();
            Template cur = SelectedTemplate();
            r.Template = (cur != null) ? cur.Name : Store.Cfg.Templates[0].Name;
            using (RuleDialog d = new RuleDialog(r, true))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Rules.Add(d.Result);
                    Store.Save();
                    RefreshAll();
                    SelectRule(Store.Cfg.Rules.Count - 1);
                }
            }
        }

        void EditRule()
        {
            int i = SelectedRuleIndex();
            if (i < 0) return;
            using (RuleDialog d = new RuleDialog(Store.Cfg.Rules[i].Clone(), false))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Rules[i] = d.Result;
                    Store.Save();
                    RefreshAll();
                    SelectRule(i);
                }
            }
        }

        void DeleteRule()
        {
            int i = SelectedRuleIndex();
            if (i < 0) return;
            if (!UI.Confirm(this, "Hapus aturan \"" + Store.Cfg.Rules[i].Name + "\"?")) return;
            Store.Cfg.Rules.RemoveAt(i);
            Store.Save();
            RefreshAll();
        }

        void MoveRule(int delta)
        {
            int i = SelectedRuleIndex();
            int j = i + delta;
            if (i < 0 || j < 0 || j >= Store.Cfg.Rules.Count) return;
            Rule tmp = Store.Cfg.Rules[i];
            Store.Cfg.Rules[i] = Store.Cfg.Rules[j];
            Store.Cfg.Rules[j] = tmp;
            Store.Save();
            RefreshAll();
            SelectRule(j);
        }

        // ================================================================ LIBUR
        void BuildHolidays(TabPage p)
        {
            p.Padding = new Padding(10);

            lvHolidays = UI.List(p, 0, 0, 100, 100,
                new string[] { "Nama libur", "Mulai", "Sampai", "Hari" },
                new int[] { 300, 220, 220, 80 });
            lvHolidays.Dock = DockStyle.Fill;
            lvHolidays.DoubleClick += delegate { EditHoliday(); };

            Panel bar = UI.DockPanel(p, DockStyle.Bottom, 46);
            UI.Btn(bar, "Tambah", 0, 8, 100, 32, delegate { AddHoliday(); });
            UI.Btn(bar, "Ubah", 106, 8, 100, 32, delegate { EditHoliday(); });
            UI.Btn(bar, "Hapus", 212, 8, 100, 32, delegate { DeleteHoliday(); });

            Label info = UI.Lbl(p, "Pada tanggal libur bel tidak berbunyi otomatis (kecuali ada aturan 'Khusus' pada tanggal itu, atau Anda membunyikan bel manual). " +
                "Hari tanpa aturan (misalnya Minggu) juga otomatis tanpa bel.", 0, 0, 100, 48);
            info.Dock = DockStyle.Top;
        }

        int SelectedHolidayIndex()
        {
            return (lvHolidays.SelectedIndices.Count > 0) ? lvHolidays.SelectedIndices[0] : -1;
        }

        void RefreshHolidays()
        {
            int sel = SelectedHolidayIndex();
            lvHolidays.BeginUpdate();
            lvHolidays.Items.Clear();
            foreach (Holiday h in Store.Cfg.Holidays)
            {
                DateTime s, e;
                bool okS = Util.TryParseDate(h.Start, out s);
                bool okE = Util.TryParseDate(h.End, out e);
                ListViewItem it = new ListViewItem(h.Name);
                it.SubItems.Add(okS ? Util.NiceDate(s) : "?");
                it.SubItems.Add(okE ? Util.NiceDate(e) : "?");
                it.SubItems.Add((okS && okE) ? ((int)(e.Date - s.Date).TotalDays + 1).ToString() : "?");
                lvHolidays.Items.Add(it);
            }
            lvHolidays.EndUpdate();
            if (sel >= 0 && sel < lvHolidays.Items.Count) lvHolidays.Items[sel].Selected = true;
        }

        void SortHolidays()
        {
            List<Holiday> sorted = Store.Cfg.Holidays.OrderBy(x => x.Start, StringComparer.Ordinal).ToList();
            Store.Cfg.Holidays.Clear();
            Store.Cfg.Holidays.AddRange(sorted);
        }

        void AddHoliday()
        {
            using (HolidayDialog d = new HolidayDialog(new Holiday(), true))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Holidays.Add(d.Result);
                    SortHolidays();
                    Store.Save();
                    RefreshAll();
                }
            }
        }

        void EditHoliday()
        {
            int i = SelectedHolidayIndex();
            if (i < 0) return;
            using (HolidayDialog d = new HolidayDialog(Store.Cfg.Holidays[i], false))
            {
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    Store.Cfg.Holidays[i] = d.Result;
                    SortHolidays();
                    Store.Save();
                    RefreshAll();
                }
            }
        }

        void DeleteHoliday()
        {
            int i = SelectedHolidayIndex();
            if (i < 0) return;
            if (!UI.Confirm(this, "Hapus hari libur \"" + Store.Cfg.Holidays[i].Name + "\"?")) return;
            Store.Cfg.Holidays.RemoveAt(i);
            Store.Save();
            RefreshAll();
        }

        // ================================================================ KALENDER
        void BuildCalendar(TabPage p)
        {
            p.Padding = new Padding(10);

            lvCal = UI.List(p, 0, 0, 100, 100,
                new string[] { "Jam", "Nama bel", "Suara" },
                new int[] { 90, 270, 210 });
            lvCal.Dock = DockStyle.Fill;

            Panel bar = UI.DockPanel(p, DockStyle.Bottom, 48);
            UI.Btn(bar, "Edit hanya tanggal ini...", 0, 8, 220, 34, delegate { EditOverride(cal.SelectionStart.Date); });
            btnCalClear = UI.Btn(bar, "Kembalikan ke jadwal normal", 230, 8, 220, 34, delegate { ClearOverride(cal.SelectionStart.Date, "Kalender"); });

            lblCalSource = UI.Lbl(p, "", 0, 0, 100, 48);
            lblCalSource.Dock = DockStyle.Top;
            lblCalSource.Font = boldFont;

            Panel left = UI.DockPanel(p, DockStyle.Left, 260);
            left.Padding = new Padding(0, 0, 10, 0);
            UI.Lbl(left, "Pilih tanggal untuk melihat jadwal yang berlaku:", 0, 5, 245, 20);
            cal = new MonthCalendar();
            cal.Location = new Point(0, 30);
            cal.MaxSelectionCount = 1;
            left.Controls.Add(cal);
            cal.DateChanged += delegate { RefreshCalendarView(); };
        }

        void RefreshCalendarView()
        {
            if (cal == null || lvCal == null) return;
            DateTime d = cal.SelectionStart.Date;
            DayPlan plan = Store.Cfg.Resolve(d);
            lblCalSource.Text = Util.NiceDate(d) + "\r\n" + plan.Source;
            lvCal.BeginUpdate();
            lvCal.Items.Clear();
            foreach (Bell b in plan.Bells)
            {
                ListViewItem it = new ListViewItem(b.Time);
                it.SubItems.Add(b.Name);
                it.SubItems.Add(SoundName(b.Sound));
                lvCal.Items.Add(it);
            }
            lvCal.EndUpdate();
            btnCalClear.Enabled = (plan.Kind == "override");
        }

        // ================================================================ PENGATURAN
        void BuildSettings(TabPage p)
        {
            p.AutoScroll = true;
            GroupBox g1 = UI.Group(p, "Umum", 15, 15, 860, 100);
            chkAutostart = UI.Chk(g1, "Jalankan otomatis saat Windows start (langsung membuka tab Beranda)", 15, 25, 600);
            UI.Lbl(g1, "Toleransi bel terlewat (detik)", 15, 62, 190, 20);
            numTol = UI.Num(g1, 210, 59, 65, 0, 600, 30);
            UI.Lbl(g1, "Jika komputer baru menyala atau lemot sehingga telat dari jam bel, bel tetap berbunyi selama keterlambatannya tidak melebihi angka ini.", 290, 52, 560, 40);

            GroupBox g2 = UI.Group(p, "Auto shutdown komputer", 15, 125, 860, 150);
            chkShutdown = UI.Chk(g2, "Matikan komputer otomatis", 15, 25, 240);
            UI.Lbl(g2, "Jam", 270, 28, 30, 20);
            dtpShutdown = UI.TimePick(g2, 303, 25, 70, "HH:mm");
            UI.Lbl(g2, "Hitung mundur (detik)", 400, 28, 130, 20);
            numCountdown = UI.Num(g2, 535, 25, 65, 10, 600, 60);
            UI.Lbl(g2, "Hari aktif:", 15, 65, 70, 20);
            for (int i = 0; i < 7; i++)
            {
                chkShutDays[i] = UI.Chk(g2, Util.DayShort[Util.DayOrder[i]], 90 + i * 70, 62, 66);
            }
            UI.Lbl(g2, "Sebelum komputer mati muncul jendela hitung mundur. Klik 'Batalkan' bila hari itu komputer masih dipakai. " +
                "Shutdown tidak dijalankan jika aplikasi baru menyala kurang dari 3 menit.", 15, 95, 830, 45);

            GroupBox g3 = UI.Group(p, "Data jadwal", 15, 285, 860, 130);
            lblDataDir = UI.Lbl(g3, "", 15, 25, 830, 20);
            UI.Btn(g3, "Ekspor jadwal...", 15, 55, 150, 32, delegate { ExportClick(); });
            UI.Btn(g3, "Impor jadwal...", 175, 55, 150, 32, delegate { ImportClick(); });
            UI.Btn(g3, "Buka folder data", 335, 55, 150, 32, delegate { OpenDataFolder(); });
            UI.Btn(g3, "Buka folder backup", 495, 55, 160, 32, delegate { OpenBackupFolder(); });
            UI.Lbl(g3, "Ekspor untuk cadangan atau memindahkan jadwal ke komputer lain. Program juga menyimpan cadangan otomatis (config.json.bak).", 15, 95, 830, 30);

            UI.Btn(p, "Keluar dari program", 15, 430, 180, 34, delegate { ExitApp(); });
            UI.Lbl(p, "Menutup jendela dengan tombol X hanya menyembunyikannya ke system tray; bel tetap berjalan.", 205, 438, 650, 20);

            chkAutostart.CheckedChanged += delegate
            {
                if (updating) return;
                Store.Cfg.Autostart = chkAutostart.Checked;
                StartupRegistry.Set(chkAutostart.Checked);
                Store.Save();
            };
            numTol.ValueChanged += delegate
            {
                if (updating) return;
                Store.Cfg.ToleranceSeconds = (int)numTol.Value;
                Store.Save();
            };
            chkShutdown.CheckedChanged += ShutdownSettingsChanged;
            dtpShutdown.ValueChanged += ShutdownSettingsChanged;
            numCountdown.ValueChanged += ShutdownSettingsChanged;
            for (int i = 0; i < 7; i++) chkShutDays[i].CheckedChanged += ShutdownSettingsChanged;
        }

        void ShutdownSettingsChanged(object sender, EventArgs e)
        {
            if (updating) return;
            Config c = Store.Cfg;
            c.ShutdownEnabled = chkShutdown.Checked;
            c.ShutdownTime = dtpShutdown.Value.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            c.ShutdownCountdown = (int)numCountdown.Value;
            int mask = 0;
            for (int i = 0; i < 7; i++)
            {
                if (chkShutDays[i].Checked) mask |= (1 << Util.DayOrder[i]);
            }
            c.ShutdownDays = mask;
            Store.Save();
        }

        void PopulateSettings()
        {
            updating = true;
            Config c = Store.Cfg;
            chkAutostart.Checked = c.Autostart;
            numTol.Value = c.ToleranceSeconds;
            chkShutdown.Checked = c.ShutdownEnabled;
            dtpShutdown.Value = DateTime.Today.Add(Util.ParseHM(c.ShutdownTime));
            numCountdown.Value = c.ShutdownCountdown;
            for (int i = 0; i < 7; i++)
            {
                chkShutDays[i].Checked = (c.ShutdownDays & (1 << Util.DayOrder[i])) != 0;
            }
            lblDataDir.Text = "Lokasi data: " + Store.Dir;
            updating = false;
        }

        void ExportClick()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Ekspor jadwal";
                sfd.Filter = "Jadwal bel (*.json)|*.json";
                sfd.FileName = "jadwal-bel-" + DateTime.Today.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".json";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                if (Store.ExportTo(sfd.FileName)) UI.Info(this, "Jadwal berhasil diekspor.");
                else UI.Warn(this, "Gagal mengekspor jadwal. Lihat tab Riwayat untuk detailnya.");
            }
        }

        void ImportClick()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Impor jadwal";
                ofd.Filter = "Jadwal bel (*.json)|*.json|Semua file (*.*)|*.*";
                if (ofd.ShowDialog(this) != DialogResult.OK) return;
                if (!UI.Confirm(this, "Semua template, aturan, dan hari libur saat ini akan DIGANTI dengan isi file ini. Lanjutkan?")) return;
                if (Store.ImportFrom(ofd.FileName))
                {
                    StartupRegistry.Set(Store.Cfg.Autostart);
                    RefreshAll();
                    UI.Info(this, "Jadwal berhasil diimpor.");
                }
                else
                {
                    UI.Warn(this, "File tidak bisa dibaca sebagai jadwal bel. Jadwal lama tidak diubah.");
                }
            }
        }

        void OpenBackupFolder()
        {
            try
            {
                Directory.CreateDirectory(Store.BackupDir);
                Process.Start("explorer.exe", "\"" + Store.BackupDir + "\"");
            }
            catch (Exception ex)
            {
                UI.Warn(this, "Tidak bisa membuka folder: " + ex.Message);
            }
        }

        void OpenDataFolder()
        {
            try
            {
                Process.Start("explorer.exe", "\"" + Store.Dir + "\"");
            }
            catch (Exception ex)
            {
                UI.Warn(this, "Tidak bisa membuka folder: " + ex.Message);
            }
        }

        // ================================================================ SCREENSAVER
        TabPage pageSs;
        CheckBox chkSs, chkSsAll;
        NumericUpDown numSsIdle, numSsOff;
        ComboBox cmbSsStyle, cmbSsFont;
        TextBox txtSsSchool;
        Panel pnlSsBack, pnlSsText, pnlSsAccent;
        SsPreviewPanel ssPreviewPanel;

        Panel Swatch(Control parent, int x, int y)
        {
            Panel pn = new Panel();
            pn.SetBounds(x, y, 40, 24);
            pn.BorderStyle = BorderStyle.FixedSingle;
            parent.Controls.Add(pn);
            return pn;
        }

        void BuildScreensaver(TabPage p)
        {
            p.AutoScroll = true;

            chkSs = UI.Chk(p, "Aktifkan screensaver", 15, 15, 300);

            UI.Lbl(p, "Muncul setelah tidak disentuh (menit)", 15, 53, 290, 20);
            numSsIdle = UI.Num(p, 310, 50, 70, 1, 120, 5);

            UI.Lbl(p, "Gaya tampilan", 15, 88, 290, 20);
            cmbSsStyle = UI.Combo(p, 310, 85, 230);
            cmbSsStyle.Items.Add("A. Jam besar");
            cmbSsStyle.Items.Add("B. Papan jadwal");
            cmbSsStyle.Items.Add("C. Hitam polos");

            UI.Lbl(p, "Nama sekolah (dipakai gaya B)", 15, 123, 290, 20);
            txtSsSchool = UI.Txt(p, 310, 120, 230);

            UI.Lbl(p, "Font", 15, 158, 290, 20);
            cmbSsFont = UI.Combo(p, 310, 155, 230);
            foreach (FontFamily ff in FontFamily.Families) cmbSsFont.Items.Add(ff.Name);

            UI.Lbl(p, "Warna latar", 15, 193, 290, 20);
            pnlSsBack = Swatch(p, 310, 190);
            UI.Btn(p, "Pilih...", 358, 188, 80, 28, delegate { PickSsColor(0); });

            UI.Lbl(p, "Warna teks", 15, 228, 290, 20);
            pnlSsText = Swatch(p, 310, 225);
            UI.Btn(p, "Pilih...", 358, 223, 80, 28, delegate { PickSsColor(1); });

            UI.Lbl(p, "Warna sorotan (bel berikutnya, status)", 15, 263, 290, 20);
            pnlSsAccent = Swatch(p, 310, 260);
            UI.Btn(p, "Pilih...", 358, 258, 80, 28, delegate { PickSsColor(2); });

            chkSsAll = UI.Chk(p, "Tampilkan di semua monitor", 15, 298, 350);

            UI.Lbl(p, "Matikan layar monitor setelah (menit, 0 = tidak)", 15, 333, 330, 20);
            numSsOff = UI.Num(p, 350, 330, 70, 0, 240, 0);

            UI.Btn(p, "Lihat contoh (20 detik)", 15, 372, 200, 32, delegate { ShowSsPreview(); });
            UI.Btn(p, "Kembalikan warna dan font awal", 225, 372, 250, 32, delegate { ResetSsLook(); });

            UI.Lbl(p, "Layar tertutup bila mouse digeser agak jauh, diklik, atau tombol ditekan. Senggolan kecil pada mouse diabaikan. " +
                "Bel tetap berbunyi saat screensaver tampil. Fitur ini mati secara bawaan sampai Anda mengaktifkannya.", 15, 415, 540, 48);

            UI.Lbl(p, "Pratinjau", 580, 15, 200, 20);
            ssPreviewPanel = new SsPreviewPanel();
            ssPreviewPanel.SetBounds(580, 40, 270, 152);
            ssPreviewPanel.BorderStyle = BorderStyle.FixedSingle;
            p.Controls.Add(ssPreviewPanel);

            chkSs.CheckedChanged += SsChanged;
            numSsIdle.ValueChanged += SsChanged;
            cmbSsStyle.SelectedIndexChanged += SsChanged;
            txtSsSchool.TextChanged += SsChanged;
            cmbSsFont.SelectedIndexChanged += SsChanged;
            chkSsAll.CheckedChanged += SsChanged;
            numSsOff.ValueChanged += SsChanged;
        }

        void SsChanged(object sender, EventArgs e)
        {
            if (updating) return;
            Config c = Store.Cfg;
            c.SsEnabled = chkSs.Checked;
            c.SsIdleMinutes = (int)numSsIdle.Value;
            c.SsStyle = Math.Max(0, cmbSsStyle.SelectedIndex);
            c.SsSchoolName = txtSsSchool.Text.Trim();
            if (cmbSsFont.SelectedItem != null) c.SsFontName = (string)cmbSsFont.SelectedItem;
            c.SsAllMonitors = chkSsAll.Checked;
            c.SsMonitorOffMinutes = (int)numSsOff.Value;
            Store.Save();
            ssPreviewPanel.Invalidate();
        }

        void PickSsColor(int which)
        {
            Config c = Store.Cfg;
            string cur = (which == 0) ? c.SsBackColor : ((which == 1) ? c.SsTextColor : c.SsAccentColor);
            using (ColorDialog cd = new ColorDialog())
            {
                cd.Color = SsRenderer.ParseColor(cur, Color.Black);
                cd.FullOpen = true;
                if (cd.ShowDialog(this) != DialogResult.OK) return;
                string hex = SsRenderer.ColorText(cd.Color);
                if (which == 0) c.SsBackColor = hex;
                else if (which == 1) c.SsTextColor = hex;
                else c.SsAccentColor = hex;
            }
            Store.Save();
            UpdateSsSwatches();
            ssPreviewPanel.Invalidate();
        }

        void ResetSsLook()
        {
            Config c = Store.Cfg;
            c.SsBackColor = "#000000";
            c.SsTextColor = "#E8E6E0";
            c.SsAccentColor = "#EF9F27";
            c.SsFontName = "Segoe UI";
            Store.Save();
            PopulateScreensaver();
        }

        void UpdateSsSwatches()
        {
            Config c = Store.Cfg;
            pnlSsBack.BackColor = SsRenderer.ParseColor(c.SsBackColor, Color.Black);
            pnlSsText.BackColor = SsRenderer.ParseColor(c.SsTextColor, Color.White);
            pnlSsAccent.BackColor = SsRenderer.ParseColor(c.SsAccentColor, Color.Orange);
        }

        void PopulateScreensaver()
        {
            updating = true;
            Config c = Store.Cfg;
            chkSs.Checked = c.SsEnabled;
            numSsIdle.Value = c.SsIdleMinutes;
            cmbSsStyle.SelectedIndex = (c.SsStyle >= 0 && c.SsStyle < cmbSsStyle.Items.Count) ? c.SsStyle : 0;
            txtSsSchool.Text = c.SsSchoolName;
            int fi = cmbSsFont.Items.IndexOf(c.SsFontName);
            if (fi < 0) fi = cmbSsFont.Items.IndexOf("Segoe UI");
            if (fi < 0 && cmbSsFont.Items.Count > 0) fi = 0;
            cmbSsFont.SelectedIndex = fi;
            chkSsAll.Checked = c.SsAllMonitors;
            numSsOff.Value = c.SsMonitorOffMinutes;
            UpdateSsSwatches();
            updating = false;
            if (ssPreviewPanel != null) ssPreviewPanel.Invalidate();
        }

        void UpdateSsPreview(DateTime now, DayPlan plan)
        {
            if (ssPreviewPanel == null || !Visible || tabs.SelectedTab != pageSs) return;
            ssPreviewPanel.Info = BuildSsInfo(now, plan);
            ssPreviewPanel.Invalidate();
        }

        // ================================================================ RIWAYAT
        void BuildLog(TabPage p)
        {
            p.Padding = new Padding(10);

            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Both;
            txtLog.WordWrap = false;
            txtLog.Font = new Font("Consolas", 9F);
            txtLog.Dock = DockStyle.Fill;
            p.Controls.Add(txtLog);

            Panel bar = UI.DockPanel(p, DockStyle.Bottom, 46);
            UI.Btn(bar, "Segarkan", 0, 8, 110, 30, delegate { RefreshLog(); });
            UI.Btn(bar, "Buka file log", 120, 8, 120, 30, delegate { OpenLogFile(); });
        }

        void OpenLogFile()
        {
            try
            {
                Process.Start("notepad.exe", "\"" + Log.FilePath + "\"");
            }
            catch (Exception ex)
            {
                UI.Warn(this, "Tidak bisa membuka file log: " + ex.Message);
            }
        }

        void RefreshLog()
        {
            string[] lines = Log.Recent.ToArray();
            txtLog.Text = string.Join("\r\n", lines);
            txtLog.SelectionStart = txtLog.Text.Length;
            txtLog.ScrollToCaret();
        }
    }
}
