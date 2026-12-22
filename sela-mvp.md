# Sela — Rancangan MVP


Status: enam modul MVP telah diimplementasikan. Pengujian pada Windows 11 lulus untuk skenario yang tersedia. Lihat verifikasi yang masih terbuka di bawah.
Direktori pengembangan: `C:\Users\dodow\OneDrive\Laboratory\sela-living notch`.

## Tujuan dan batas lingkup

Bangun aplikasi Windows 10/11 64-bit dengan C# dan WPF. Monitor CPU, GPU, dan RAM adalah tampilan utama. Media Player, Pomodoro, Shelf, To-do List, dan Prayer adalah lima modul tambahan dalam lingkup. Gunakan perilaku Nusa sebagai referensi dan desain visual sendiri.

Urutan pembangunan: (1) overlay, tray, pengaturan dan metrik; (2) Media Player, Pomodoro dan To-do; (3) Shelf dan Prayer; (4) pengujian integrasi, DPI, sleep/resume, dan pemulihan data.

Lirik sinkron, riwayat clipboard, Google Calendar, lokasi otomatis, jeda musik otomatis saat salat, AI, OCR, cuaca, lisensi, pembacaan suhu/daya/kipas, dan distribusi Store ditunda. Perubahan lingkup dicatat di dokumen ini sebelum dikerjakan.

## Target platform dan SDK

- .NET 10 LTS SDK x64 dan WPF. Target kompilasi direncanakan `net10.0-windows10.0.19041.0` dengan `SupportedOSPlatformVersion` bernilai `10.0.17763.0`. Versi SDK API untuk kompilasi dan batas OS aplikasi ditetapkan terpisah.
- Batas API adalah Windows 10 1809 (build 17763) x64. Dukungan resmi mengikuti edisi Windows 10 LTSC/Enterprise yang masih didukung Microsoft dan rilis Windows 11 x64 yang masih didukung. Uji aplikasi pada build target masih diperlukan.
- DXGI digunakan untuk enumerasi adapter. Penghitung GPU Engine tersedia di mesin pengembangan saat pemeriksaan. Ketersediaannya pada perangkat lain harus dideteksi saat runtime. Jika tidak tersedia, tampilkan status GPU tidak tersedia.
- API sesi media Windows tersedia sejak build 17763. Akses sesi dan kontrol media dari aplikasi WPF masih perlu diuji saat modul Media dikerjakan.

