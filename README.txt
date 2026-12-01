BEL SEKOLAH - aplikasi bel otomatis untuk Windows
=================================================

CARA MEMBUAT EXE (sekali saja, di komputer Windows)
1. Taruh semua file di satu folder (misal C:\BelSekolah).
2. Klik dua kali build.bat. Tidak perlu instal apa pun (memakai compiler bawaan Windows).
3. Hasilnya BelSekolah.exe di folder yang sama. Folder "data" dibuat otomatis
   (berisi config.json = jadwal, bel_default.wav, log.txt).
Setelah jadi, file .cs dan build.bat boleh disimpan sebagai cadangan; cukup BelSekolah.exe yang dipakai.

PERTAMA KALI DIJALANKAN
- Sudah ada template contoh "Contoh Hari Biasa", TAPI belum ada aturan, jadi belum ada bel yang berbunyi.
- Tab "Daftar Bel": simpan bel (nama + file suara) sekali, lalu tinggal dipilih saat membuat jadwal atau membunyikan bel manual.
- Tab "Template Jadwal": buat/ubah template dan isi jam bel.
- Tab "Aturan Jadwal": tentukan template dipakai pada hari/tanggal apa, dan mulai kapan sampai kapan.
- Tab "Hari Libur": tambahkan tanggal libur (bel tidak berbunyi).
- Beranda > "Tunda jadwal hari ini...": geser jam bel hari ini +N menit (semua bel, atau hanya yang belum berbunyi dan seterusnya).
  Bisa dikembalikan ke jam asli kapan saja.
- Tab "Kalender": lihat jadwal tiap tanggal, atau ubah jadwal untuk satu tanggal saja.
- Tab "Screensaver": layar penuh saat PC tidak disentuh (gaya Jam besar / Papan jadwal / Hitam polos), warna latar, teks, sorotan, dan font bisa diatur.
  Mati secara bawaan; aktifkan di tab itu.
- Tab "Pengaturan": autostart (langsung membuka tab Beranda), auto shutdown, ekspor/impor jadwal.

URUTAN PRIORITAS JADWAL (dari tertinggi)
1. Perubahan khusus satu tanggal (Edit jadwal hari ini saja / tab Kalender)
2. Aturan jenis "Khusus"
3. Hari Libur
4. Aturan jenis "Reguler" (yang paling atas dalam daftar dipakai lebih dulu)
Bel manual dan tombol jeda selalu bisa dipakai kapan saja.

AGAR BEL ANDAL DI KOMPUTER KHUSUS BEL
- Aktifkan auto-login Windows (jalankan netplwiz) supaya setelah komputer menyala
  aplikasi langsung berjalan tanpa perlu login manual.
- Matikan Sleep/Hibernate: Settings > System > Power > Screen and sleep > Never untuk Sleep.
- Jika memakai auto shutdown, atur juga BIOS "Power On by RTC/Alarm" agar komputer menyala sendiri pagi hari
  (opsional, tergantung komputer).
- Nyalakan volume speaker di Windows dan di speaker fisiknya.
- Untuk PC lemot: format WAV paling ringan. MP3 juga bisa.

CATATAN
- Tombol X pada jendela hanya menyembunyikan aplikasi ke system tray. Keluar lewat klik kanan ikon tray > Keluar.
- Posisi dan ukuran jendela diingat dan dipakai lagi saat aplikasi dibuka.
- Menjalankan aplikasi kedua kali hanya memunculkan jendela yang sudah ada.
- Cadangan jadwal dibuat otomatis setiap aplikasi dimulai dan sebelum perubahan tanggal dihapus: folder data\backup.
  Untuk memulihkan: tab Pengaturan > Impor jadwal > pilih salah satu file di folder backup.
- Jadwal disimpan otomatis. Cadangan otomatis: data\config.json.bak
