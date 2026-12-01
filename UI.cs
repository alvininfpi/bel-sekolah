using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace BelSekolah
{
    public static class UI
    {
        public static Label Lbl(Control parent, string text, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.Text = text;
            l.SetBounds(x, y, w, h);
            parent.Controls.Add(l);
            return l;
        }

        public static Button Btn(Control parent, string text, int x, int y, int w, int h, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.UseVisualStyleBackColor = true;
            if (click != null) b.Click += click;
            parent.Controls.Add(b);
            return b;
        }

        public static TextBox Txt(Control parent, int x, int y, int w)
        {
            TextBox t = new TextBox();
            t.SetBounds(x, y, w, 23);
            parent.Controls.Add(t);
            return t;
        }

        public static NumericUpDown Num(Control parent, int x, int y, int w, int min, int max, int val)
        {
            NumericUpDown n = new NumericUpDown();
            n.SetBounds(x, y, w, 23);
            n.Minimum = min;
            n.Maximum = max;
            n.Value = val;
            parent.Controls.Add(n);
            return n;
        }

        public static DateTimePicker DatePick(Control parent, int x, int y, int w)
        {
            DateTimePicker d = new DateTimePicker();
            d.SetBounds(x, y, w, 23);
            d.Format = DateTimePickerFormat.Custom;
            d.CustomFormat = "dd/MM/yyyy";
            parent.Controls.Add(d);
            return d;
        }

        public static DateTimePicker TimePick(Control parent, int x, int y, int w, string format)
        {
            DateTimePicker d = new DateTimePicker();
            d.SetBounds(x, y, w, 23);
            d.Format = DateTimePickerFormat.Custom;
            d.CustomFormat = format;
            d.ShowUpDown = true;
            parent.Controls.Add(d);
            return d;
        }

        public static CheckBox Chk(Control parent, string text, int x, int y, int w)
        {
            CheckBox c = new CheckBox();
            c.Text = text;
            c.SetBounds(x, y, w, 22);
            parent.Controls.Add(c);
            return c;
        }

        public static ComboBox Combo(Control parent, int x, int y, int w)
        {
            ComboBox c = new ComboBox();
            c.SetBounds(x, y, w, 23);
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            parent.Controls.Add(c);
            return c;
        }

        public static GroupBox Group(Control parent, string text, int x, int y, int w, int h)
        {
            GroupBox g = new GroupBox();
            g.Text = text;
            g.SetBounds(x, y, w, h);
            parent.Controls.Add(g);
            return g;
        }

        public static ListView List(Control parent, int x, int y, int w, int h, string[] names, int[] widths)
        {
            ListView lv = new ListView();
            lv.SetBounds(x, y, w, h);
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.GridLines = true;
            lv.MultiSelect = false;
            lv.HideSelection = false;
            for (int i = 0; i < names.Length; i++) lv.Columns.Add(names[i], widths[i]);
            parent.Controls.Add(lv);
            return lv;
        }

        // Dialog pilih file suara. Bila Windows gagal memberi path yang bisa dibuka
        // (umumnya karena lokasi terlalu dalam/panjang), tampilkan petunjuk yang jelas.
        public static string PickSoundFile(IWin32Window owner)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Pilih file suara bel";
                ofd.Filter = "File suara (*.mp3;*.wav;*.wma;*.m4a)|*.mp3;*.wav;*.wma;*.m4a|Semua file (*.*)|*.*";
                ofd.CheckFileExists = false;
                if (ofd.ShowDialog(owner) != DialogResult.OK) return null;
                string f = ofd.FileName;
                if (!File.Exists(f))
                {
                    Warn(owner, "File tidak bisa dibuka. Biasanya karena lokasi file terlalu dalam (jalur folder lebih dari 260 karakter).\n\n" +
                        "Solusi: salin file suara ke folder yang pendek, misalnya C:\\BelSekolah\\Suara, lalu pilih dari sana.\n\n" + f);
                    return null;
                }
                return f;
            }
        }

        public static string[] PickSoundFiles(IWin32Window owner)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Pilih satu atau beberapa file suara";
                ofd.Filter = "File suara (*.mp3;*.wav;*.wma;*.m4a)|*.mp3;*.wav;*.wma;*.m4a|Semua file (*.*)|*.*";
                ofd.Multiselect = true;
                ofd.CheckFileExists = false;
                if (ofd.ShowDialog(owner) != DialogResult.OK) return null;
                System.Collections.Generic.List<string> ok = new System.Collections.Generic.List<string>();
                int missing = 0;
                foreach (string f in ofd.FileNames)
                {
                    if (File.Exists(f)) ok.Add(f);
                    else missing++;
                }
                if (missing > 0)
                {
                    Warn(owner, missing + " file tidak bisa dibuka (biasanya karena lokasi terlalu dalam, jalur lebih dari 260 karakter).\n\n" +
                        "Salin file ke folder yang pendek, misalnya C:\\BelSekolah\\Suara, lalu pilih dari sana.");
                }
                return ok.ToArray();
            }
        }

        public static Panel DockPanel(Control parent, DockStyle dock, int size)
        {
            Panel pn = new Panel();
            pn.Dock = dock;
            if (dock == DockStyle.Top || dock == DockStyle.Bottom) pn.Height = size;
            else pn.Width = size;
            parent.Controls.Add(pn);
            return pn;
        }

        public static void Info(IWin32Window owner, string text)
        {
            MessageBox.Show(owner, text, "Bel Sekolah", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public static void Warn(IWin32Window owner, string text)
        {
            MessageBox.Show(owner, text, "Bel Sekolah", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static bool Confirm(IWin32Window owner, string text)
        {
            return MessageBox.Show(owner, text, "Bel Sekolah", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }
    }

    // Daftar bel yang bisa ditambah/diubah/dihapus/dites. Dipakai di tab Template dan dialog edit harian.
    public class BellListEditor : UserControl
    {
        ListView lv;
        List<Bell> bells;
        Button bAdd, bEdit, bDel, bTest, bStop;
        public event EventHandler Changed;

        public BellListEditor()
        {
            lv = UI.List(this, 0, 0, 100, 100,
                new string[] { "Jam", "Nama bel", "Suara", "Volume", "Ulang", "Maks (dtk)" },
                new int[] { 80, 190, 170, 60, 50, 70 });
            lv.Dock = DockStyle.Fill;
            lv.DoubleClick += delegate { EditSelected(); };

            Panel bar = UI.DockPanel(this, DockStyle.Bottom, 42);
            bAdd = UI.Btn(bar, "Tambah", 0, 8, 90, 30, delegate { AddBell(); });
            bEdit = UI.Btn(bar, "Ubah", 96, 8, 90, 30, delegate { EditSelected(); });
            bDel = UI.Btn(bar, "Hapus", 192, 8, 90, 30, delegate { DeleteSelected(); });
            bTest = UI.Btn(bar, "Tes bunyi", 300, 8, 100, 30, delegate { TestSelected(); });
            bStop = UI.Btn(bar, "Stop", 406, 8, 80, 30, delegate { Program.Player.StopTest(); });
        }

        public void SetBells(List<Bell> list)
        {
            bells = list;
            Enabled = (list != null);
            Reload();
        }

        void Reload()
        {
            lv.BeginUpdate();
            lv.Items.Clear();
            if (bells != null)
            {
                foreach (Bell b in bells)
                {
                    ListViewItem it = new ListViewItem(b.Time);
                    it.SubItems.Add(b.Name);
                    it.SubItems.Add(string.IsNullOrEmpty(b.Sound) ? "(bel bawaan)" : Path.GetFileName(b.Sound));
                    it.SubItems.Add(b.Volume.ToString());
                    it.SubItems.Add(b.Repeat.ToString());
                    it.SubItems.Add(b.MaxSeconds == 0 ? "penuh" : b.MaxSeconds.ToString());
                    it.Tag = b;
                    lv.Items.Add(it);
                }
            }
            lv.EndUpdate();
        }

        Bell Selected()
        {
            if (lv.SelectedItems.Count == 0) return null;
            return (Bell)lv.SelectedItems[0].Tag;
        }

        void SortAndNotify()
        {
            List<Bell> sorted = bells.OrderBy(x => x.TimeOfDay()).ToList();
            bells.Clear();
            bells.AddRange(sorted);
            Reload();
            if (Changed != null) Changed(this, EventArgs.Empty);
        }

        void AddBell()
        {
            if (bells == null) return;
            using (BellDialog d = new BellDialog(new Bell(), true))
            {
                if (d.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    bells.Add(d.Result);
                    SortAndNotify();
                }
            }
        }

        void EditSelected()
        {
            Bell sel = Selected();
            if (sel == null || bells == null) return;
            using (BellDialog d = new BellDialog(sel, false))
            {
                if (d.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    int idx = bells.IndexOf(sel);
                    if (idx >= 0) bells[idx] = d.Result;
                    SortAndNotify();
                }
            }
        }

        void DeleteSelected()
        {
            Bell sel = Selected();
            if (sel == null || bells == null) return;
            if (!UI.Confirm(FindForm(), "Hapus bel \"" + sel.Name + "\" (" + sel.Time + ")?")) return;
            bells.Remove(sel);
            SortAndNotify();
        }

        void TestSelected()
        {
            Bell sel = Selected();
            if (sel == null) return;
            string err;
            if (!Program.Player.PlayTest(AudioPlayer.ResolveSound(sel.Sound), sel.Volume, sel.Repeat, sel.MaxSeconds, out err))
                UI.Warn(FindForm(), err);
        }
    }
}
