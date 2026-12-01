# Bel Sekolah

Aplikasi bel sekolah otomatis untuk Windows. Ringan, berjalan di background (system tray), dan dirancang untuk komputer yang khusus dipakai membunyikan bel, termasuk komputer lama yang lemot.

Satu file `.exe` kecil, tanpa instalasi, tanpa library tambahan, dan tanpa aplikasi pemutar lain.

## Fitur

**Jadwal**
- **Template jadwal**: buat banyak template (mis. Senin, Jumat, Ujian), masing-masing berisi daftar bel dengan jam, nama, file suara, volume, jumlah ulang, dan durasi maksimal.
- **Aturan jadwal**: tentukan template mana dipakai pada hari atau tanggal tertentu.
  - **Reguler**: jadwal harian/mingguan dengan periode berlaku (mulai sampai kapan).
  - **Khusus**: untuk tanggal atau hari tertentu, boleh banyak tanggal sekaligus. Menimpa hari libur.
- **Hari libur**: tanggal atau rentang tanggal tanpa bel otomatis. Hari tanpa aturan (mis. Minggu) juga otomatis tanpa bel.
- **Edit template langsung berlaku**, atau **edit khusus satu tanggal** lewat tab Kalender atau tombol di Beranda.
- **Kalender pratinjau**: lihat jadwal yang berlaku pada tanggal mana pun.
- **Tunda jadwal hari ini**: geser jam bel +N menit, untuk semua bel atau hanya bel yang belum berbunyi dan seterusnya. Bisa ditumpuk, dibatalkan satu per satu, atau dikembalikan ke jam asli.

**Bel dan suara**
- **Daftar Bel**: simpan bel (nama + file suara + pengaturan) sekali, lalu tinggal dipilih saat membuat jadwal atau membunyikan bel manual. Bisa menambah banyak file sekaligus.
- **Bel manual**: bunyikan suara sekali, kapan saja, tanpa perlu masuk jadwal.
- **Jeda bel**: tahan semua bel selama 15 menit sampai "sampai dilanjutkan" (mis. saat ujian atau upacara).
- Bel bawaan "ding-dong" dibuat otomatis, jadi aplikasi langsung bisa dipakai tanpa file suara.
- Format WAV dan MP3 (juga WMA/M4A bila codec Windows mendukung).
- **Toleransi bel terlewat**: bila komputer lemot atau baru menyala dan telat dari jam bel, bel tetap dibunyikan selama keterlambatan tidak melebihi batas yang diatur.

**Otomatisasi**
- **Autostart** bersama Windows.
- **System tray**: tombol X hanya menyembunyikan jendela, bel tetap berjalan.
- **Auto shutdown** pada jam dan hari tertentu, dengan jendela hitung mundur yang bisa dibatalkan.
- **Hanya satu instance**: menjalankan aplikasi kedua kali hanya memunculkan jendela yang sudah ada.

**Screensaver bawaan aplikasi**
- Tiga gaya: **Jam besar**, **Papan jadwal** (jam + daftar bel hari ini dengan penanda bel berikutnya), dan **Hitam polos**.
- Warna latar, warna teks, warna sorotan, dan font bisa diatur, lengkap dengan pratinjau langsung.
- Muncul setelah komputer tidak disentuh sekian menit. Bisa tampil di semua monitor dan bisa mematikan layar monitor setelah beberapa menit.
- Posisi isi bergeser pelan agar layar tidak terbakar (burn-in). Bel tetap berbunyi saat screensaver tampil.

**Lain-lain**
- Posisi dan ukuran jendela diingat.
- Ekspor/impor jadwal (file JSON) dan cadangan otomatis.
- Riwayat bel dan kejadian penting (`log.txt`).

## Persyaratan

- Windows 7 atau lebih baru (disarankan Windows 10/11).
- .NET Framework 4.x, sudah bawaan Windows 10/11. Tidak perlu instal apa pun.

## Cara membuat `.exe`

Aplikasi dikompilasi dengan compiler bawaan Windows (`csc.exe`), tanpa Visual Studio.

1. Clone atau unduh repositori ini.
2. Klik dua kali `build.bat`.
3. Hasilnya `BelSekolah.exe` di folder yang sama.

Atau jalankan perintahnya manual di Command Prompt pada folder proyek:

```bat
%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /optimize+ /out:BelSekolah.exe ^
  /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll *.cs
```

> Kode memakai C# 5 agar bisa dikompilasi dengan compiler bawaan Windows. Hindari fitur C# 6 ke atas (string interpolation `$""`, operator `?.`, `nameof`, dan sejenisnya) bila ingin tetap bisa memakai `build.bat`.

## Cara pakai singkat

1. Jalankan `BelSekolah.exe`. Sudah ada template contoh "Contoh Hari Biasa", **tetapi belum ada aturan**, sehingga belum ada bel yang berbunyi.
2. Tab **Daftar Bel** (opsional): simpan bel beserta file suaranya.
3. Tab **Template Jadwal**: buat template dan isi jam bel.
4. Tab **Aturan Jadwal**: tentukan template dipakai pada hari/tanggal apa, dan berlaku dari kapan sampai kapan.
5. Tab **Hari Libur**: tambahkan tanggal libur.
6. Tab **Pengaturan**: atur autostart, toleransi, dan auto shutdown.
7. Tab **Screensaver**: aktifkan dan atur tampilan bila diperlukan.

