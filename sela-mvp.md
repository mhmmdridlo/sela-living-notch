# Sela — Rancangan MVP


Status: rancangan untuk pengembangan berikutnya. Belum ada implementasi.
Direktori pengembangan: `C:\Users\dodow\OneDrive\Laboratory\sela-living notch`.

## Tujuan dan batas lingkup

Bangun aplikasi Windows 10/11 64-bit dengan C# dan WPF. Monitor CPU, GPU, dan RAM adalah tampilan utama. Media Player, Pomodoro, Shelf, To-do List, dan Prayer adalah lima modul tambahan dalam lingkup. Gunakan perilaku Nusa sebagai referensi dan desain visual sendiri.

Urutan pembangunan: (1) overlay, tray, pengaturan dan metrik; (2) Media Player, Pomodoro dan To-do; (3) Shelf dan Prayer; (4) pengujian integrasi, DPI, sleep/resume, dan pemulihan data. Semua tahap tetap merupakan rancangan.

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

## Definisi selesai

Keenam halaman dapat dibuka dari overlay. Setiap fitur lulus skenario penerimaannya, pengaturan dan data persisten kembali setelah restart, serta fitur lain tetap dapat dipakai jika satu integrasi Windows gagal. Pengingat MVP berjalan selama aplikasi aktif di tray. Pengujian antarmodul mencakup Pomodoro, tugas, dan salat yang jatuh tempo berdekatan tanpa menimpa status masing-masing.
