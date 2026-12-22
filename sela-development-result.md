# Sela - Hasil Pengembangan MVP

> Dihasilkan oleh scripts/Sync-DevelopmentResult.ps1 dari [checklist dan log progres](sela-development-todo.md). Perbarui sumber untuk mengubah laporan.

Selesai: **73** | Dikerjakan: **2** | Belum mulai: **1**

## Dokumentasi

- [✅] **DOC-01** Rancangan MVP dan checklist tersedia. Bukti ada di `sela-mvp.md` dan dokumen ini.
  - **2026-12-21** Checklist disusun dari rancangan MVP. Direktori hanya berisi rancangan saat diperiksa.
  - Langkah berikutnya: Lanjut ke inventarisasi BASE-01.
- [✅] **DOC-02** README dan panduan kontribusi tersedia. Bukti ada di README.md dan CONTRIBUTING.md.
  - **2026-12-21** README menjelaskan status dan lingkup proyek. CONTRIBUTING menjelaskan alur kontribusi, Git, dan pembaruan checklist.
  - Langkah berikutnya: Gunakan panduan selama pengembangan.

## Fondasi WPF

- [✅] **BASE-01** Inventarisasi isi repo, baca AGENTS.md jika tersedia, dan catat SDK .NET yang benar-benar terpasang.
  - **2026-12-21** git ls-files menemukan empat dokumen Markdown. Branch developer-1 bersih saat pemeriksaan. AGENTS.md tidak ditemukan di repo atau direktori induknya. dotnet --info dan dotnet --list-sdks tidak menemukan SDK. Host dan runtime yang terdeteksi adalah .NET Core 3.1.32.
  - Langkah berikutnya: BASE-02 menentukan target framework dan memverifikasi kompatibilitas Windows. SDK yang cocok diperlukan sebelum membuat dan build proyek.
- [✅] **BASE-02** Pilih target framework dan versi minimum Windows setelah memeriksa kompatibilitas WPF, DXGI, penghitung GPU, dan API sesi media.
  - **2026-12-21** Dipilih .NET 10 LTS SDK x64, WPF, TFM net10.0-windows10.0.19041.0, dan batas OS build 17763. Dukungan edisi Windows, DXGI, dan minimum API media diverifikasi dari dokumentasi Microsoft di sela-mvp.md. Get-Counter -ListSet 'GPU Engine' menemukan kategori lokal. SDK belum terdeteksi dan pengujian aplikasi belum dilakukan.
  - Langkah berikutnya: Pasang SDK x64 yang sesuai sebelum menjalankan BASE-03, lalu uji build dan startup pada BASE-05.
- [✅] **BASE-03** Buat Sela.sln dan src/Sela.App/Sela.App.csproj untuk Windows x64.
  - **2026-12-21** WinGet memasang .NET SDK 10.0.405 x64. Sela.sln memuat src/Sela.App/Sela.App.csproj dengan WPF, platform x64, TFM net10.0-windows10.0.19041.0, dan batas OS 10.0.17763.0. dotnet build Sela.sln --nologo berhasil dengan 0 peringatan dan 0 error. .gitignore mengecualikan output build dan metadata IDE.
  - Langkah berikutnya: BASE-04 melengkapi manifest dan struktur folder. Startup aplikasi belum diuji.
- [✅] **BASE-04** Siapkan App.xaml, App.xaml.cs, app.manifest, dan folder Shell, Features, Platform, Storage, serta Resources sesuai rancangan.
  - **2026-12-21** App.xaml memuat resource tema dan jendela Shell. App.xaml.cs tetap menjadi entry point WPF. Manifest x64 ditautkan ke proyek dengan asInvoker dan PerMonitorV2. Folder Shell, Features, Platform, Storage, dan Resources disiapkan. dotnet build Sela.sln --nologo berhasil dengan 0 peringatan dan 0 error.
  - Langkah berikutnya: BASE-05 menguji startup sebagai pengguna biasa.
- [✅] **BASE-05** Verifikasi build awal dan startup sebagai pengguna biasa. Catat SDK, OS, perintah, serta hasilnya.
  - **2026-12-21** Windows 26H2 x64 build 26300.10251 dan .NET SDK 10.0.405. dotnet build Sela.sln --nologo berhasil dengan 0 peringatan dan 0 error. Di bawah token non-elevated, Sela.App.exe menampilkan jendela berjudul Sela. CloseMainWindow menutup aplikasi dengan exit code 0. Windows 10 belum diuji pada tahap ini.
  - Langkah berikutnya: Lanjut BASE-06 untuk lifecycle layanan dan shutdown.
- [✅] **BASE-06** Tetapkan lifecycle App untuk membuat layanan, menghentikan pekerjaan latar belakang, dan melepas event saat keluar.
  - **2026-12-21** App membuka Shell secara eksplisit dan menyediakan registrasi layanan disposable serta pekerja dengan token pembatalan. Saat Shell ditutup, App membatalkan pekerjaan, menunggu task selesai, melepas layanan berurutan terbalik dan mencopot handler Closing. Build berhasil tanpa warning/error; jendela Sela dibuka dan ditutup dengan exit code 0. Belum ada layanan fitur yang terdaftar sehingga smoke test hanya memverifikasi lifecycle Shell.
  - Langkah berikutnya: Lanjut BASE-07 untuk pemisahan layanan fitur dan pembaruan UI melalui dispatcher.
- [✅] **BASE-07** Pisahkan layanan fitur dari Shell dan kirim pembaruan visual melalui dispatcher WPF.
  - **2026-12-21** Pengelolaan pekerja dan layanan dipindahkan ke Platform/ApplicationLifetime tanpa dependensi WPF atau Shell. App merutekan permintaan shutdown lintas thread melalui dispatcher dan perubahan status jendela saat shutdown terjadi di thread UI. Build berhasil dengan 0 peringatan dan 0 error; jendela membuka dan menutup dengan exit code 0. Pengujian data fitur ke UI tetap dilakukan saat modul terkait tersedia.
  - Langkah berikutnya: Lanjut ke UI-01 untuk skema pengaturan berversi.

## Pengaturan, overlay, dan tray

- [✅] **UI-01** Tentukan skema pengaturan berversi untuk monitor, posisi horizontal, GPU, dan preferensi tiap fitur.
  - **2026-12-21** sela-mvp.md mendefinisikan settings.json v1 dengan contoh JSON, nilai awal, validasi, fallback monitor dan GPU, serta preferensi Pomodoro dan Prayer. Contoh JSON diperiksa dengan ConvertFrom-Json. Penyimpanan dan pengujian restart belum dikerjakan.
  - Langkah berikutnya: Lanjut UI-02 untuk lokasi data lokal per pengguna.
