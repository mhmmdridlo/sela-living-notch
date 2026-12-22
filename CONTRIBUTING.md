# Panduan kontribusi Sela

## Sebelum mengerjakan perubahan

1. Baca [rancangan MVP](sela-mvp.md) dan [checklist pengembangan](sela-development-todo.md). Periksa branch aktif dan perubahan yang sudah ada.
2. Di Sourcetree, tarik perubahan terbaru untuk branch yang akan dipakai. Kerjakan perubahan terkait dalam satu branch dan commit yang mudah ditinjau.
3. Pilih item checklist yang dependensinya siap. Tandai dengan `- [ ] 🚧` ketika pekerjaan benar-benar dimulai. Catat keputusan yang mengubah lingkup di rancangan setelah disepakati.

## Commit dan verifikasi

1. Tinjau diff di File Status. Stage hanya file terkait. Kredensial, pengaturan pribadi, dan keluaran build tetap di luar commit.
2. Jalankan pemeriksaan yang sesuai. Untuk dokumentasi, periksa tautan lokal, konsistensi nama, dan status proyek. Untuk fitur, catat hasil build serta pengujian perilaku yang relevan.
3. Ubah status menjadi `- [✅]` setelah kriteria terpenuhi dan bukti dicatat. Pertahankan `- [ ]` untuk pekerjaan yang belum dimulai.
4. Gunakan pesan commit yang menjelaskan perubahan, misalnya `docs: clarify GPU acceptance criteria`. Push branch melalui Sourcetree ketika perubahan siap dibagikan.

Jika memakai AI, berikan dokumen rancangan dan checklist sebagai konteks. Status implementasi harus didukung isi repositori dan hasil verifikasi. Catat bagian yang belum dapat diverifikasi.

## Sinkronisasi laporan hasil

Checklist dan log progres adalah sumber laporan. Tambahkan baris log bertanggal untuk ID yang selesai. Jika ID punya beberapa baris, laporan memakai baris terakhir. Segarkan laporan sesudah mengubah checklist.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Sync-DevelopmentResult.ps1
```

Aktifkan hook sekali pada setiap clone melalui Terminal Sourcetree.

```powershell
git config --local core.hooksPath .githooks
```

Hook membuat ulang dan men-stage laporan saat checklist, laporan, atau generator disertakan dalam commit. Stage perubahan terkait sepenuhnya agar laporan mencerminkan isi commit. Gunakan argumen `-Check` setelah perintah generator untuk memeriksa sinkronisasi tanpa menulis file.

Untuk modul Media dan Pomodoro, buat satu commit lokal per tahap checklist yang sudah diverifikasi. Sertakan ID tahap, ringkasan hasil, dan pengujian pada pesan atau isi commit. Pemilik repositori melakukan push lewat Sourcetree.
