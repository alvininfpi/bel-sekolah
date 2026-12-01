using System;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using Timer = System.Windows.Forms.Timer;

namespace BelSekolah
{
    // Pemutar suara memakai komponen bawaan Windows (winmm.dll / MCI).
    // Tidak butuh aplikasi lain (Windows Media Player dll) dan hampir tidak memakai CPU.
    public class AudioPlayer
    {
        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        static extern int mciSendString(string command, StringBuilder returnValue, int returnLength, IntPtr hwndCallback);

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        static extern bool mciGetErrorString(int errorCode, StringBuilder errorText, int errorTextSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        static extern int GetShortPathName(string longPath, StringBuilder shortPath, int bufferLength);

        const string Alias = "belsekolah";

        Timer poll;
        bool playing;
        bool isTest;
        bool nextIsTest;
        int repeatsLeft;
        DateTime deadline = DateTime.MaxValue;
        DateTime startedAt = DateTime.MinValue;

        public AudioPlayer()
        {
            poll = new Timer();
            poll.Interval = 250;
            poll.Tick += OnPoll;
        }

        public bool IsPlaying
        {
            get { return playing; }
        }

        static string MciError(int code)
        {
            StringBuilder sb = new StringBuilder(256);
            if (mciGetErrorString(code, sb, sb.Capacity)) return sb.ToString() + " [kode " + code + "]";
            return "kode MCI " + code;
        }

        int TryOpen(string path, string type)
        {
            int rc = mciSendString("open \"" + path + "\" type " + type + " alias " + Alias, null, 0, IntPtr.Zero);
            if (rc != 0)
            {
                // coba biarkan Windows menentukan jenis perangkatnya
                mciSendString("close " + Alias, null, 0, IntPtr.Zero);
                rc = mciSendString("open \"" + path + "\" alias " + Alias, null, 0, IntPtr.Zero);
            }
            return rc;
        }

        public bool Play(string file, int volume, int repeat, int maxSeconds, out string error)
        {
            bool test = nextIsTest;
            nextIsTest = false;
            bool wasPlaying = playing;
            Stop();
            // beri waktu singkat agar driver MCI selesai menutup suara sebelumnya
            if (wasPlaying) System.Threading.Thread.Sleep(150);
            error = null;

            if (string.IsNullOrEmpty(file) || !File.Exists(file))
            {
                error = "File suara tidak ditemukan: " + file;
                SystemSounds.Exclamation.Play();
                return false;
            }

            string path = file;
            StringBuilder sp = new StringBuilder(520);
            int n = GetShortPathName(file, sp, sp.Capacity);
            if (n > 0 && n < sp.Capacity) path = sp.ToString();

            string ext = Path.GetExtension(file).ToLowerInvariant();
            string type = (ext == ".wav") ? "waveaudio" : "mpegvideo";

            int rc = TryOpen(path, type);
            // Kadang driver MCI gagal sesaat (mis. tepat setelah suara lain ditutup): coba lagi sampai 3 kali.
            for (int attempt = 0; attempt < 3 && rc != 0; attempt++)
            {
                System.Threading.Thread.Sleep(300);
                mciSendString("close " + Alias, null, 0, IntPtr.Zero);
                rc = TryOpen(path, type);
                if (rc == 0) Log.Write("Suara berhasil dibuka pada percobaan ulang ke-" + (attempt + 1));
            }
            if (rc != 0)
            {
                error = "Tidak bisa membuka file suara (" + MciError(rc) + "): " + file;
                SystemSounds.Exclamation.Play();
                return false;
            }

            int v = Math.Max(0, Math.Min(100, volume)) * 10;
            mciSendString("setaudio " + Alias + " volume to " + v, null, 0, IntPtr.Zero);

            rc = mciSendString("play " + Alias, null, 0, IntPtr.Zero);
            if (rc != 0)
            {
                error = "Gagal memutar suara (" + MciError(rc) + ")";
                mciSendString("close " + Alias, null, 0, IntPtr.Zero);
                SystemSounds.Exclamation.Play();
                return false;
            }

            playing = true;
            isTest = test;
            repeatsLeft = Math.Max(1, repeat) - 1;
            startedAt = DateTime.Now;
            deadline = (maxSeconds > 0) ? DateTime.Now.AddSeconds(maxSeconds) : DateTime.MaxValue;
            poll.Start();
            return true;
        }

        // Suara tes dari dialog/daftar: tidak boleh memotong bel jadwal/manual yang sedang berbunyi.
        public bool PlayTest(string file, int volume, int repeat, int maxSeconds, out string error)
        {
            if (playing && !isTest)
            {
                error = "Sebuah bel sedang berbunyi. Tes dibatalkan supaya bel itu tidak terputus.";
                return false;
            }
            nextIsTest = true;
            return Play(file, volume, repeat, maxSeconds, out error);
        }

        // Hanya menghentikan suara jika itu suara tes.
        public void StopTest()
        {
            if (playing && isTest) Stop();
        }

        public void Stop()
        {
            poll.Stop();
            if (playing)
            {
                mciSendString("stop " + Alias, null, 0, IntPtr.Zero);
                mciSendString("close " + Alias, null, 0, IntPtr.Zero);
            }
            playing = false;
            repeatsLeft = 0;
        }

        void OnPoll(object sender, EventArgs e)
        {
            if (!playing)
            {
                poll.Stop();
                return;
            }
            DateTime now = DateTime.Now;
            if (now >= deadline)
            {
                Stop();
                return;
            }
            if ((now - startedAt).TotalMilliseconds < 700) return;

            StringBuilder sb = new StringBuilder(128);
            int rc = mciSendString("status " + Alias + " mode", sb, sb.Capacity, IntPtr.Zero);
            string mode = (rc == 0) ? sb.ToString().Trim().ToLowerInvariant() : "";

            if (mode == "playing" || mode == "paused" || mode == "not ready") return;

            // selesai (stopped) atau error
            if (mode == "stopped" && repeatsLeft > 0)
            {
                repeatsLeft--;
                mciSendString("seek " + Alias + " to start", null, 0, IntPtr.Zero);
                if (mciSendString("play " + Alias, null, 0, IntPtr.Zero) == 0)
                {
                    startedAt = DateTime.Now;
                    return;
                }
            }
            Stop();
        }

        public static string ResolveSound(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return EnsureDefaultSound();
            return s;
        }

        // Membuat bel bawaan (ding-dong) bila belum ada, tanpa file eksternal.
        public static string EnsureDefaultSound()
        {
            string p = Path.Combine(Store.Dir, "bel_default.wav");
            if (File.Exists(p)) return p;
            try
            {
                WriteBellWav(p);
            }
            catch (Exception ex)
            {
                Log.Write("Gagal membuat bel bawaan: " + ex.Message);
            }
            return p;
        }

        static void WriteBellWav(string path)
        {
            int rate = 22050;
            double seconds = 4.0;
            int n = (int)(rate * seconds);
            short[] data = new short[n];
            double[] starts = { 0.0, 1.6 };
            double[] freqs = { 880.0, 660.0 };

            for (int i = 0; i < n; i++)
            {
                double t = (double)i / rate;
                double v = 0;
                for (int k = 0; k < 2; k++)
                {
                    double dt = t - starts[k];
                    if (dt < 0) continue;
                    double env = Math.Exp(-dt * 2.2) * Math.Min(1.0, dt * 200.0);
                    double f = freqs[k];
                    v += env * (Math.Sin(2 * Math.PI * f * dt)
                        + 0.5 * Math.Sin(2 * Math.PI * f * 2.76 * dt)
                        + 0.25 * Math.Sin(2 * Math.PI * f * 5.4 * dt));
                }
                v *= 0.35;
                if (v > 1) v = 1;
                if (v < -1) v = -1;
                data[i] = (short)(v * 32000);
            }

            using (FileStream fs = new FileStream(path, FileMode.Create))
            using (BinaryWriter w = new BinaryWriter(fs))
            {
                int byteCount = n * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + byteCount);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(rate);
                w.Write(rate * 2);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(byteCount);
                for (int i = 0; i < n; i++) w.Write(data[i]);
            }
        }
    }
}