- [✅] **UI-02** Simpan data per pengguna di folder aplikasi lokal di luar checkout OneDrive.
  - **2026-12-21** Startup Sela menyiapkan %LOCALAPPDATA%\Sela melalui LocalDataDirectory, di luar checkout OneDrive. Aplikasi mencatat kegagalan akses tanpa beralih ke folder proyek. Build bersih dan uji startup membuat folder pada startup pertama, membuka jendela Sela, lalu keluar dengan kode 0. Berkas pengaturan belum ditulis.
  - Langkah berikutnya: Lanjut UI-03 untuk penulisan JSON atomik.
- [✅] **UI-03** Buat penyimpanan JSON dengan file sementara dan penggantian atomik. Pastikan penyimpanan gagal tidak merusak salinan terakhir.
  - **2026-12-21** SettingsStore menulis JSON ke file sementara unik di folder tujuan, flush ke disk, lalu File.Move untuk simpan pertama atau File.Replace untuk mengganti file lama. Uji sementara lulus untuk simpan pertama, penggantian, tujuan terkunci, pembatalan, dan pembersihan file sementara. Build 0 warning/error. Startup belum memanggil penyimpanan pengaturan.
  - Langkah berikutnya: Lanjut UI-04 untuk pembacaan pengaturan, pemulihan, dan restart.
- [✅] **UI-04** Tangani startup pertama, JSON rusak, dan versi skema yang tidak didukung. Verifikasi hasil restart.
  - **2026-12-21** Startup membaca settings.json v1, memakai nilai awal untuk file yang belum ada dan field tidak valid, serta melindungi JSON rusak atau skema yang belum didukung dari penimpaan. Uji folder sementara lulus untuk startup pertama, buka ulang data v1, fallback per field, JSON rusak, versi hilang, versi tak didukung, dan perlindungan tulis. Dua startup WPF berakhir dengan exit code 0, tanpa mengubah pengaturan nyata. Build 0 warning/error.
  - Langkah berikutnya: Lanjut UI-05 untuk overlay ringkas.
- [✅] **UI-05** Buat overlay ringkas sekitar 340 × 36 DIP dengan CPU, GPU, RAM, label terbaca, dan angka lebar tetap.
  - **2026-12-21** Shell menampilkan overlay ringkas 340 x 36 DIP, di tengah atas area kerja monitor utama. CPU, GPU, dan RAM memakai label teks dan kolom nilai lebar tetap. Nilai belum tersedia ditampilkan sebagai tanda pisah. Build 0 warning/error. UI Automation menemukan ketiga label dan status tidak tersedia, dengan ukuran 340 x 36 pada mesin uji. Aplikasi menutup dengan kode 0.
  - Langkah berikutnya: Lanjut UI-06 untuk panel detail dan tab. Pembacaan metrik dikerjakan pada tahap Performance.
- [✅] **UI-06** Buat panel detail sekitar 440 × 250 DIP dengan tab Performance, Media, Focus, Shelf, Tasks, Prayer, serta tombol Sematkan dan Pengaturan.
  - **2026-12-21** Klik ringkasan membuka panel 440 x 250 DIP dengan Performance, Media, Focus, Shelf, Tasks, Prayer, Sematkan, dan Pengaturan. Dialog Pengaturan menampilkan preferensi saat ini dalam mode baca-saja. Build 0 warning/error. UI Automation memverifikasi ukuran, tab, sematan mencegah penutupan manual, dialog buka-tutup, kembali ke ukuran ringkas, dan shutdown kode 0. Hover, pengeditan pengaturan, dan isi modul belum diuji atau tersedia di langkah ini.
  - Langkah berikutnya: Lanjut UI-07 untuk menetapkan halaman awal dan visibilitas fitur.
- [✅] **UI-07** Jadikan Performance halaman awal. Tampilkan halaman fitur sesuai tahap implementasinya.
  - **2026-12-21** Performance menjadi tab awal yang aktif. Tab Media, Focus, Shelf, Tasks, dan Prayer tetap terlihat tetapi dinonaktifkan sampai modul tersedia, dengan tooltip dan keterangan aksesibilitas. UI Automation memverifikasi pilihan awal, status kelima tab, pesan data Performance, dan shutdown kode 0. Build 0 warning/error.
  - Langkah berikutnya: Lanjut UI-08 untuk membuka panel dengan hover tanpa merebut fokus.
- [✅] **UI-08** Buka panel lewat hover tanpa mengambil fokus. Berikan jeda tutup agar pointer bisa berpindah ke area detail.
  - **2026-12-21** Panel membuka setelah hover 180 ms dan menutup setelah pointer keluar 350 ms. Pointer yang masuk kembali membatalkan penutupan. Timer dihentikan saat jendela ditutup. Build 0 warning/error. Uji pointer memverifikasi ekspansi tanpa perubahan foreground window, jeda, masuk kembali ke panel, kembali ke ukuran ringkas, dan shutdown kode 0.
  - Langkah berikutnya: Lanjut UI-09 untuk fokus dan keyboard.
- [✅] **UI-09** Aktifkan kontrol melalui klik atau keyboard. Uji perpindahan fokus dan akses tombol.
  - **2026-12-21** Klik panel yang dibuka melalui hover mempertahankan detail dan memberi fokus ke ringkasan. Panel tetap terbuka saat fokus keyboard berada di sana. Uji input pada build terpisah memverifikasi klik, Tab ke Sematkan dan Pengaturan, Escape menutup panel dan memulihkan fokus, Space membuka kembali, serta shutdown kode 0. Build terpisah lulus tanpa warning/error karena instance pengguna mengunci output Debug.
  - Langkah berikutnya: Lanjut UI-10 untuk siklus semat dan lepas semat.
- [✅] **UI-10** Pastikan Sematkan menjaga panel terbuka dan melepas sematan mengembalikan perilaku hover.
  - **2026-12-21** Sematkan menghentikan timer penutupan dan mengubah label menjadi Lepas sematan. Lepas sematan mengaktifkan lagi penutupan berdasarkan posisi pointer; jika kontrol detail masih punya fokus saat menutup, fokus kembali ke ringkasan. Build terpisah 0 warning/error. Uji memverifikasi panel bertahan setelah pointer keluar, Space melepas sematan saat pointer di luar, fokus kembali, siklus hover berikutnya berfungsi, dan shutdown kode 0.
  - Langkah berikutnya: Lanjut UI-11 untuk menu system tray.
