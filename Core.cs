using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BelSekolah
{
    public static class Log
    {
        static readonly object sync = new object();
        public static List<string> Recent = new List<string>();

        public static string FilePath
        {
            get { return Path.Combine(Store.Dir, "log.txt"); }
        }

        // Dipanggil sekali saat start: pangkas file log yang terlalu besar dan muat bagian akhirnya.
        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                FileInfo fi = new FileInfo(FilePath);
                string[] lines = File.ReadAllLines(FilePath, Encoding.UTF8);
                if (fi.Length > 300 * 1024 && lines.Length > 1000)
                {
                    string[] keep = new string[1000];
                    Array.Copy(lines, lines.Length - 1000, keep, 0, 1000);
                    File.WriteAllLines(FilePath, keep, new UTF8Encoding(false));
                    lines = keep;
                }
                int start = Math.Max(0, lines.Length - 300);
                for (int i = start; i < lines.Length; i++) Recent.Add(lines[i]);
            }
            catch (Exception)
            {
            }
        }

        public static void Write(string msg)
        {
            string line = Util.Stamp(DateTime.Now) + "  " + msg;
            lock (sync)
            {
                Recent.Add(line);
                if (Recent.Count > 300) Recent.RemoveAt(0);
                try
                {
                    if (Store.Dir != null)
                        File.AppendAllText(FilePath, line + Environment.NewLine, new UTF8Encoding(false));
                }
                catch (Exception)
                {
                }
            }
        }
    }

    public static class Store
    {
        public static string Dir;
        public static Config Cfg;
        public static int Version;
        static JavaScriptSerializer ser;

        public static string ConfigPath
        {
            get { return Path.Combine(Dir, "config.json"); }
        }

        public static string BackupDir
        {
            get { return Path.Combine(Dir, "backup"); }
        }

        // Salin config.json ke folder backup (maksimal 60 cadangan terbaru).
        public static void Backup(string reason)
        {
            try
            {
                if (!File.Exists(ConfigPath)) return;
                Directory.CreateDirectory(BackupDir);
                string name = "config-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" + reason + ".json";
                File.Copy(ConfigPath, Path.Combine(BackupDir, name), true);
                string[] files = Directory.GetFiles(BackupDir, "config-*.json");
                Array.Sort(files, StringComparer.Ordinal);
                for (int i = 0; i < files.Length - 60; i++) File.Delete(files[i]);
            }
            catch (Exception ex)
            {
                Log.Write("Gagal membuat cadangan: " + ex.Message);
            }
        }

        static bool CanWrite(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string test = Path.Combine(dir, "write_test.tmp");
                File.WriteAllText(test, "x");
                File.Delete(test);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static void Init()
        {
            string local = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
            if (CanWrite(local))
            {
                Dir = local;
            }
            else
            {
                Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BelSekolah");
                Directory.CreateDirectory(Dir);
            }
            ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            Log.Load();
        }

        static Config TryRead(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                return ser.Deserialize<Config>(json);
            }
            catch (Exception ex)
            {
                Log.Write("Gagal membaca " + Path.GetFileName(path) + ": " + ex.Message);
                return null;
            }
        }

        public static void Load()
        {
            Config c = null;
            if (File.Exists(ConfigPath))
            {
                c = TryRead(ConfigPath);
                if (c == null)
                {
                    Log.Write("config.json rusak, mencoba memakai cadangan (.bak)");
                    try
                    {
                        string bad = ConfigPath + ".rusak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture);
                        File.Copy(ConfigPath, bad, true);
                    }
                    catch (Exception)
                    {
                    }
                    if (File.Exists(ConfigPath + ".bak"))
                    {
                        c = TryRead(ConfigPath + ".bak");
                        if (c != null) Log.Write("PERINGATAN: memakai cadangan config.json.bak karena config.json rusak");
                    }
                }
            }
            bool isNew = (c == null);
            if (c == null) c = Config.CreateDefault();
            c.Normalize();
            Cfg = c;
            Version++;
            Log.Write("Jadwal dimuat (" + (isNew ? "baru/default" : "dari berkas") + ") dari folder " + Dir + ": " +
                c.Templates.Count + " template, " + c.Rules.Count + " aturan, " + c.Holidays.Count + " libur, " +
                c.Overrides.Count + " perubahan per tanggal");
            if (isNew) Save();
            else Backup("startup");
        }

        public static bool Save()
        {
            Version++;
            try
            {
                string json = ser.Serialize(Cfg);
                string tmp = ConfigPath + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(ConfigPath)) File.Copy(ConfigPath, ConfigPath + ".bak", true);
                File.Copy(tmp, ConfigPath, true);
                File.Delete(tmp);
                return true;
            }
            catch (Exception ex)
            {
                Log.Write("GAGAL menyimpan pengaturan: " + ex.Message);
                return false;
            }
        }

        public static bool ImportFrom(string path)
        {
            Config c = TryRead(path);
            if (c == null) return false;
            c.Normalize();
            Cfg = c;
            Save();
            Log.Write("Jadwal diimpor dari " + path);
            return true;
        }

        public static bool ExportTo(string path)
        {
            try
            {
                Save();
                File.Copy(ConfigPath, path, true);
                Log.Write("Jadwal diekspor ke " + path);
                return true;
            }
            catch (Exception ex)
            {
                Log.Write("Gagal ekspor: " + ex.Message);
                return false;
            }
        }
    }

    public static class StartupRegistry
    {
        const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName = "BelSekolah";

        public static void Set(bool on)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(KeyPath, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(ValueName, "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Gagal mengatur autostart: " + ex.Message);
            }
        }
    }
}
