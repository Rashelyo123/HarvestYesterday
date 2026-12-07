# BASELINE: Harvest of Yesterday

Workshop Kecerdasan Buatan Generatif untuk Game, Teknologi Game PENS
Mahasiswa: Rashelyo Syawalian (NRP 5223600068), kelas 11-GT-C

## Catatan transparansi

Dokumen ini **disusun secara retrospektif pada 6 Desember 2026**. Baseline **tidak dikunci secara formal** (tidak ada commit Git atau submisi LMS) sebelum interaksi pertama dengan AI.

Isi dokumen ini diturunkan dari dua sumber yang sudah ada sebelum game dibuat:

1. GDD mini `.md` yang dilampirkan ke AI (salinan utuh di `docs/prompts/00_initial_spec.md`).
2. Prompt awal ke AI (Copilot) pada **20 Oktober 2026 pukul 07.44** (bukti: screenshot dan/atau ekspor riwayat chat, terlampir di laporan).

Daftar fitur dan kriteria selesai yang terukur di bawah ditulis ulang pada 6 Desember 2026 agar dapat dibandingkan dengan hasil akhir di Bab 3. Pembatasan cakupan (1 level, 2D, tanpa kontrol karakter) berasal dari prompt awal.

## 1. Konsep inti dan genre

- **Genre:** Farming Simulation x Psychological Horror (2D, puzzle time loop).
- **Referensi mekanik:** Clash of Clans (tanam, tunggu, panen). Pemain **tidak mengendalikan karakter**, hanya mengatur dan menanam.
- **Karakter:** disajikan lewat **dialog** (NPC Mira).
- **Core loop:** tanam tanaman, tunggu tumbuh, panen, amati anomali, reset waktu, ulangi dengan pengetahuan baru.
- **Tujuan pemain:** menemukan pola di balik siklus waktu dan mengungkap anomali.
- **Menang:** pemain menyelesaikan semua quest sekaligus mengidentifikasi anomali.
- **Kalah:** pemain gagal menyelesaikan tujuan sebelum siklus berakhir, sehingga waktu kembali ke awal hari dan siklus diulang (tidak ada game over permanen).

## 2. Batasan teknis

- **Engine:** Unity 2022.3.44f1
- **Platform target prototipe:** WebGL (GDD asli menyebut PC/Steam).
- **Ruang lingkup aset AI:** kode, background, karakter, audio, dan UI; semua digenerate dengan AI.
- **Cakupan prototipe:** 1 level sederhana.

## 3. Fitur target (MVP)

| ID | Nama Fitur | Prioritas | Kriteria Selesai (Terukur) |
|----|------------|-----------|----------------------------|
| F1 | Siklus Waktu (Time Loop) | Must | Siklus memiliki timer yang dapat diatur di Inspector. Saat waktu habis atau pemain memilih mengulang, semua petak kembali kosong, penghitung loop bertambah 1, dan timer mulai dari awal. |
| F2 | Farming ala Clash of Clans (Tanam, Tunggu, Panen) | Must | Tanpa kontrol gerak karakter. Klik petak kosong menanam; tanaman berubah Kosong, Menanam, Tumbuh, Siap berdasarkan timer; klik tanaman siap memanen dan menambah hitungan panen. |
| F3 | Dialog Karakter (Mira) | Must | Kotak dialog menampilkan teks Mira dan dapat dilanjutkan dengan tombol. Minimal 4 baris dialog berbeda dan terbaca tanpa terpotong. |
| F4 | Anomali Lingkungan dan Observasi | Must | Tombol observasi hanya aktif setelah reset pertama. Saat ditekan, anomali ditandai dan dialog berubah. Sebelum reset, tombol tidak aktif. |
| F5 | Quest dan Kondisi Menang/Kalah | Must | Panel tujuan menampilkan quest dan statusnya. Layar kemenangan muncul hanya jika semua quest selesai dan anomali teridentifikasi. Waktu habis mengulang siklus (bukan game over). Tersedia tombol Retry. |
| F6 | UI dan Aset Visual/Audio Hasil AI | Should | Background, potret karakter, UI, dan audio digenerate AI dan tampil/terdengar tanpa error pada build WebGL. |
| F7 | Memori NPC (Mira Merespons Siklus) | Should | Dialog Mira berbeda antara siklus pertama dan setelah reset. |

## 4. Di luar cakupan prototipe (dari GDD)

- Eksplorasi hari berjalan (tidak ada kontrol karakter).
- Boss area "The Forgotten Harvester".
- Rewind waktu yang granular.
- Rilis PC/Steam dan visual 3D.
- Lebih dari 1 level.

## 5. Bukti pendukung

| Artefak | Keterangan |
|---------|------------|
| `docs/prompts/00_initial_spec.md` | Prompt awal dan GDD mini, salinan utuh |
| Screenshot / ekspor chat Copilot | Prompt awal, 20 Oktober 2026 pukul 07.44 |
| Commit `BASELINE.md` | Dibuat retrospektif, tanggal commit sesuai riwayat Git |