- [✅] **UI-11** Tambahkan menu tray Tampilkan/Sembunyikan, Pengaturan, dan Keluar.
  - **2026-12-21** Sela mendaftarkan ikon tray Windows dengan Tampilkan/Sembunyikan, Pengaturan, dan Keluar. Label mengikuti visibilitas overlay. Pengaturan dapat dibuka saat overlay tersembunyi, dan Keluar memakai lifecycle aplikasi untuk melepas ikon serta menu. Build terpisah 0 warning/error. Smoke test WPF menjalankan aksi menu secara programatis dan memverifikasi label, hide/show, dialog saat tersembunyi, exit code 0, dan disposal menu.
  - Langkah berikutnya: Lanjut UI-12 untuk pengaturan monitor, posisi, dan GPU yang dapat diubah dan disimpan.
- [✅] **UI-12** Tambahkan pemilihan monitor, posisi horizontal, dan GPU. Pulihkan pilihan setelah restart.
  - **2026-12-21** Dialog menyimpan monitor, posisi horizontal dan GPU secara atomik, mempertahankan preferensi fitur lain, lalu menerapkan posisi overlay. Monitor dan GPU ditemukan melalui Windows/DXGI. Build 0 warning/error. Uji dialog dengan folder settings terisolasi memverifikasi enumerasi, Simpan, pembacaan kembali dari store baru dan pengisian ulang ketiga kontrol, penempatan di area kerja, dan shutdown kode 0. Hot-plug, DPI campuran, dan pemakaian GPU untuk metrik belum diuji pada tahap ini.
  - Langkah berikutnya: Lanjut UI-13 untuk reposisi saat DPI, resolusi, atau area kerja berubah.
- [✅] **UI-13** Posisikan panel terhadap area kerja monitor. Hitung ulang pada perubahan DPI, resolusi, dan area kerja.
  - **2026-12-21** Perubahan resolusi, pengaturan Windows, dan DPI WPF menjadwalkan reposisi tanpa aktivasi. Pekerjaan duplikat digabung di dispatcher dan hook dilepas saat tutup. Area kerja dibaca langsung dari Win32. Build 0 warning/error. Uji jendela terisolasi menggeser overlay, lalu memverifikasi pemulihan posisi dari pesan display serta simulasi callback pengaturan dan DPI. Shutdown kode 0. Perubahan konfigurasi fisik dan DPI campuran belum diuji.
  - Langkah berikutnya: Lanjut UI-14 untuk fallback saat monitor terpilih dilepas.
- [✅] **UI-14** Pulihkan overlay ke monitor utama jika monitor terpilih dilepas. Uji posisi dan visibilitas setelah dipasang kembali.
  - **2026-12-21** Reposisi membaca daftar monitor aktif langsung dari EnumDisplayMonitors dan GetMonitorInfoW. Monitor yang hilang memakai monitor utama tanpa menimpa pilihan, sehingga monitor asal dipilih kembali jika muncul. Build 0 warning/error. Uji inventaris simulasi melepas dan memasang kembali monitor. Uji jendela dengan ID monitor palsu memverifikasi fallback dan posisi kiri di monitor utama, pengaturan utuh, serta overlay tersembunyi tetap tersembunyi. Cabut-pasang monitor fisik tetap masuk pengujian integrasi.
  - Langkah berikutnya: Lanjut PERF-01 untuk model snapshot metrik.
- [✅] **UI-15** Implementasikan notch hitam dan navigasi enam halaman sesuai `sela-ui-implementation.md`. Verifikasi posisi, indikator, keterbacaan, dan fokus pada skala 100%.
  - **2026-12-23** Notch 120 × 16 DIP di tepi atas area kerja dan panel 440 × 250 DIP memakai satu jangkar. Urutan halaman mengikuti panduan, indikator mempunyai nama aksesibel, dan teks status terbaca pada panel gelap. Build 0 warning/error. WPF pada Windows 11 26H2 build 26300, 100% memverifikasi jangkar di tengah dan dekat tepi kiri, navigasi panah dan indikator, fokus saat buka dan Escape, perilaku Escape saat disematkan, target Shelf kosong, jadwal Prayer, serta kontrol mulai/reset Pomodoro. Tangkapan layar notch dan enam halaman ditinjau.
  - Langkah berikutnya: UI-16 masih terbuka. Lingkungan pengujian tidak dapat memindahkan pointer OS. Uji desktop interaktif dan konfigurasi fisik masih diperlukan.
- [ ] **UI-16** Verifikasi interaksi UI baru di desktop interaktif dan perangkat fisik. Uji hover saat aplikasi lain aktif, klik/Space, Tab/Shift+Tab, tray dan Pengaturan, kondisi tepi tiap fitur, serta 150%, area sempit, dan perubahan monitor dengan DPI campuran.
- [✅] **UI-17** Terapkan redesign enam halaman dari revisi terbaru `sela-ui-implementation.md`. Verifikasi tampilan WPF, kontrol bersegmen, daftar bergulir, dan tata letak Prayer saat sempit.
  - **2026-12-23** Redesign WPF menghadirkan bahu melengkung, judul halaman tetap, ikon Sematkan/Pengaturan, permukaan matte, dan indikator mint. Grafik Performance memakai garis mint. Prayer menyorot salat berikutnya dan menjadikan jadwal bertumpuk saat ruang sempit. To Do List dan Pomodoro memakai pilihan bersegmen. Shelf menampilkan ikon baki, sedangkan Media memakai sampul membulat dan kontrol ikon. Build 0 warning/error. WPF pada Windows 11 26H2, skala 100%, memverifikasi enam halaman, navigasi dan fokus, daftar tugas terisi termasuk tanpa tanggal dan judul panjang, centang, gulir dengan aksi tetap, Prayer dengan panel 330 DIP, Shelf kosong, kontrol Pomodoro, serta pemilih sumber dan Media dijeda tanpa sampul menggunakan data simulasi.
  - Langkah berikutnya: UI-16 tetap terbuka untuk hover interaktif, perangkat fisik, skala tambahan, dan skenario fitur yang memerlukan input atau sesi langsung.

## Performance — CPU, GPU, RAM

