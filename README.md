# Sela

Sela adalah rancangan aplikasi desktop Windows dengan panel ringkas untuk memantau performa PC dan mengakses alat harian. Panel menampilkan penggunaan CPU, GPU, dan RAM, lalu mengembang untuk memperlihatkan grafik dan halaman fitur.

**Status proyek:** tahap penyiapan fondasi MVP. Solution dan proyek WPF dasar sudah bisa dibangun. Overlay, fitur MVP, dan installer belum tersedia.

## Lingkup MVP

| Fitur | Rencana |
| --- | --- |
| Performance | Penggunaan CPU, GPU terpilih, dan RAM, dengan grafik 60 detik. |
| Media | Kontrol sesi media Windows dan pemilihan sumber aktif. |
| Pomodoro | Sesi fokus dan istirahat dengan pengingat akhir fase. |
| Shelf | Simpan referensi file dengan drag-and-drop dan seret kembali ke Explorer. |
| To-do List | Tugas lokal dengan tanggal, jam, dan pengingat. |
| Prayer | Jadwal salat berdasarkan kota, hitung mundur, dan pengingat. |

Target pengembangan adalah Windows 10 dan 11 64-bit dengan C# dan WPF. Overlay, system tray, dan monitor performa dikerjakan terlebih dahulu. Fitur berikutnya mengikuti urutan dan kriteria penerimaan di checklist.

## Build awal

Di Windows x64 dengan .NET 10 SDK, jalankan `dotnet build Sela.sln` dari root repositori.

## Dokumentasi

- [Rancangan MVP](sela-mvp.md) memuat arsitektur, struktur folder, dan batas lingkup.
- [Checklist pengembangan](sela-development-todo.md) memuat urutan pengerjaan, status, dan bukti verifikasi.
- [Panduan kontribusi](CONTRIBUTING.md) memuat alur kerja Git dan aturan pembaruan dokumen.
- [Hasil pengembangan](sela-development-result.md) merangkum status dan bukti dari checklist.