Argumen baris perintah: `BelSekolah.exe /tray` memulai aplikasi langsung tersembunyi di system tray.

### Urutan prioritas jadwal

Dari tertinggi ke terendah:

1. Perubahan khusus satu tanggal (Edit hanya tanggal ini)
2. Aturan jenis **Khusus**
3. **Hari libur**
4. Aturan jenis **Reguler** (aturan paling atas dalam daftar dipakai lebih dulu)

Penundaan jadwal diterapkan di atas hasil urutan di atas. Bel manual dan jeda bel bisa dipakai kapan saja.

## Tips untuk komputer khusus bel

- Aktifkan auto-login Windows (`netplwiz`) agar aplikasi berjalan setelah komputer menyala otomatis.
- Matikan Sleep/Hibernate di pengaturan Power.
- Bila memakai auto shutdown, atur "Power On by RTC/Alarm" di BIOS agar komputer menyala sendiri pagi hari (tergantung perangkat).
- Periksa volume Windows dan speaker fisik. Saat sesi remote dengan *privacy mode* (misalnya AnyDesk), audio komputer bisa dibisukan oleh aplikasi remote tersebut.
- Format WAV paling ringan untuk komputer lemot.
- Simpan file suara di folder yang pendek, misalnya `C:\BelSekolah\Suara`. Jalur yang terlalu panjang (lebih dari 260 karakter) bisa membuat dialog pemilih file Windows gagal membuka file.

## Data dan cadangan

Semua data disimpan di folder `data` di sebelah `BelSekolah.exe` (bila folder itu tidak bisa ditulis, dipakai `%APPDATA%\BelSekolah`).

| File | Isi |
|---|---|
| `data\config.json` | Template, aturan, libur, perubahan per tanggal, penundaan, Daftar Bel, dan semua pengaturan |
| `data\config.json.bak` | Cadangan otomatis dari penyimpanan sebelumnya |
| `data\backup\` | Salinan jadwal yang dibuat setiap aplikasi dimulai dan sebelum perubahan tanggal dihapus (maksimal 60 terakhir) |
| `data\log.txt` | Riwayat bel dan kejadian penting |
| `data\bel_default.wav` | Bel bawaan yang dibuat otomatis |

Untuk memulihkan jadwal: tab **Pengaturan**, **Impor jadwal**, lalu pilih salah satu file di `data\backup\`.

## Struktur proyek

| File | Fungsi |
|---|---|
| `Program.cs` | Titik masuk, pengecekan satu instance |
| `MainForm.cs` | Penjadwal (timer), tray, bel, jeda, shutdown, tunda, posisi jendela, kontrol screensaver |
| `MainForm.Tabs.cs` | Seluruh tab antarmuka |
| `Models.cs` | Model data (bel, template, aturan, libur, Daftar Bel, penundaan) dan logika penentuan jadwal harian |
| `Core.cs` | Log, penyimpanan JSON, cadangan, autostart (registry) |
| `AudioPlayer.cs` | Pemutar suara lewat `winmm.dll` (MCI) dan pembuat bel bawaan |
| `Dialogs.cs` | Dialog bel, Daftar Bel, aturan, libur, tunda, hitung mundur shutdown |
| `UI.cs` | Helper UI dan editor daftar bel |
| `ScreenSaver.cs` | Screensaver: gambar tiga gaya, deteksi idle, layar penuh, pratinjau |
| `Util.cs` | Fungsi bantu tanggal, waktu, dan teks |
| `build.bat` | Skrip kompilasi |

## Catatan teknis

- Windows Forms, satu timer 500 ms. Bel ditentukan dari rentang waktu antar-tick sehingga tidak terlewat dan tidak berbunyi ganda, walaupun komputer lemot.
- Suara diputar lewat MCI (`winmm.dll`), jadi tanpa dependensi dan tanpa pemutar eksternal. MP3 memakai codec bawaan Windows.
- Penyimpanan memakai `JavaScriptSerializer` (`System.Web.Extensions`), dengan penulisan atomik dan cadangan `.bak`.
- Idle screensaver dideteksi dengan `GetLastInputInfo`, sangat ringan.
- Bel di jadwal **menyalin** pengaturan dari Daftar Bel saat dipilih. Mengubah entri Daftar Bel tidak mengubah bel yang sudah ada di jadwal.

## Keterbatasan

- Suara keluar lewat perangkat audio default Windows (pemilihan perangkat output tidak tersedia).
- Screensaver berjalan di dalam aplikasi, bukan screensaver resmi Windows (`.scr`), jadi tidak terhubung dengan pengaturan screensaver dan kunci layar Windows.
- Perubahan per tanggal yang sudah lewat lebih dari 45 hari dibersihkan otomatis.

## Kontribusi

Issue dan pull request dipersilakan. Mohon pertahankan kompatibilitas C# 5 dan kode sumber hanya berisi karakter ASCII agar `build.bat` tetap bisa dipakai di semua Windows.