using System;
using System.Collections.Generic;
using System.Linq;

namespace BelSekolah
{
    public class Bell
    {
        public string Time { get; set; }       // "HH:mm:ss"
        public string Name { get; set; }
        public string Sound { get; set; }      // kosong = bel bawaan
        public int Volume { get; set; }        // 0..100
        public int Repeat { get; set; }        // 1..9
        public int MaxSeconds { get; set; }    // 0 = sampai selesai

        public Bell()
        {
            Time = "07:00:00";
            Name = "Bel";
            Sound = "";
            Volume = 100;
            Repeat = 1;
            MaxSeconds = 0;
        }

        public static Bell Make(string time, string name)
        {
            Bell b = new Bell();
            b.Time = time;
            b.Name = name;
            return b;
        }

        public Bell Clone()
        {
            return (Bell)MemberwiseClone();
        }

        public TimeSpan TimeOfDay()
        {
            return Util.ParseHM(Time);
        }

        public void Fix()
        {
            TimeSpan t = Util.ParseHM(Time);
            Time = string.Format("{0:00}:{1:00}:{2:00}", t.Hours, t.Minutes, t.Seconds);
            if (Name == null) Name = "";
            if (Sound == null) Sound = "";
            if (Volume < 0) Volume = 0;
            if (Volume > 100) Volume = 100;
            if (Repeat < 1) Repeat = 1;
            if (Repeat > 9) Repeat = 9;
            if (MaxSeconds < 0) MaxSeconds = 0;
            if (MaxSeconds > 3600) MaxSeconds = 3600;
        }
    }

    // Bel yang disimpan di Daftar Bel: nama + file suara + pengaturan bawaan.
    public class SoundItem
    {
        public string Name { get; set; }
        public string FilePath { get; set; }
        public int Volume { get; set; }
        public int Repeat { get; set; }
        public int MaxSeconds { get; set; }

        public SoundItem()
        {
            Name = "";
            FilePath = "";
            Volume = 100;
            Repeat = 1;
            MaxSeconds = 0;
        }

        public SoundItem Clone()
        {
            return (SoundItem)MemberwiseClone();
        }

        public void Fix()
        {
            if (Name == null) Name = "";
            if (FilePath == null) FilePath = "";
            if (Volume < 0) Volume = 0;
            if (Volume > 100) Volume = 100;
            if (Repeat < 1) Repeat = 1;
            if (Repeat > 9) Repeat = 9;
            if (MaxSeconds < 0) MaxSeconds = 0;
            if (MaxSeconds > 3600) MaxSeconds = 3600;
        }
    }

    public class Template
    {
        public string Name { get; set; }
        public List<Bell> Bells { get; set; }

        public Template()
        {
            Name = "";
            Bells = new List<Bell>();
        }

        public Template Clone()
        {
            Template t = new Template();
            t.Name = Name;
            foreach (Bell b in Bells) t.Bells.Add(b.Clone());
            return t;
        }
    }

    public class Holiday
    {
        public string Name { get; set; }
        public string Start { get; set; }
        public string End { get; set; }

        public Holiday()
        {
            Name = "";
            Start = Util.DateKey(DateTime.Today);
            End = Start;
        }

        public bool Contains(DateTime d)
        {
            DateTime s, e;
            if (!Util.TryParseDate(Start, out s)) return false;
            if (!Util.TryParseDate(End, out e)) e = s;
            return d.Date >= s.Date && d.Date <= e.Date;
        }
    }

    // Aturan: template mana dipakai pada hari/tanggal mana.
    // Kind 0 = Reguler (jadwal harian/mingguan), Kind 1 = Khusus (menimpa hari libur).
    public class Rule
    {
        public string Name { get; set; }
        public int Kind { get; set; }
        public string Template { get; set; }
        public int DaysMask { get; set; }        // bit i = DayOfWeek i (Minggu = 0)
        public bool HasRange { get; set; }
        public string Start { get; set; }
        public string End { get; set; }
        public List<string> Dates { get; set; }  // tanggal tertentu "yyyy-MM-dd"

        public Rule()
        {
            Name = "";
            Kind = 0;
            Template = "";
            DaysMask = 0x7E;
            HasRange = false;
            Start = Util.DateKey(DateTime.Today);
            End = Util.DateKey(DateTime.Today.AddMonths(6));
            Dates = new List<string>();
        }

        public Rule Clone()
        {
            Rule r = (Rule)MemberwiseClone();
            r.Dates = new List<string>(Dates ?? new List<string>());
            return r;
        }