- [✅] **PERF-01** Definisikan satu snapshot berisi waktu sampel, nilai, dan status per metrik.
  - **2026-12-21** PerformanceSnapshot mendefinisikan waktu sampel dan pembacaan CPU, GPU, serta RAM dengan status independen. Nilai 0 persen sah dan berbeda dari nilai kosong. RAM menyertakan byte terpakai dan total serta persentase dari kapasitas yang sama. Build 0 warning/error. Uji model lulus untuk timestamp, nilai idle, pemanasan, kegagalan, kapasitas RAM, dan penolakan masukan tidak valid.
  - Langkah berikutnya: Lanjut PERF-02 untuk pembacaan CPU melalui GetSystemTimes.
- [✅] **PERF-02** Implementasikan CPU via GetSystemTimes. Hitung 100 × (Δkernel + Δuser − Δidle) / (Δkernel + Δuser).
  - **2026-12-21** CpuReader mengambil baseline GetSystemTimes, lalu menghitung penggunaan dari delta kernel, user, dan idle. Pada sistem di atas 64 prosesor logis, metrik CPU ditandai tidak tersedia karena API hanya membaca grup pemanggil. Build 0 warning/error. Uji lulus untuk sampel sintetis dengan hasil 50 persen dan pembacaan CPU langsung di Windows setelah baseline.
  - Langkah berikutnya: Lanjut PERF-03 untuk kasus tepi dan reset baseline setelah resume. Overlay belum terhubung ke pembaca.
- [✅] **PERF-03** Uji baseline awal, pembagi nol, hasil tidak valid, dan baseline ulang saat resume.
  - **2026-12-21** CpuReader membuang baseline ketika hasil invalid dan menyediakan reset untuk resume. Uji sintetis lulus untuk pembagi nol, masing-masing counter mundur, idle melebihi kernel, kegagalan baca, pemulihan, 0/100 persen, dan reset baseline saat resume disimulasikan. Build 0 warning/error.
  - Langkah berikutnya: Lanjut PERF-04 untuk RAM. Sambungkan notifikasi resume Windows saat sampler berjalan di PERF-09 dan uji sleep/resume fisik di tahap integrasi.
- [✅] **PERF-04** Implementasikan RAM via GlobalMemoryStatusEx. Hitung total fisik dikurangi tersedia, persentase, dan GiB.
  - **2026-12-21** MemoryReader membaca RAM fisik melalui GlobalMemoryStatusEx. RAM terpakai adalah total dikurangi tersedia. Model mengembalikan persentase dan kapasitas GiB dari data yang sama. Kegagalan API dan kapasitas invalid tidak menghasilkan angka. Build 0 warning/error. Uji konversi, batas 0/100 persen, kegagalan, dan pembacaan Windows langsung lulus.
  - Langkah berikutnya: Lanjut PERF-05 untuk pencocokan adapter GPU dengan instance GPU Engine.
- [✅] **PERF-05** Enumerasi adapter GPU melalui DXGI. Cocokkan LUID adapter pilihan dengan instance GPU Engine.
  - **2026-12-21** Adapter DXGI dipilih dari ID tersimpan, dengan fallback ke adapter hardware pertama jika perlu. Pencocokan GPU Engine memakai seluruh LUID 64 bit serta membaca PID, adapter fisik, dan indeks engine dari instance yang cocok. Build 0 warning/error. Uji sintetis memverifikasi dua adapter, fallback, urutan LUID, dan penolakan nama invalid. Uji langsung mencocokkan adapter DXGI mesin ini dengan instance GPU Engine dari Windows. Pembacaan persen GPU belum dihubungkan.
  - Langkah berikutnya: Lanjut PERF-06 untuk agregasi engine tersibuk.
- [✅] **PERF-06** Gabungkan kontribusi proses per engine fisik dan tampilkan penggunaan engine tersibuk.
  - **2026-12-21** GpuUtilization menyaring LUID, menjumlahkan kontribusi per adapter fisik dan engine, membatasi total pada 100 persen, lalu mengambil engine tersibuk. Sampel invalid diabaikan dan 0 persen tetap valid. Build 0 warning/error. Uji sintetis lulus untuk agregasi, pemisahan engine/adapter, pembatasan, status kosong dan invalid. Sampel aktual GPU Engine dari Windows juga berhasil diagregasi. Koneksi penghitung runtime dan tampilan overlay belum tersedia.
  - Langkah berikutnya: Lanjut PERF-07 untuk query GPU Engine dan perubahan instance.
- [✅] **PERF-07** Perbarui instance penghitung saat proses atau sesi berubah. Tangani penghitung yang hilang atau tidak tersedia.
  - **2026-12-21** GpuReader memakai query wildcard PDH untuk mengumpulkan instance terbaru, membuat baseline, menangani penghitung hilang dan adapter tanpa instance, serta melepas query saat disposal. Build 0 warning/error. Uji Windows memverifikasi pembacaan langsung, penghitung palsu tidak tersedia, LUID tanpa kecocokan, disposal, dan instance GPU proses Direct3D muncul serta hilang tanpa membuat ulang query. Pembaca belum dihubungkan ke loop aplikasi.
  - Langkah berikutnya: Lanjut PERF-08 untuk identitas adapter dan reset riwayat GPU saat pilihan berganti.
- [ ] 🚧 **PERF-08** Bersihkan hanya riwayat GPU saat adapter berganti. Uji sistem dengan GPU terintegrasi dan diskret.
  - **2026-12-21** PerformanceHistory membawa LUID adapter aktual dan mengosongkan nilai GPU lama saat adapter berubah, sambil menjaga timestamp, CPU, dan RAM. Build 0 warning/error. Simulasi lulus untuk pindah dua GPU, kembali ke adapter pertama, hilangnya adapter, kegagalan pada adapter yang sama, salinan independen, dan retensi. DXGI mendeteksi satu adapter hardware, NVIDIA GeForce GTX 1060 6GB.
  - Langkah berikutnya: Lanjut PERF-09 untuk sampler. PERF-08 tetap terbuka sampai perilaku diverifikasi pada mesin dengan GPU terintegrasi dan diskret.
- [✅] **PERF-09** Jalankan satu siklus sampling per detik di latar belakang dengan pembatalan dan tanpa siklus tumpang tindih.
  - **2026-12-21** App menjalankan satu sampler PeriodicTimer di latar belakang, menerbitkan snapshot CPU/GPU/RAM dan salinan riwayat, serta menghentikan worker lewat lifecycle. Notifikasi resume menjadwalkan reset baseline CPU dan GPU. Build 0 warning/error. Uji WPF lulus untuk data langsung, interval sekitar satu detik, penolakan worker kedua, simulasi resume dengan baseline baru, pemulihan, dan penghentian publikasi setelah keluar. Overlay belum membaca snapshot.
  - Langkah berikutnya: Lanjut PERF-10 untuk isolasi kegagalan tiap metrik. Uji sleep fisik tetap pending di tahap integrasi.
