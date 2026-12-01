using System;
using System.Threading;
using System.Windows.Forms;

namespace BelSekolah
{
    static class Program
    {
        public static AudioPlayer Player;
        static Mutex instanceMutex;

        [STAThread]
        static void Main(string[] args)
        {
            bool createdNew;
            instanceMutex = new Mutex(true, "BelSekolah_Instance_7F3A", out createdNew);
            if (!createdNew)
            {
                // Sudah ada yang berjalan: minta instance lama menampilkan jendelanya, lalu keluar.
                try
                {
                    EventWaitHandle other = EventWaitHandle.OpenExisting("BelSekolah_Show_7F3A");
                    other.Set();
                }
                catch (Exception)
                {
                }
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            try
            {
                Store.Init();
                Store.Load();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Gagal memuat pengaturan:\n" + ex.Message, "Bel Sekolah", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
            {
                Log.Write("ERROR tak terduga: " + e.Exception.Message);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                Exception ex = e.ExceptionObject as Exception;
                Log.Write("ERROR fatal: " + (ex != null ? ex.Message : "tidak diketahui"));
            };

            bool hidden = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "/tray", StringComparison.OrdinalIgnoreCase)) hidden = true;
            }

            Player = new AudioPlayer();
            AudioPlayer.EnsureDefaultSound();
            Application.Run(new MainForm(hidden));
            GC.KeepAlive(instanceMutex);
        }
    }
}