        public bool Matches(DateTime date)
        {
            if (Dates != null && Dates.Contains(Util.DateKey(date))) return true;
            if ((DaysMask & (1 << (int)date.DayOfWeek)) == 0) return false;
            if (HasRange)
            {
                DateTime s, e;
                if (Util.TryParseDate(Start, out s) && date.Date < s.Date) return false;
                if (Util.TryParseDate(End, out e) && date.Date > e.Date) return false;
            }
            return true;
        }

        public string PeriodText()
        {
            if (!HasRange) return "Tanpa batas";
            DateTime s, e;
            string a = Util.TryParseDate(Start, out s) ? Util.ShortDate(s) : "?";
            string b = Util.TryParseDate(End, out e) ? Util.ShortDate(e) : "?";
            return a + " s/d " + b;
        }

        public string DatesText()
        {
            if (Dates == null || Dates.Count == 0) return "-";
            List<string> sorted = new List<string>(Dates);
            sorted.Sort(StringComparer.Ordinal);
            List<string> shown = new List<string>();
            for (int i = 0; i < sorted.Count && i < 3; i++)
            {
                DateTime d;
                if (Util.TryParseDate(sorted[i], out d)) shown.Add(Util.ShortDate(d));
            }
            string text = string.Join(", ", shown.ToArray());
            if (sorted.Count > 3) text += " (+" + (sorted.Count - 3) + " lagi)";
            return text;
        }
    }

    // Satu langkah penundaan jadwal pada suatu tanggal.
    // OnlyUnrung = true: hanya bel yang jamnya (saat itu) lebih dari Cutoff; false: semua bel.
    public class DelayStep
    {
        public int Minutes { get; set; }
        public bool OnlyUnrung { get; set; }
        public string Cutoff { get; set; }   // "HH:mm:ss" saat penundaan diterapkan

        public DelayStep()
        {
            Minutes = 0;
            OnlyUnrung = true;
            Cutoff = "00:00:00";
        }
    }

    public class DayPlan
    {
        public string Kind = "none";   // override, special, holiday, regular, none
        public string Source = "";
        public List<Bell> Bells = new List<Bell>();
        public int DelayMinutes = 0;   // total menit penundaan yang aktif
        public int DelaySteps = 0;     // jumlah langkah penundaan yang aktif
    }

    public class Config
    {
        public List<Template> Templates { get; set; }
        public List<Rule> Rules { get; set; }
        public List<Holiday> Holidays { get; set; }
        public Dictionary<string, List<Bell>> Overrides { get; set; }
        public List<SoundItem> Sounds { get; set; }
        public Dictionary<string, List<DelayStep>> Delays { get; set; }

        public bool Autostart { get; set; }
        public int ToleranceSeconds { get; set; }

        public bool ShutdownEnabled { get; set; }
        public string ShutdownTime { get; set; }
        public int ShutdownDays { get; set; }
        public int ShutdownCountdown { get; set; }

        public string ManualSound { get; set; }
        public int ManualVolume { get; set; }
        public int ManualRepeat { get; set; }
        public bool TrayHintShown { get; set; }

        public int WinX { get; set; }
        public int WinY { get; set; }
        public int WinW { get; set; }
        public int WinH { get; set; }
        public bool WinMaximized { get; set; }

        public bool SsEnabled { get; set; }
        public int SsIdleMinutes { get; set; }
        public int SsStyle { get; set; }            // 0 = jam besar, 1 = papan jadwal, 2 = hitam polos
        public string SsSchoolName { get; set; }
        public string SsBackColor { get; set; }
        public string SsTextColor { get; set; }
        public string SsAccentColor { get; set; }
        public string SsFontName { get; set; }
        public bool SsAllMonitors { get; set; }
        public int SsMonitorOffMinutes { get; set; }  // 0 = tidak mematikan layar

        public Config()
        {
            Templates = new List<Template>();
            Rules = new List<Rule>();
            Holidays = new List<Holiday>();
            Overrides = new Dictionary<string, List<Bell>>();
            Sounds = new List<SoundItem>();
            Delays = new Dictionary<string, List<DelayStep>>();
            WinX = 0;
            WinY = 0;
            WinW = 0;
            WinH = 0;
            WinMaximized = false;
            SsEnabled = false;
            SsIdleMinutes = 5;
            SsStyle = 0;
            SsSchoolName = "";
            SsBackColor = "#000000";
            SsTextColor = "#E8E6E0";
            SsAccentColor = "#EF9F27";
            SsFontName = "Segoe UI";
            SsAllMonitors = true;
            SsMonitorOffMinutes = 0;
            Autostart = true;
            ToleranceSeconds = 30;
            ShutdownEnabled = false;
            ShutdownTime = "15:00:00";
            ShutdownDays = 0x3E;
            ShutdownCountdown = 60;
            ManualSound = "";
            ManualVolume = 100;
            ManualRepeat = 1;
            TrayHintShown = false;
        }

