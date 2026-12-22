# Sela

Sela adalah aplikasi desktop Windows dalam bentuk panel notch untuk memantau performa PC dan mengakses tools yang dapat membantu produktivitas dan aktivitas harian. Panel menampilkan penggunaan CPU, GPU, dan RAM, lalu dapat mengembang untuk memperlihatkan grafik dan halaman fitur.

Keenam modul MVP sudah tersedia. Pengujian integrasi lulus untuk skenario yang tersedia di Windows 11 x64. [Lihat verifikasi yang masih terbuka](sela-mvp.md#status-verifikasi-mvp).

## Lingkup MVP

| Fitur | Kemampuan |
| --- | --- |
| Performance | Penggunaan CPU, GPU terpilih, dan RAM, dengan grafik 60 detik. |
| Media | Kontrol sesi media Windows dan pemilihan sumber aktif. |
| Pomodoro | Sesi fokus dan istirahat dengan pengingat akhir fase. |
| Shelf | Simpan referensi file dengan drag-and-drop dan seret kembali ke Explorer. |
| To-do List | Tugas lokal dengan tanggal, jam, dan pengingat. |
| Prayer | Jadwal salat berdasarkan kota, hitung mundur, dan pengingat. |

Target pengembangan adalah Windows 10 dan 11 64-bit dengan C# dan WPF.

## Build awal

Di Windows x64 dengan .NET 10 SDK, jalankan `dotnet build Sela.sln` dari root repositori.

## Mencoba Media

Jalankan `dotnet run --project src/Sela.App/Sela.App.csproj`, lalu putar audio atau video di pemutar yang muncul di kontrol media Windows. Buka overlay Sela dan pilih tab **Media**. Gunakan **Otomatis** untuk mengikuti sesi aktif Windows atau pilih sumber ketika beberapa sesi tersedia. Tombol Putar/Jeda, Sebelumnya, dan Berikutnya mengikuti kemampuan pemutar. Jika pemutar pilihan ditutup, Sela kembali mengikuti Windows.

## Mencoba Pomodoro

Buka tab **Focus**, pilih Fokus atau Istirahat, lalu klik **Mulai**. Gunakan **Jeda**, **Lanjut**, atau **Reset** sesuai kebutuhan. Setelah fase selesai, Sela memberi pengingat melalui system tray. Fase berikutnya menunggu kamu menekan **Mulai**.

Ubah durasi di **Pengaturan → Pomodoro**. Durasi tersimpan setelah aplikasi ditutup. Timer aktif berhenti saat memilih **Keluar** dari tray.

## Mencoba To-do List

Buka **Tasks** untuk melihat **Hari Ini**, lalu pilih **Semua** untuk melihat tugas di tanggal lain dan tugas tanpa tanggal. Pilih **Tambah** atau **Ubah** untuk mengatur judul, tanggal opsional (YYYY-MM-DD), dan jam opsional (HH:mm). Centang tugas untuk menandainya selesai.

Tugas aktif dengan tanggal dan jam dapat memicu pengingat melalui system tray saat Sela berjalan. Tugas yang jatuh tempo pada pemeriksaan yang sama dirangkum dalam satu notifikasi. Data disimpan lokal di folder data Sela sebagai tasks.json.

## Mencoba Shelf

Buka tab **Shelf** dan klik **Sematkan** agar panel tetap terbuka saat bekerja di Explorer. Seret satu atau beberapa file ke daftar. Untuk menyalin file ke folder lain, seret entri Shelf ke folder tujuan. Tekan **Esc** saat menyeret untuk membatalkan.

**Hapus referensi** hanya menghapus entri dari Shelf. Jika file pindah atau hilang, Shelf menandai path lamanya sebagai **Tidak ditemukan**.

## Mencoba Prayer

Buka **Pengaturan → Prayer**, pilih Jakarta, Makassar, atau Jayapura, lalu pilih metode dan simpan. Tab **Prayer** menampilkan lima waktu salat dalam zona kota, salat berikutnya, dan hitung mundur. Jadwal dihitung di PC tanpa koneksi internet saat aplikasi berjalan.

Centang **Ingatkan saat waktu salat** jika ingin notifikasi selama Sela aktif. Jika Windows kembali aktif setelah waktu salat, Sela masih dapat mengingatkan selama 15 menit setelah jadwal. [Rancangan dan hasil pembandingan jadwal](sela-mvp.md#pembandingan-jadwal-prayer)

## Dokumentasi

- [Rancangan MVP](sela-mvp.md) memuat arsitektur, struktur folder, dan batas lingkup.
- [Checklist pengembangan](sela-development-todo.md) memuat urutan pengerjaan, status, dan bukti verifikasi.
- [Panduan kontribusi](CONTRIBUTING.md) memuat alur kerja Git dan aturan pembaruan dokumen.
- [Hasil pengembangan](sela-development-result.md) merangkum status dan bukti dari checklist.