- [✅] **PERF-10** Isolasi kegagalan tiap metrik. Bedakan nilai 0% dari data yang tidak tersedia.
  - **2026-12-21** Sampler menangani kegagalan pembacaan CPU, GPU termasuk pencarian adapter, dan RAM secara terpisah. Hasil gagal tidak memiliki nilai dan tidak menghambat metrik lain. Nilai 0 persen tetap sah. Build 0 warning/error. Uji injeksi pada jalur capture lulus untuk kegagalan ketiga pembaca, pemulihan sampel berikutnya, status kosong, dan pembatalan yang tetap diteruskan.
  - Langkah berikutnya: Lanjut PERF-11 untuk nilai ringkas dan grafik riwayat 60 detik.
- [✅] **PERF-11** Simpan riwayat 60 detik di memori. Gambar grafik 0–100% dengan celah pada sampel gagal dan tampilkan — pada ringkasan.
  - **2026-12-21** Overlay menampilkan persen CPU/GPU/RAM dari snapshot terbaru dan tanda pisah saat data kosong. Panel Performance menampilkan tiga grafik 60 detik pada skala tetap 0 sampai 100 persen dan kapasitas RAM GiB. Sampel invalid dan jeda sampling memutus garis. Dispatcher memperbarui UI saat overlay terlihat. Build 0 warning/error. Uji WPF memverifikasi tiga angka langsung, detail GiB, ukuran grafik, celah, sumbu tetap, dan pembedaan 0 persen dari data kosong.
  - Langkah berikutnya: Lanjut PERF-12 untuk uji perubahan beban dan pembandingan tren dengan Task Manager.
- [✅] **PERF-12** Uji perubahan beban CPU, RAM, dan GPU. Bandingkan tren GPU dengan Task Manager dan catat selisih yang terlihat.
  - **2026-12-21** Build 0 warning/error dan uji beban pada instance Sela terisolasi lulus. Median sebelum, saat, sesudah: CPU 21,39 / 86,03 / 12,01 persen dengan 12 worker sementara; RAM 11,96 / 12,33 / 11,97 GiB dengan alokasi 384 MiB; GPU GTX 1060 16,87 / 36,19 / 12,55 persen saat penyalinan tekstur Direct3D singkat. Semua beban dihentikan dan Sela keluar dengan kode 0. Pengguna kemudian membandingkan pembacaan dengan Task Manager secara manual dan mengonfirmasi hasilnya sesuai. Selisih numerik tidak dilaporkan.
  - Langkah berikutnya: Lanjut PERF-13 untuk verifikasi shutdown sampler dari system tray.
- [✅] **PERF-13** Verifikasi Keluar dari tray menghentikan sampler dan melepaskan penghitung serta event.
  - **2026-12-21** Uji WPF menjalankan aksi Keluar dari menu tray saat overlay tersembunyi dan GPU sedang terbaca. Exit code 0. Worker dibatalkan dan tidak menerbitkan snapshot lagi. Handle PDH tertutup, handler PowerModeChanged dilepas, ikon disembunyikan dan menu dibuang. Build 0 warning/error.
  - Langkah berikutnya: Lanjut MEDIA-01 untuk koneksi sesi media Windows. Verifikasi perpindahan iGPU dan GPU diskret pada PERF-08 tetap terbuka.

## Media Player

- [✅] **MEDIA-01** Hubungkan GlobalSystemMediaTransportControlsSessionManager dan tangani kondisi tanpa sesi.
  - **2026-12-21** Sela terhubung ke GlobalSystemMediaTransportControlsSessionManager, mengamati SessionsChanged, dan menunjukkan status koneksi, sesi kosong, sesi tersedia, atau akses gagal pada tab Media. Build 0 warning/error. Uji Windows memverifikasi jumlah sesi yang terdeteksi, sesi hening sementara muncul dan dihapus, tampilan status kosong melalui simulasi, dan shutdown kode 0.
  - Langkah berikutnya: Lanjut MEDIA-02 untuk mengikuti sesi aktif dan memilih sumber.
- [✅] **MEDIA-02** Ikuti sesi aktif dan sediakan pemilih sumber ketika lebih dari satu sesi tersedia.
  - **2026-12-21** Sela mengikuti sesi aktif Windows dalam mode Otomatis. Jika beberapa sesi tersedia, pemilih membedakan sumber dan mempertahankan pilihan manual. Build 0 warning/error. Uji beberapa sesi Windows memverifikasi pilihan otomatis, manual, dan kembali ke Otomatis.
  - Langkah berikutnya: Lanjut MEDIA-03 untuk metadata dan sampul.
- [✅] **MEDIA-03** Tampilkan judul, artis, dan sampul jika tersedia. Perbarui saat sesi, metadata, atau playback berubah.
  - **2026-12-21** Tab Media menampilkan judul, artis, sampul jika tersedia, dan status playback. Metadata dan playback diperbarui lewat event sesi Windows. Build 0 warning/error. Uji playlist hening lulus untuk judul, artis, dekode sampul, perubahan playback, pergantian lagu, dan lagu tanpa sampul.
  - Langkah berikutnya: Lanjut MEDIA-04 untuk kontrol playback.
- [✅] **MEDIA-04** Hubungkan play/pause, sebelumnya, dan berikutnya. Nonaktifkan aksi yang tidak didukung sesi.
  - **2026-12-21** Tombol Putar/Jeda, Sebelumnya, dan Berikutnya memakai kemampuan sesi Windows. Aksi yang tidak didukung dinonaktifkan dan sesi dicek sebelum perintah dikirim. Build 0 warning/error. Uji tombol WPF pada playlist hening berhasil menjeda, memutar kembali, maju dan kembali lagu.
  - Langkah berikutnya: Lanjut MEDIA-05 untuk pembersihan sesi dan pemulihan saat sumber hilang.