        public static Config CreateDefault()
        {
            Config c = new Config();
            Template t = new Template();
            t.Name = "Contoh Hari Biasa";
            t.Bells.Add(Bell.Make("07:00:00", "Bel Masuk"));
            t.Bells.Add(Bell.Make("09:30:00", "Bel Istirahat"));
            t.Bells.Add(Bell.Make("09:45:00", "Masuk Kembali"));
            t.Bells.Add(Bell.Make("12:00:00", "Bel Pulang"));
            c.Templates.Add(t);
            // Sengaja tanpa aturan: bel baru berbunyi setelah pengguna membuat aturan jadwal.
            return c;
        }

        public void Normalize()
        {
            if (Templates == null) Templates = new List<Template>();
            if (Rules == null) Rules = new List<Rule>();
            if (Holidays == null) Holidays = new List<Holiday>();
            if (Overrides == null) Overrides = new Dictionary<string, List<Bell>>();
            if (Sounds == null) Sounds = new List<SoundItem>();
            foreach (SoundItem si in Sounds) si.Fix();
            if (Delays == null) Delays = new Dictionary<string, List<DelayStep>>();
            List<string> dkeys = new List<string>(Delays.Keys);
            foreach (string k2 in dkeys)
            {
                List<DelayStep> dsteps = Delays[k2];
                DateTime d2;
                if (dsteps == null || dsteps.Count == 0 || (Util.TryParseDate(k2, out d2) && d2 < DateTime.Today.AddDays(-3)))
                    Delays.Remove(k2);
            }
            if (ManualSound == null) ManualSound = "";
            if (SsIdleMinutes < 1) SsIdleMinutes = 1;
            if (SsIdleMinutes > 120) SsIdleMinutes = 120;
            if (SsStyle < 0 || SsStyle > 2) SsStyle = 0;
            if (SsMonitorOffMinutes < 0) SsMonitorOffMinutes = 0;
            if (SsMonitorOffMinutes > 240) SsMonitorOffMinutes = 240;
            if (SsSchoolName == null) SsSchoolName = "";
            if (string.IsNullOrEmpty(SsBackColor)) SsBackColor = "#000000";
            if (string.IsNullOrEmpty(SsTextColor)) SsTextColor = "#E8E6E0";
            if (string.IsNullOrEmpty(SsAccentColor)) SsAccentColor = "#EF9F27";
            if (string.IsNullOrEmpty(SsFontName)) SsFontName = "Segoe UI";
            if (ToleranceSeconds < 0) ToleranceSeconds = 0;
            if (ToleranceSeconds > 600) ToleranceSeconds = 600;
            if (ShutdownCountdown < 10) ShutdownCountdown = 10;
            if (ShutdownCountdown > 600) ShutdownCountdown = 600;
            if (string.IsNullOrEmpty(ShutdownTime)) ShutdownTime = "15:00:00";
            if (ManualVolume < 0 || ManualVolume > 100) ManualVolume = 100;
            if (ManualRepeat < 1 || ManualRepeat > 9) ManualRepeat = 1;

            foreach (Template t in Templates)
            {
                if (t.Name == null) t.Name = "";
                if (t.Bells == null) t.Bells = new List<Bell>();
                foreach (Bell b in t.Bells) b.Fix();
            }
            foreach (Rule r in Rules)
            {
                if (r.Name == null) r.Name = "";
                if (r.Template == null) r.Template = "";
                if (r.Dates == null) r.Dates = new List<string>();
            }
            foreach (Holiday h in Holidays)
            {
                if (h.Name == null) h.Name = "";
            }

            // Bersihkan perubahan harian yang sudah lewat lebih dari 45 hari
            DateTime cutoff = DateTime.Today.AddDays(-45);
            List<string> keys = new List<string>(Overrides.Keys);
            foreach (string k in keys)
            {
                List<Bell> list = Overrides[k];
                DateTime d;
                if (list == null || (Util.TryParseDate(k, out d) && d < cutoff))
                {
                    Overrides.Remove(k);
                    continue;
                }
                foreach (Bell b in list) b.Fix();
            }
        }

