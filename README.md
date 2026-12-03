# Frog2D

Unity ve C# ile geliştirdiğim 2D pixel-art platform oyunu.

<img width="1919" height="833" alt="oyun görüntüsü" src="https://github.com/user-attachments/assets/d4cdcffb-4b64-4f6e-805b-c384b363ffa2" />

## Oyun Hakkında
Kurbağa karakteriyle tuzaklarla dolu bölümlerde zıplayarak ilerliyor, düşmanların kafasına basarak onları yeniyor ve meyve topluyorsun. Her bölüm; bitirme, tüm meyveleri toplama ve süre hedefini tutturma üzerinden 3 yıldızla değerlendiriliyor. Bölümlerin sonunda seni bir boss savaşı bekliyor.

## Özellikler
- Gelişmiş karakter kontrolü: çift zıplama, duvara tutunma ve duvardan zıplama, Coyote Time, Jump Buffer
- Zemin tipleri: buz (kaygan), çamur (yavaş), kum (az zıplama). Her biri kendi toz efektiyle
- Düşmanlar: 10'dan fazla düşman tipi, kafaya basma (stomp) mekaniği ve art arda ezmelerde kombo puan çarpanı (x2, x4, x8...)
- Boss savaşı: öfke moduna giren, can barlı Skull boss ve kapıları kapanan arena
- Tuzaklar: testere, ateş, dikenler, düşen platformlar, Rock Head, Spike Head, dikenli top, fan, trambolin
- Kırılabilir kutular ve bloklar: 1-2-3 vuruş dayanıklılık, içinden fırlayan meyveler
- Checkpoint ve yeniden doğma sistemi
- 3 yıldız sistemi ve bölüm seçim ekranı: kilitli bölümler, önceki bölüm bitince açılır
- Kayıt sistemi: JSON ile en iyi skor, süre ve yıldızların kaydı
- Arayüz: HUD (puan, meyve, süre), duraklatma menüsü, bölüm sonu ekranı, uçan puan yazıları, kombo göstergesi
- Görsel efektler: Cinemachine kamera takibi, ekran sarsıntısı, partikül efektleri, sahne geçişleri

## Kullanılan Teknolojiler
- Unity 6 (6000.3.10f1), Universal Render Pipeline (2D)
- C#
- Cinemachine, TextMeshPro, Tilemap, Input System

## Kontroller
- A / D veya ← / →: Hareket
- Space: Zıplama (havada tekrar basınca çift zıplama)
- Esc: Duraklatma menüsü

## Durum
Geliştirme aşamasında. Planlananlar: mobil dokunmatik kontroller, ses ve müzik, oynanabilir karakter seçimi ve Google Play yayını.

## Kaynaklar
- Görseller: Pixel Adventure 1 ve Pixel Adventure 2 – Pixel Frog
- Yazı tipi: Pixelify Sans (SIL Open Font License)
- Yıldız ve kilit ikonları: yapay zeka ile üretilip düzenlendi