- [✅] **MEDIA-05** Lepaskan handler saat sumber berganti atau ditutup. Pulihkan tampilan jika sesi aktif hilang.
  - **2026-12-21** Handler metadata dan playback dilepas saat sesi diganti atau aplikasi keluar. Pembaruan lama ditolak, opsi manual direset saat sumber hilang, dan kontrol kembali ke mode otomatis. Perintah terikat pada sesi aktif dan dibatalkan saat shutdown. Build 0 warning/error. Uji Windows lulus untuk pindah sumber, event sumber lama, kembali ke sumber uji, penutupan sumber, fallback, dan penolakan perintah lama.
  - Langkah berikutnya: Lanjut MEDIA-06 untuk uji integrasi Media.
- [✅] **MEDIA-06** Uji kontrol lewat satu sesi yang mendukungnya, perpindahan antarsumber, sampul kosong, dan penutupan sumber.
  - **2026-12-21** Build 0 warning/error. Uji panel Media yang terlihat di WPF lulus pada playlist Windows hening: play/pause, next/previous, perpindahan sumber, pemutakhiran judul/artis/sampul, sampul kosong, sumber ditutup, fallback, dan perintah ke sumber lama ditolak. Simulasi memverifikasi kontrol nonaktif saat tidak didukung dan pesan tanpa sesi. Ketiga tombol muat pada panel detail. README memuat cara mencoba Media.
  - Langkah berikutnya: Lanjut FOCUS-01 untuk pengaturan fase Pomodoro.

## Pomodoro

- [✅] **FOCUS-01** Buat fase fokus dan istirahat dengan durasi valid yang dapat diubah dan dipulihkan setelah restart.
  - **2026-12-22** Pengaturan menampilkan durasi Fokus dan Istirahat. Keduanya memakai batas bilangan bulat 1 sampai 180 menit yang sama dengan pembacaan JSON. Build 0 warning/error. Uji dialog WPF mengonfirmasi nilai awal 25 dan 5, menolak 0 tanpa menulis file, lalu menyimpan dan membaca ulang 42 dan 7 menit melalui store baru.
  - Langkah berikutnya: Lanjut FOCUS-02 untuk kendali timer.
- [✅] **FOCUS-02** Implementasikan mulai, jeda, lanjut, dan reset. Pertahankan sisa durasi saat jeda.
  - **2026-12-22** Tab Focus menyediakan pilihan fase dan tombol Mulai, Jeda, Lanjut, serta Reset. Timer menyimpan sisa durasi saat dijeda dan pembaruan preferensi berlaku pada fase baru. Build 0 warning/error. Uji clock terkontrol lulus untuk alur kedua fase, sisa durasi saat jeda, lanjut, dan reset.
  - Langkah berikutnya: Lanjut FOCUS-03 untuk penyelesaian fase dan pengingat.
- [✅] **FOCUS-03** Hitung sisa waktu dari tenggat. Tampilkan fase selesai sekali dan tunggu tindakan pengguna untuk memulai fase berikutnya.
  - **2026-12-22** Timer memakai tenggat, menerbitkan satu penyelesaian, dan menyiapkan fase berikutnya tanpa otomatis memulai. Panel Focus menampilkan penyelesaian, dan pengingat tray berjalan selama aplikasi aktif. Build 0 warning/error. Uji clock terkontrol memverifikasi sebelum tenggat, pada batas tenggat, satu penyelesaian, dan mulai manual.
  - Langkah berikutnya: Lanjut FOCUS-04 untuk uji keterlambatan dan resume.
- [✅] **FOCUS-04** Uji keterlambatan UI dan resume setelah tenggat. Pastikan pengingat akhir fase tidak ganda.
  - **2026-12-22** Uji dispatcher WPF terisolasi lulus. Dispatcher tertahan tidak memperpanjang tenggat, lompatan waktu saat dijeda tidak mengurangi sisa waktu, dan simulasi resume melewati tenggat menghasilkan satu pengingat per fase tanpa mulai otomatis. Mesin tidak ditidurkan secara fisik.
  - Langkah berikutnya: Lanjut FOCUS-05 untuk shutdown tray dan pemulihan durasi.
- [✅] **FOCUS-05** Verifikasi keluar dari aplikasi menghentikan timer aktif dan durasi pilihan tetap tersimpan.
  - **2026-12-22** Keluar dari tray menghentikan pengingat dispatcher dan mereset sesi timer. Build 0 warning/error. Uji integrasi panel memverifikasi Mulai, Jeda, Lanjut, Reset, serta shutdown dari tray saat timer aktif dan overlay tersembunyi. Proses baru membaca 42 dan 7 menit dari pengaturan terisolasi dengan timer mulai idle. README memuat cara memakai Pomodoro.
  - Langkah berikutnya: Lanjut tahap To-do List sesuai urutan checklist.

## To-do List

- [✅] **TODO-01** Buat model tugas lokal dengan identitas stabil, judul, status selesai, serta tanggal dan jam opsional.
  - **2026-12-22** Model tugas lokal memakai GUID, judul tervalidasi, status selesai, serta tanggal dan jam opsional. Jam memerlukan tanggal. Uji identitas stabil setelah edit, nilai awal, dan validasi lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut CRUD dan penyimpanan lokal.
- [✅] **TODO-02** Implementasikan tambah, ubah, centang selesai, dan hapus. Verifikasi perubahan bertahan setelah restart.
  - **2026-12-22** Tab Tasks menyediakan tambah, ubah, centang, dan hapus dengan konfirmasi. tasks.json disimpan secara atomik dan perubahan antarproses dikunci. Uji store terisolasi lulus untuk CRUD, pembacaan ulang, perubahan dari instance lama, serta proteksi file rusak. Build 0 warning/error.
  - Langkah berikutnya: Lanjut tampilan Hari Ini.
- [✅] **TODO-03** Tampilkan Hari Ini. Urutkan tugas terjadwal berdasarkan jam dan pertahankan visibilitas tugas tanpa jam pada tanggalnya.
  - **2026-12-22** Tasks membuka tampilan Hari Ini dan menyediakan Semua. Urutan berdasarkan tanggal dan jam. Tugas tanpa jam tetap terlihat pada tanggalnya, dan tugas tanpa tanggal tersedia di Semua. Build 0 warning/error. Uji filter hari, urutan, dan tugas tanpa tanggal/jam lulus.
  - Langkah berikutnya: Lanjut pengingat jatuh tempo.
- [✅] **TODO-04** Jadwalkan pengingat satu kali untuk tugas aktif dengan tanggal dan jam. Batalkan atau sesuaikan saat tugas selesai, dihapus, atau dijadwalkan ulang.
  - **2026-12-22** Pengingat tray berjalan selama Sela aktif dan hanya memproses tugas belum selesai dengan tanggal serta jam. Tugas batal ketika diselesaikan atau dihapus, dan perubahan jadwal dihormati. Uji tenggat, pemindaian ulang, dan jadwal ulang lulus. Build 0 warning/error. Status terkirim pada tahap ini masih di memori.
  - Langkah berikutnya: Lanjut persistensi pengingat.