Referensi: [Dukungan .NET di Windows](https://learn.microsoft.com/dotnet/core/install/windows), [WPF di .NET](https://learn.microsoft.com/dotnet/desktop/wpf/migration/), [DXGI](https://learn.microsoft.com/en-us/windows/win32/direct3ddxgi/d3d10-graphics-programming-guide-dxgi), [telemetri GPU Windows](https://devblogs.microsoft.com/directx/gpus-in-the-task-manager/), dan [API sesi media](https://learn.microsoft.com/en-us/uwp/api/windows.media.control.globalsystemmediatransportcontrolssessionmanager).

## Overlay dan navigasi

Panel ringkas di tengah atas area kerja monitor utama menampilkan CPU 34% · GPU 21% · RAM 58%. Target awal 340 × 36 DIP. Hover membuka panel detail sekitar 440 × 250 DIP dengan grafik 60 detik, tab Performance, Media, Focus, Shelf, Tasks, dan Prayer, serta tombol Sematkan dan Pengaturan. Performance menjadi halaman awal. Gunakan angka lebar tetap, label teks, dan grafik berskala 0–100%.

Hover tidak mengambil fokus. Klik atau aktivasi keyboard membuka interaksi dengan kontrol. Panel yang disematkan tetap terbuka. Beri jeda tutup singkat agar pointer dapat berpindah ke panel detail. Tray menyediakan Tampilkan/Sembunyikan, Pengaturan, dan Keluar. Pengaturan memilih monitor, posisi horizontal, dan GPU. Hitung ulang posisi saat DPI atau area kerja berubah. Jika monitor dicabut, gunakan monitor utama.

## Struktur proyek WPF

~~~text
sela/
├── Sela.sln
└── src/Sela.App/
    ├── Sela.App.csproj
    ├── App.xaml
    ├── App.xaml.cs
    ├── app.manifest
    ├── Shell/
    │   ├── OverlayWindow.xaml
    │   ├── OverlayViewModel.cs
    │   └── SettingsWindow.xaml
    ├── Features/
    │   ├── Performance/
    │   │   ├── PerformanceSampler.cs
    │   │   ├── PerformanceHistory.cs
    │   │   ├── CpuReader.cs
    │   │   ├── GpuReader.cs
    │   │   └── MemoryReader.cs
    │   ├── Media/
    │   ├── Pomodoro/
    │   ├── Shelf/
    │   ├── Todo/
    │   └── Prayer/
    ├── Platform/
    │   ├── NativeMethods.cs
    │   ├── GpuAdapterDiscovery.cs
    │   ├── MonitorService.cs
    │   └── TrayIcon.cs
    ├── Storage/
    │   └── SettingsStore.cs
    └── Resources/
        └── Theme.xaml
~~~

Setiap modul memiliki model, layanan, ViewModel, dan tampilan sesuai kebutuhan. App mengelola startup dan shutdown. Shell mengelola navigasi. Layanan fitur tidak bergantung pada Shell. Publikasikan hasil ke UI lewat dispatcher WPF. Simpan pengaturan dan data pengguna di folder aplikasi lokal per pengguna, di luar checkout OneDrive. Tulis JSON melalui berkas sementara dan penggantian atomik. Tetapkan versi skema pada data persisten.

## Skema pengaturan pengguna v1

Simpan preferensi dalam settings.json di folder Sela di bawah LocalApplicationData Windows, biasanya %LOCALAPPDATA%\Sela. Data tugas, status pengingat tugas, dan daftar path Shelf memiliki skema serta penyimpanan terpisah. Posisi panel, konfigurasi timer, dan preferensi Prayer dapat dipulihkan tanpa menghidupkan kembali sesi runtime.

```json
{
  "schemaVersion": 1,
  "overlay": {
    "monitorId": null,
    "horizontalPosition": 0.5
  },
  "performance": {
    "gpuAdapterId": null
  },
  "pomodoro": {
    "focusMinutes": 25,
    "breakMinutes": 5
  },
  "prayer": {
    "location": null,
    "methodId": null,
    "remindersEnabled": false
  }
}
```

| Kunci | Kontrak v1 |
| --- | --- |
| schemaVersion | Wajib berupa bilangan bulat 1. Versi yang tidak didukung harus dilaporkan dan berkas sumber dipertahankan tanpa ditimpa. |
| overlay.monitorId | String pengenal monitor yang dapat digunakan lintas sesi, atau null untuk monitor utama. Jika monitor tersimpan tidak tersedia, gunakan monitor utama untuk sesi itu dan pertahankan preferensi tersimpan. |
| overlay.horizontalPosition | Bilangan dari 0 sampai 1 dalam rentang posisi horizontal yang tersedia. Nilai 0 di kiri, 0.5 di tengah, 1 di kanan. Posisi dihitung ulang terhadap area kerja monitor dan lebar panel. |
| performance.gpuAdapterId | String pengenal adapter yang dapat digunakan lintas sesi, atau null untuk pemilihan otomatis. Jika adapter tersimpan hilang, gunakan pemilihan otomatis sementara. Jika tidak ada pembacaan yang valid, tampilkan data tidak tersedia. LUID DXGI digunakan untuk pencocokan penghitung pada sesi berjalan. Preferensi GPU menggunakan identitas perangkat dari DXGI dan urutan untuk adapter dengan identitas yang sama. Jika urutan adapter identik berubah, pilihan GPU perlu diperiksa kembali. |
| pomodoro.focusMinutes dan breakMinutes | Bilangan bulat 1–180. Nilai awal masing-masing 25 dan 5 menit. Tenggat dan sisa waktu sesi aktif berada di memori. |
| prayer.location | Null sebelum pengguna memilih kota, atau objek dengan cityId, latitude, longitude, dan timeZoneId. Latitude harus antara −90 dan 90, longitude antara −180 dan 180, dan zona waktu harus dapat dikenali di Windows. |
| prayer.methodId dan remindersEnabled | Metode berupa pengenal string dari katalog metode atau null sebelum dikonfigurasi. Pengingat awal nonaktif. Jadwal dan pengingat membutuhkan kota serta metode yang valid. |

Enumerasi perangkat menggunakan [antarmuka monitor Windows](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-enumdisplaydevicesw) dan [DXGI EnumAdapters1](https://learn.microsoft.com/en-us/windows/win32/api/dxgi/nf-dxgi-idxgifactory1-enumadapters1). Jika Windows tidak memberi antarmuka monitor, nama display menjadi fallback.

Pada startup pertama, gunakan nilai awal. Untuk skema yang didukung, field opsional yang hilang atau nilai preferensi yang tidak valid kembali ke nilai awal per field. Untuk JSON rusak, gunakan nilai awal sesi dan pertahankan berkas lama sebelum penggantian yang eksplisit. Rincian pemulihan dan pengujian restart ada di UI-04. Media mengikuti sesi Windows aktif. Versi pertama tidak memerlukan pengaturan tersendiri untuk Media, Shelf, atau To-do.

## Alur CPU, GPU, dan RAM

Sampler latar belakang mengambil satu snapshot bertanda waktu tiap detik. Hanya satu siklus aktif. ViewModel menampilkan snapshot terbaru dan riwayat 60 detik di memori. Saat sampel gagal, tampilkan tanda — serta celah pada grafik. Sampel gagal pada satu metrik tidak menghalangi dua metrik lainnya.

| Metrik | Pembacaan dan perhitungan |
| --- | --- |
| CPU | GetSystemTimes. Hitung 100 × (Δkernel + Δuser − Δidle) / (Δkernel + Δuser). Kernel mencakup idle. Sampel awal, setelah resume, atau pembagi nol tidak menghasilkan persentase. |
| GPU | Temukan adapter melalui DXGI. Cocokkan LUID dengan penghitung GPU Engine, gabungkan kontribusi proses per engine fisik, lalu tampilkan engine tersibuk pada adapter pilihan. Perbarui daftar instance jika sesi berubah. Saat adapter berubah, mulai ulang riwayat GPU. |
| RAM | GlobalMemoryStatusEx. Hitung total fisik dikurangi fisik tersedia. Tampilkan rasio terhadap total, serta kapasitas terpakai dan total dalam GiB. |

Uji beban CPU, GPU, dan RAM, termasuk GPU terintegrasi dan diskret. Bandingkan tren GPU dengan Task Manager. Angka sesaat dapat berbeda karena periode sampling. Uji GPU tidak tersedia, sleep/resume, monitor dicabut, DPI campuran, dan penghentian sampler saat keluar dari tray.

## Fitur tambahan dan kriteria penerimaan

### Media Player

Nusa mengendalikan pemutar yang muncul di kontrol media Windows dan dapat berpindah sumber. Liriknya berasal dari LRCLIB. [Panduan Nusa](https://nusalabs.app/help/) · [Catatan rilis](https://github.com/rama2555/nusa/releases)

MVP mengendalikan sesi media Windows melalui GlobalSystemMediaTransportControlsSessionManager. Tampilkan judul, artis, sampul jika tersedia, serta tombol play/pause dan sebelumnya/berikutnya sesuai kemampuan sesi. Ikuti sesi aktif dan sediakan pemilihan sumber jika beberapa sesi tersedia. Tangani perubahan melalui event sesi dan playback. Lulus saat kontrol bekerja pada sesi yang mendukungnya dan UI pulih saat sumber ditutup. Pemutaran file lokal mandiri di luar MVP.

### Pomodoro

Nusa menampilkan ronde fokus dan memberi pengingat ketika fase berubah. [Catatan versi Nusa](https://nusalabs.app/whats-new/)

MVP menyediakan fase fokus dan istirahat dengan durasi yang dapat diatur, mulai, jeda, lanjut, reset, dan pengingat akhir fase. Hitung sisa waktu dari tenggat, sehingga keterlambatan UI tidak menambah durasi. Jika tenggat lewat selama sleep, tampilkan fase selesai sekali ketika PC aktif kembali. Fase berikutnya dimulai lewat tindakan pengguna. Durasi tersimpan, timer aktif berlaku selama proses berjalan.

### Shelf

Nusa memiliki Shelf dan menempatkan riwayat clipboard di halaman yang sama. Catatan versinya mendeskripsikan interaksi drag-out. [Catatan versi Nusa](https://nusalabs.app/whats-new/) · [Kebijakan privasi Nusa](https://nusalabs.app/privacy/)

MVP menerima file dari Explorer lewat drag-and-drop, menampilkan daftar, dan mendukung drag-out serta hapus entri. Simpan referensi path lokal. Menghapus entri tidak menghapus file asal. Beri status pada path yang pindah atau hilang. Uji drop beberapa file dan penyeretan item ke Explorer. Perilaku salin atau pindah mengikuti target dan pilihan pengguna, dengan salin sebagai efek yang ditawarkan MVP.

### To-do List

Nusa menampilkan tugas harian, pengingat jatuh tempo, dan kalender. Integrasi Google Calendar tersedia pada Nusa Pro. [Situs resmi Nusa](https://nusalabs.app/) · [Panduan Nusa](https://nusalabs.app/help/)

MVP mendukung tambah, ubah, centang selesai, dan hapus tugas lokal. Tugas dapat memiliki tanggal dan jam. Tampilkan bagian Hari Ini dan Urutkan tugas terjadwal berdasarkan jam. Tugas tanpa jam tetap terlihat pada tanggalnya. Beri pengingat satu kali untuk tugas aktif yang punya jam. Simpan status pengingat agar restart tidak mengulang pengingat yang telah ditampilkan. Kalender mingguan/bulanan dan sinkronisasi ditunda.

### Prayer

Nusa menghitung jadwal pada perangkat, menawarkan pilihan kota, serta menampilkan salat berikutnya dan pengingat. Jeda media otomatis tersedia pada Nusa sebagai opsi. [Situs resmi Nusa](https://nusalabs.app/) · [Catatan versi Nusa](https://nusalabs.app/whats-new/) · [Kebijakan privasi Nusa](https://nusalabs.app/privacy/)

MVP menampilkan Subuh, Zuhur, Asar, Magrib, dan Isya, dengan salat berikutnya, hitung mundur, dan pengingat yang dapat dimatikan. Pengguna memilih kota dari daftar awal Indonesia. Simpan koordinat, zona waktu kota, dan metode perhitungan yang dipilih. Gunakan pustaka perhitungan lokal yang dipilih saat implementasi. Validasi hasil dengan jadwal rujukan untuk kota dan metode yang sama sebelum rilis. Hitung ulang saat tanggal setempat, kota, atau metode berubah. Uji perpindahan setelah Isya ke Subuh hari berikutnya serta pencegahan pengingat ganda setelah sleep/resume.

Sela menghitung secara lokal memakai [Adhan 0.9.0](https://www.nuget.org/packages/Adhan), [fork C# berlisensi MIT](https://github.com/stankovski/adhan-csharp). Katalog awal menggunakan koordinat pusat kota [Jakarta](https://www.geonames.org/1642911/jakarta.html), [Makassar](https://www.geonames.org/1622786/makassar.html), dan [Jayapura](https://www.geonames.org/2082600/jayapura.html) dari GeoNames. Metode awal memakai sudut Subuh/Isya 20°/18° (Kemenag) dan 18°/17° (Muslim World League), Asar Syafi'i, serta tanpa penyesuaian menit tambahan. Nama metode merujuk parameter perhitungan. Jadwal setempat dapat memakai koreksi tambahan. [Metode rujukan AlAdhan](https://aladhan.com/calculation-methods)

### Pembandingan jadwal Prayer

Uji membandingkan 60 waktu salat dari Jakarta, Makassar, dan Jayapura pada 22 Juni dan 22 Desember 2026. Setiap permintaan AlAdhan menggunakan koordinat katalog, zona waktu kota yang ekuivalen, metode 20 untuk Kemenag atau 3 untuk MWL, serta Asar Syafi'i (school=0). Batas verifikasi adalah selisih absolut dua menit. Hasilnya 55 waktu identik hingga menit dan lima waktu Sela satu menit lebih lambat.

| Kota | Tanggal | Metode | Waktu dengan selisih +1 menit |
| --- | --- | --- | --- |
| Jakarta | 22 Juni 2026 | Kemenag dan MWL | Asar |
| Jakarta | 22 Desember 2026 | MWL | Isya |
| Jayapura | 22 Juni 2026 | Kemenag dan MWL | Asar |

Pembandingan ini memakai metode bernama Kemenag dari AlAdhan. Jadwal publikasi resmi tiap kota dapat memakai koreksi tambahan. [Dokumentasi API](https://aladhan.com/prayer-times-api) · [Contoh rujukan Jakarta](https://api.aladhan.com/v1/timings/22-12-2026?latitude=-6.21462&longitude=106.84513&timezonestring=Asia%2FJakarta&method=3&school=0) · [Contoh rujukan Jayapura](https://api.aladhan.com/v1/timings/22-06-2026?latitude=-2.53371&longitude=140.71813&timezonestring=Asia%2FJayapura&method=20&school=0)

## Definisi selesai

Keenam halaman dapat dibuka dari overlay. Setiap fitur lulus skenario penerimaannya, pengaturan dan data persisten kembali setelah restart, serta fitur lain tetap dapat dipakai jika satu integrasi Windows gagal. Pengingat MVP berjalan selama aplikasi aktif di tray. Pengujian antarmodul mencakup Pomodoro, tugas, dan salat yang jatuh tempo berdekatan tanpa menimpa status masing-masing.

### Status verifikasi MVP

- Pada Windows 11 x64, overlay membuka keenam halaman, build Release berjalan sebagai pengguna biasa, data lokal pulih setelah restart, dan perubahan layar serta resume lulus simulasi. [Bukti per tahap](sela-development-result.md)
- Windows 10 x64 belum diuji. Skenario DPI campuran, perubahan area kerja nyata, cabut-pasang monitor, dan sleep/resume fisik tetap terbuka di QA-06.
- Pergantian riwayat pada sistem dengan iGPU dan GPU diskret masih terbuka di PERF-08. Uji langsung Explorer sebagai target Shelf dan tampilan banner pemberitahuan Windows juga belum tercatat.
- Penerimaan MVP lintas lingkungan menunggu verifikasi tersebut.
