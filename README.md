# Sela

Sela adalah aplikasi desktop Windows dalam bentuk panel notch untuk memantau performa PC dan mengakses tools yang dapat membantu produktivitas dan aktivitas harian. Panel menampilkan penggunaan CPU, GPU, dan RAM, lalu dapat mengembang untuk memperlihatkan grafik dan halaman fitur.

## Lingkup MVP

| Fitur | Rencana |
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

## Dokumentasi

- [Rancangan MVP](sela-mvp.md) memuat arsitektur, struktur folder, dan batas lingkup.
- [Checklist pengembangan](sela-development-todo.md) memuat urutan pengerjaan, status, dan bukti verifikasi.
- [Panduan kontribusi](CONTRIBUTING.md) memuat alur kerja Git dan aturan pembaruan dokumen.
- [Hasil pengembangan](sela-development-result.md) merangkum status dan bukti dari checklist.