- [✅] **TODO-05** Simpan status pengingat. Uji restart dan sleep/resume tanpa pengingat ganda.
  - **2026-12-22** Status pengingat diklaim secara atomik sebelum notifikasi agar restart dan instance kedua tidak mengulanginya. Ubah judul mempertahankan status, ubah jadwal membuat pengingat baru, dan v1 lama tetap terbaca. Uji lompatan waktu saat resume, pembukaan ulang store, dua instance, dan jadwal ulang lulus. Build 0 warning/error. Sleep fisik belum diuji.
  - Langkah berikutnya: Lanjut uji integrasi hari berganti dan beberapa jatuh tempo.
- [✅] **TODO-06** Uji tugas tanpa jam, perubahan hari, dan beberapa tugas yang jatuh tempo berdekatan.
  - **2026-12-22** Uji integrasi WPF terisolasi memverifikasi Hari Ini, Semua, dan tugas tanpa jam/tanggal. Simulasi lewat tengah malam memverifikasi tampilan hari berikutnya serta dua tugas berdekatan diproses dalam satu batch tanpa notifikasi ulang pada pemindaian dan store baru. Build 0 warning/error. Uji regresi Pomodoro lulus setelah ekstraksi penulis JSON. Tampilan banner Windows dan sleep fisik belum diuji.
  - Langkah berikutnya: Lanjut modul Shelf.

## Shelf

- [✅] **SHELF-01** Terima satu atau beberapa file dari Explorer melalui drag-and-drop dan tampilkan daftar referensi path.
  - **2026-12-22** Tab Shelf menerima FileDrop satu atau beberapa file dan menampilkan path. Data lain, folder, dan file yang tidak dapat diakses ditolak. Referensi duplikat diabaikan tanpa menyalin atau memindahkan file. Uji model multi-file dan validasi lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut persistensi referensi.
- [✅] **SHELF-02** Simpan referensi secara lokal dan pulihkan daftar setelah restart.
  - **2026-12-22** Shelf memuat dan menyimpan daftar path di shelf.json lokal melalui penyimpanan JSON atomik. Uji pemulihan lewat store baru, perubahan lintas instance, dan proteksi file rusak lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut status path hilang.
- [✅] **SHELF-03** Tampilkan status saat path hilang atau dipindahkan. Pastikan item lain tetap bisa dipakai.
  - **2026-12-22** Shelf memberi status Tidak ditemukan pada path yang tidak dapat diakses dan memeriksa ulang di latar belakang saat tab terlihat. Path dipertahankan dan item lain tetap tersedia. Uji file dipindah, file lain tidak terdampak, dan path asal dipulihkan lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut drag-out dengan efek salin.
- [✅] **SHELF-04** Implementasikan drag-out ke Explorer dengan menawarkan efek salin.
  - **2026-12-22** Shelf mengirim FileDrop ketika item diseret melewati ambang gerak Windows. Hanya efek Copy ditawarkan, dan path yang hilang tidak dapat diseret. Uji payload FileDrop, path hilang, dan file asal tidak berubah lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut penghapusan referensi.
- [✅] **SHELF-05** Implementasikan hapus entri dan verifikasi file asal tetap ada.
  - **2026-12-22** Tombol Hapus referensi menghapus entri terpilih dari shelf.json. Path tersedia dan path hilang dapat dihapus. Uji baca ulang daftar dan pemeriksaan isi file asal membuktikan file tidak berubah. Build 0 warning/error.
  - Langkah berikutnya: Lanjut uji integrasi drop, salin, dan pembatalan.
- [✅] **SHELF-06** Uji drop beberapa file, drag-out, path hilang, serta pembatalan drag.
  - **2026-12-22** Uji integrasi WPF memakai drag-and-drop Windows antara dua jendela uji. Dua file diterima, drag-out hanya menawarkan Copy dan menghasilkan salinan dengan isi sama, Escape membatalkan tanpa salinan tambahan, status hilang berubah saat file dipindah, dan tombol hapus hanya menghilangkan referensi. File sumber tetap ada. Explorer tidak dipakai langsung sebagai jendela tujuan uji. README memuat cara menggunakan Shelf.
  - Langkah berikutnya: Lanjut modul Prayer.

## Prayer

- [✅] **PRAYER-01** Pilih pustaka perhitungan lokal dan catat sumber metode serta data kota yang benar-benar digunakan.
  - **2026-12-22** Adhan 0.9.0 menghitung waktu salat secara lokal. Katalog mendokumentasikan tiga kota GeoNames, metode Kemenag dan MWL, serta Asar Syafii. Uji tanggal 22 Desember memverifikasi lima waktu berurutan pada hari kota yang benar untuk semua kombinasi. Build 0 warning/error.
  - Langkah berikutnya: Lanjut pengaturan kota dan metode.
- [✅] **PRAYER-02** Siapkan daftar awal kota Indonesia. Simpan pilihan kota, koordinat, zona waktu kota, dan metode perhitungan.
  - **2026-12-22** Pengaturan menyediakan Jakarta, Makassar, dan Jayapura serta dua metode. Penyimpanan settings.json v1 menyertakan ID, koordinat, zona Windows, serta metode. Uji round-trip Makassar dan MWL dengan zona UTC+8 lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut panel jadwal dan hitung mundur.
- [✅] **PRAYER-03** Tampilkan Subuh, Zuhur, Asar, Magrib, dan Isya, serta salat berikutnya dan hitung mundur.
  - **2026-12-22** Tab Prayer menampilkan kelima waktu berdasarkan zona kota, salat berikutnya, dan hitung mundur. Jika kota belum dipilih, panel memberikan petunjuk Pengaturan. Uji jadwal, waktu berikutnya, sisa waktu positif, dan kondisi kosong lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut cache hari kota dan penghitungan ulang.
- [✅] **PRAYER-04** Hitung ulang saat tanggal di kota pilihan berubah atau ketika kota maupun metode diganti.
  - **2026-12-22** Jadwal harian di-cache berdasarkan kota, metode, dan tanggal setempat. Hitung mundur diperbarui tanpa menghitung ulang jadwal setiap tick. Uji pemakaian cache serta invalidasi saat kota, metode, dan tanggal kota berubah lulus. Build 0 warning/error.
  - Langkah berikutnya: Lanjut pengingat salat opsional.