        public Template FindTemplate(string name)
        {
            if (name == null) return null;
            foreach (Template t in Templates)
            {
                if (string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        public SoundItem FindSound(string name)
        {
            if (name == null) return null;
            foreach (SoundItem s in Sounds)
            {
                if (string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        public SoundItem FindSoundByFile(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            foreach (SoundItem s in Sounds)
            {
                if (string.Equals(s.FilePath, file, StringComparison.OrdinalIgnoreCase)) return s;
            }
            return null;
        }

        public string UniqueSoundName(string baseName)
        {
            string name = baseName;
            int n = 2;
            while (FindSound(name) != null)
            {
                name = baseName + " (" + n + ")";
                n++;
            }
            return name;
        }

        public void SortSounds()
        {
            List<SoundItem> sorted = Sounds.OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            Sounds.Clear();
            Sounds.AddRange(sorted);
        }

        public Holiday FindHoliday(DateTime d)
        {
            foreach (Holiday h in Holidays)
            {
                if (h.Contains(d)) return h;
            }
            return null;
        }

        public static List<Bell> SortedCopy(List<Bell> src)
        {
            List<Bell> r = new List<Bell>();
            if (src != null)
            {
                foreach (Bell b in src) r.Add(b.Clone());
            }
            return r.OrderBy(x => x.TimeOfDay()).ToList();
        }

        // Jadwal yang berlaku pada tanggal tertentu, sudah termasuk penundaan (bila ada).
        public DayPlan Resolve(DateTime date)
        {
            DayPlan plan = ResolveBase(date);
            List<DelayStep> steps;
            if (plan.Bells.Count > 0 && Delays.TryGetValue(Util.DateKey(date), out steps) && steps != null && steps.Count > 0)
            {
                ApplyDelays(plan, steps);
            }
            return plan;
        }

        // Langkah-langkah penundaan dihitung ulang berurutan dari jadwal dasar.
        static void ApplyDelays(DayPlan plan, List<DelayStep> steps)
        {
            int n = plan.Bells.Count;
            TimeSpan[] times = new TimeSpan[n];
            bool[] dropped = new bool[n];
            for (int i = 0; i < n; i++) times[i] = plan.Bells[i].TimeOfDay();

            int total = 0;
            foreach (DelayStep st in steps)
            {
                TimeSpan cut = Util.ParseHM(st.Cutoff);
                for (int i = 0; i < n; i++)
                {
                    if (dropped[i]) continue;
                    if (!st.OnlyUnrung || times[i] > cut) times[i] = times[i] + TimeSpan.FromMinutes(st.Minutes);
                    if (times[i] >= TimeSpan.FromHours(24)) dropped[i] = true;
                }
                total += st.Minutes;
            }

            List<Bell> result = new List<Bell>();
            for (int i = 0; i < n; i++)
            {
                if (dropped[i]) continue;
                Bell b = plan.Bells[i];
                b.Time = string.Format("{0:00}:{1:00}:{2:00}", times[i].Hours, times[i].Minutes, times[i].Seconds);
                result.Add(b);
            }
            plan.Bells = result.OrderBy(x => x.TimeOfDay()).ToList();
            plan.DelayMinutes = total;
            plan.DelaySteps = steps.Count;
            if (steps.Count == 1) plan.Source += " | DITUNDA " + total + " menit";
            else plan.Source += " | DITUNDA (" + steps.Count + " kali, total " + total + " menit)";
        }

        // Prioritas: perubahan khusus tanggal > aturan Khusus > Libur > aturan Reguler
        public DayPlan ResolveBase(DateTime date)
        {
            DayPlan plan = new DayPlan();
            string key = Util.DateKey(date);

            List<Bell> ov;
            if (Overrides.TryGetValue(key, out ov) && ov != null)
            {
                plan.Kind = "override";
                plan.Source = ov.Count > 0 ? "Jadwal diubah khusus untuk tanggal ini" : "Tanggal ini dikosongkan (tanpa bel)";
                plan.Bells = SortedCopy(ov);
                return plan;
            }

            foreach (Rule r in Rules)
            {
                if (r.Kind != 1 || !r.Matches(date)) continue;
                Template t = FindTemplate(r.Template);
                if (t == null) continue;
                plan.Kind = "special";
                plan.Source = "Jadwal khusus \"" + r.Name + "\" (template " + t.Name + ")";
                plan.Bells = SortedCopy(t.Bells);
                return plan;
            }

            Holiday h = FindHoliday(date);
            if (h != null)
            {
                plan.Kind = "holiday";
                plan.Source = "Libur: " + h.Name + " (tidak ada bel)";
                return plan;
            }

            foreach (Rule r in Rules)
            {
                if (r.Kind != 0 || !r.Matches(date)) continue;
                Template t = FindTemplate(r.Template);
                if (t == null) continue;
                plan.Kind = "regular";
                plan.Source = "Jadwal \"" + r.Name + "\" (template " + t.Name + ")";
                plan.Bells = SortedCopy(t.Bells);
                return plan;
            }

            plan.Kind = "none";
            plan.Source = "Tidak ada jadwal untuk tanggal ini (tidak ada bel)";
            return plan;
        }
    }
}
