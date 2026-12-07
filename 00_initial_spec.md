# 00 Initial Spec: Prompt Awal dan GDD Mini

- **Tanggal dan waktu:** 20 Oktober 2026, 07.44
- **Alat:** Copilot (model: [isi nama model dari riwayat chat])
- **Lampiran yang dikirim bersama prompt:** file GDD mini `.md` (salinan utuh di bawah)

## Prompt awal (salinan apa adanya)

> Halo coba kamu pahami dan baca Game design ini terlebih dahulu, dan setelah itu kamu bantu buatkan game untuk prototipe nya , hanya butuh 1 level sederhana sajan, Game dengan 2d , character berupa dialog dan mechanic refrencenya seperti Clash of Clans , tidak ada mengendalikan karakter , hanya mengatur dan menanam. ( juga melampirkan file.md yg berisi gdd nya

## GDD mini (salinan apa adanya)

```markdown
# Mini Game Design Document: Harvest of Yesterday

## 1. Executive Summary

- **Genre:** Farming Simulation × Psychological Horror
- **Target Audiens:** Pemain yang menyukai Stardew Valley, Dredge, The Exit 8, serta game psychological horror yang berfokus pada eksplorasi, misteri, dan atmosfer tanpa gore.
- **High Concept:** Seorang petani tinggal di desa terpencil dan terjebak dalam siklus satu hari yang terus berulang, sehingga ia harus bertani, mengamati anomali, dan memanipulasi waktu untuk mengungkap misteri yang tersembunyi di balik perubahan desa.
- **Unique Selling Point (USP):** Sistem **Time Loop Farming**, di mana tindakan pemain pada satu siklus waktu dapat mengubah kondisi tanaman, lingkungan, NPC, dan kejadian pada siklus berikutnya.

## 2. Gameplay & Mechanics

- **Core Loop:** Eksplorasi hari berjalan → Kelola dan tanam tanaman → Temukan kejadian/anomali → Manipulasi waktu → Ubah tindakan sebelumnya → Amati perubahan pada siklus berikutnya → Kumpulkan petunjuk → Ungkap misteri.
- **Player Verbs Utama:** Explore, Farm, Plant, Harvest, Observe, Investigate, Interact, Rewind, Reset.

- **Rincian Mekanik:**
  - **Manipulasi Siklus Waktu:** Player dapat mengulang satu hari untuk mengubah tindakan tertentu dan melihat dampaknya pada siklus berikutnya.
  - **Anomali Lingkungan:** Perubahan lingkungan, tanaman, objek, dan perilaku NPC dapat muncul secara berbeda pada setiap siklus dan menjadi petunjuk bagi player.
  - **Farming:** Player mengelola lahan, menanam, merawat, dan memanen tanaman sebagai aktivitas utama selama siklus berlangsung.
  - **NPC Memory:** NPC tertentu dapat mengingat kejadian dari siklus sebelumnya dan memberikan petunjuk kepada player untuk memahami pola misteri.

- **Win / Lose Condition:**
  - **Win Condition:** Player berhasil menemukan pola utama di balik siklus waktu dan mengungkap penyebab terjadinya anomali.
  - **Lose Condition:** Player gagal menyelesaikan tujuan sebelum siklus berakhir, sehingga waktu akan kembali ke awal hari dan player harus mengulangi siklus.

## 3. World & Entities

- **Latar Belakang Cerita:** Player menjadi seorang petani yang tinggal di sebuah desa terpencil yang awalnya terlihat damai, tetapi menemukan bahwa setiap hari terus berulang dan berbagai kejadian di desa berubah sedikit demi sedikit. Semakin sering waktu diulang, semakin banyak anomali muncul dan mengungkap rahasia desa.

- **Profil Entitas & Karakter:**

  ### Mira
  - **Peran:** NPC Pendamping / Penjaga Kebun
  - **Stat Utama:** Pengetahuan Waktu (Tinggi), Kepercayaan (50)
  - **Kemampuan Khusus:** Mengingat kejadian dari siklus waktu sebelumnya dan memberikan petunjuk tentang perubahan lingkungan atau anomali.

  ### The Forgotten Harvester
  - **Peran:** Musuh Utama / Boss Area
  - **Stat Utama:** Manipulasi Waktu (Sangat Tinggi), Kesadaran (Sangat Tinggi)
  - **Kemampuan Khusus:** Mengulang kejadian tertentu dalam satu siklus waktu dan mengubah kondisi area untuk mengganggu pola aktivitas player.

## 4. Technical Scope & Engine Recommendation

- **Platform Utama:** PC (Steam)
- **Rekomendasi Game Engine (Godot 4 / Unity):** **Unity** direkomendasikan karena memiliki ekosistem yang matang untuk pengembangan game PC 3D, sistem AI, animasi, audio, serta interaksi lingkungan. Unity juga mendukung pengembangan sistem **Time Loop** dengan fleksibel dan cocok untuk tim yang menggunakan bahasa pemrograman C#.
```