- [✅] **PRAYER-05** Tambahkan pengaturan pengingat dan cegah pengingat yang sama muncul dua kali setelah sleep/resume.
  - **2026-12-22** Pengingat opsional di Pengaturan hanya aktif dengan kota dan metode valid. Waktu yang terlewat dapat diingatkan hingga 15 menit setelah jadwal. Klaim disimpan atomik per kota, tanggal, dan salat. Uji jendela pengingat, simulasi resume, pembukaan ulang ledger tanpa duplikat, dan hari berikutnya lulus. Build 0 warning/error. Sleep fisik belum diuji.
  - Langkah berikutnya: Lanjut uji Isya ke Subuh serta zona kota yang berbeda.
- [✅] **PRAYER-06** Uji pergantian Isya ke Subuh berikutnya dan zona waktu kota yang berbeda dari zona waktu PC.
  - **2026-12-22** Uji jadwal Jayapura melewati Isya dan tengah malam memastikan Subuh berikutnya tetap sama sambil hitung mundur berkurang. Zona kota WIT berganti hari ketika WIB masih tanggal sebelumnya. Panel WPF menampilkan lima baris, tanggal kota, dan Subuh berikutnya. Uji tanpa mengubah zona sistem.
  - Langkah berikutnya: Lanjut pembandingan dengan jadwal rujukan.
- [✅] **PRAYER-07** Bandingkan hasil dengan jadwal rujukan untuk kota, tanggal, zona waktu, dan metode yang sama. Catat sumber dan hasil sebelum rilis.
  - **2026-12-22** Dibandingkan 60 waktu AlAdhan dengan koordinat, zona, metode, dan tanggal yang sama: tiga kota, dua tanggal, dua metode, dan lima salat. 55 waktu identik, lima lebih lambat satu menit, dan seluruhnya memenuhi toleransi dua menit. Selisih dirinci di rancangan. Startup dan shutdown Sela lulus. README memuat cara mencoba Prayer.
  - Langkah berikutnya: Lanjut pengujian integrasi MVP.

## Integrasi dan penerimaan MVP

- [✅] **QA-01** Verifikasi keenam halaman dapat dibuka dari overlay dan Performance tetap menjadi halaman awal.
  - **2026-12-23** Uji WPF membuka overlay dari ringkasan, memverifikasi Performance terpilih pertama, lalu menavigasi keenam tab dan memastikan konten masing-masing terlihat serta memiliki ukuran aktual. Build 0 warning/error dan shutdown normal.
  - Langkah berikutnya: Lanjut uji pengingat bersamaan.
- [✅] **QA-02** Uji Pomodoro, tugas, dan salat yang jatuh tempo berdekatan. Pastikan pengingat aktif di tray dan statusnya tidak saling menimpa.
  - **2026-12-23** Ditemukan tiga pengingat memakai satu ikon yang sebelumnya menampilkan banner langsung. Antrean FIFO menunggu penutupan banner dengan fallback 30 detik. Uji ketiga layanan di dispatcher pada tenggat sama menghasilkan tiga status independen, satu pengiriman tray pada satu waktu, urutan terjaga, dan tanpa duplikat. Tampilan banner aktual tidak diamati.
  - Langkah berikutnya: Lanjut isolasi kegagalan integrasi Windows.
- [✅] **QA-03** Uji kegagalan satu integrasi Windows saat fitur lain sedang digunakan.
  - **2026-12-23** Uji aplikasi nyata dengan pembatasan sandbox membuat integrasi sesi media Windows berstatus Unavailable. Tab Media menampilkan status tidak tersedia, sementara angka RAM tetap diperbarui dan Pomodoro tetap berjalan. Shutdown normal.
  - Langkah berikutnya: Lanjut uji persistensi dan riwayat setelah restart.
- [✅] **QA-04** Verifikasi data persisten pulih setelah restart dan riwayat performa mulai ulang sesuai rancangan.
  - **2026-12-23** Dua proses WPF terpisah memakai direktori data terisolasi. Proses baru memulihkan pengaturan overlay/Pomodoro/Prayer, tugas yang dicentang, serta referensi Shelf. Pomodoro mulai idle dan riwayat performa hanya memuat sampel baru. Build 0 warning/error.
  - Langkah berikutnya: Lanjut verifikasi build dan lingkungan Windows.
- [✅] **QA-05** Jalankan build dan uji manual pada Windows 10 dan 11 x64 sejauh lingkungan tersedia. Catat lingkungan yang belum tersedia.
  - **2026-12-23** Windows 11 Professional 26H2 build 26300.10251, SDK 10.0.405. Build Debug dan Release lulus 0 warning/error. Header PE mengonfirmasi executable Release x64, jendela dibuka sebagai pengguna biasa dan keluar kode 0. Uji navigasi WPF lulus pada host ini. Lingkungan Windows 10 x64 tidak tersedia dan tetap perlu diuji sebelum penerimaan lintas versi.
  - Langkah berikutnya: Lanjut konfigurasi monitor dan sleep/resume.
- [ ] 🚧 **QA-06** Periksa DPI campuran, perubahan area kerja, monitor dicabut, sleep/resume, dan shutdown dari tray.
  - **2026-12-23** Uji WPF aplikasi nyata lulus dengan notifikasi area kerja, DPI, dan resume disimulasikan. ID monitor yang hilang memicu fallback; preferensi tersimpan tetap utuh. Overlay yang disembunyikan tetap tersembunyi. Keluar dari tray menghentikan worker dan menghasilkan kode 0. Satu monitor aktif terdeteksi.
  - Langkah berikutnya: DPI campuran, cabut-pasang monitor, perubahan area kerja nyata dan sleep/resume fisik belum diverifikasi.
- [✅] **QA-07** Tinjau perubahan terhadap rancangan. Catat bukti tiap item selesai dan pekerjaan yang masih terbuka sebelum menandai MVP selesai.
  - **2026-12-23** Audit mencocokkan implementasi enam modul, bukti selesai terverifikasi oleh generator laporan, dan mendokumentasikan celah tersisa. MVP belum diterima lintas lingkungan karena QA-06 fisik dan PERF-08 dua GPU masih terbuka. Windows 10 x64, Explorer sebagai target langsung, dan tampilan banner OS belum diuji.
  - Langkah berikutnya: Tuntaskan verifikasi hardware dan Windows 10 sebelum penerimaan lintas lingkungan.
