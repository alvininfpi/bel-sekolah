using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;

namespace BelSekolah
{
    public static class Util
    {
        public static readonly string[] DayNames = { "Minggu", "Senin", "Selasa", "Rabu", "Kamis", "Jumat", "Sabtu" };
        public static readonly string[] DayShort = { "Min", "Sen", "Sel", "Rab", "Kam", "Jum", "Sab" };
        public static readonly string[] MonthNames = { "Januari", "Februari", "Maret", "April", "Mei", "Juni", "Juli", "Agustus", "September", "Oktober", "November", "Desember" };
        // Urutan tampilan: Senin..Minggu (nilai DayOfWeek)
        public static readonly int[] DayOrder = { 1, 2, 3, 4, 5, 6, 0 };

        public static string DateKey(DateTime d)
        {
            return d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        public static string TimeKey(DateTime d)
        {
            return d.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        }

        public static string Stamp(DateTime d)
        {
            return d.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        public static bool TryParseDate(string s, out DateTime d)
        {
            return DateTime.TryParseExact(s ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d);
        }

        public static string NiceDate(DateTime d)
        {
            return DayNames[(int)d.DayOfWeek] + ", " + d.Day + " " + MonthNames[d.Month - 1] + " " + d.Year;
        }

        public static string ShortDate(DateTime d)
        {
            return d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        public static TimeSpan ParseHM(string s)
        {
            int h = 0, m = 0, sec = 0;
            string[] p = (s ?? "").Split(':');
            if (p.Length > 0) int.TryParse(p[0], out h);
            if (p.Length > 1) int.TryParse(p[1], out m);
            if (p.Length > 2) int.TryParse(p[2], out sec);
            if (h < 0 || h > 23) h = 0;
            if (m < 0 || m > 59) m = 0;
            if (sec < 0 || sec > 59) sec = 0;
            return new TimeSpan(h, m, sec);
        }

        public static string DaysText(int mask)
        {
            mask &= 0x7F;
            if (mask == 0) return "-";
            if (mask == 0x7F) return "Setiap hari";
            if (mask == 0x3E) return "Sen-Jum";
            if (mask == 0x7E) return "Sen-Sab";
            List<string> parts = new List<string>();
            foreach (int d in DayOrder)
            {
                if ((mask & (1 << d)) != 0) parts.Add(DayShort[d]);
            }
            return string.Join(", ", parts.ToArray());
        }

        public static string Hms(TimeSpan t)
        {
            if (t < TimeSpan.Zero) t = TimeSpan.Zero;
            return string.Format("{0:00}:{1:00}:{2:00}", (int)t.TotalHours, t.Minutes, t.Seconds);
        }

        public static string Trunc(string s, int max)
        {
            if (s == null) return "";
            if (s.Length <= max) return s;
            return s.Substring(0, max);
        }

        public static void ShutdownNow()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("shutdown.exe", "/s /f /t 3");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Log.Write("Gagal menjalankan shutdown: " + ex.Message);
            }
        }
    }
}
