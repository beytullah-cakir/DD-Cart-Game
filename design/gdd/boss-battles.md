# Boss savaşları

8 boss, sabit sıra. Durum (29 Ara 2026): kurallar oyunda çalışıyor. Denge 30 Ara 2026'da simülasyonla ayarlandı, **insanla denenmedi**. Sayıların kaynağı `Assets/Data/*.asset`, kuralların kaynağı `Assets/Scripts/Battle.cs`.

## 1. Overview

Oyuncu 8 boss'u sırayla yener. Her boss'un 3 hamlesi ve kendine özgü bir kuralı vardır (Taş Golem öğreticidir, kuralı yoktur). Zorluk sırayla artacak şekilde tasarlandı. Son boss yenilince oyun biter. Kaybeden oyuncu ilk boss'a döner.

## 2. Player Fantasy

Oyuncu her masada başka bir ev sahibinin oyununu çözer. "Kaç vurdu" değil, "bu düşman neyi önemsiyor" diye düşünür.

## 3. Detailed Rules

**Ortak kurallar**

- Boss hamlesini ve hedefini tur başında gizlice seçer. "Bir kart", yaşayan rastgele bir karttır.
- Seçilen hamle o an mümkün değilse boss, listesindeki ilk mümkün hamleyi yapar. Aşağıdaki listelerde ilk sıra budur.
- Kalkan tüm vuruşları azaltır ve harcanır. Bir turda birden çok vuruş gelirse kalan kalkan sonrakine geçer.
- Her savaş sıfır beklemeyle başlar. Hasar sonraki boss'a taşınır, boss yenilince kartlar %30 toparlanır (`design/gdd/run-rewards.md`).

### 1. Taş Golem, 140 can

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Yumruk | Bir karta 14 hasar | %50 |
| Deprem | Tüm kartlara 8 hasar | %25 |
| Sersemletme | Bir karta 8 hasar. Kart sonraki tur oynanamaz. Kalkan vuruşun tamamını keserse sersemletmez | %25 |

### 2. Kalkanlı Şövalye, 95 can

**Kule Kalkanı:** 30 dayanıklılık. Hasarı önce kalkan alır, artanı boss'a geçer. Kırılınca 2 tur açıkta kalır, %50 fazla hasar yer, sonra 30 ile döner.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Düello | Bir karta 12 hasar. Sonraki tur diğer kartlar yarım hasar verir. Kart ölürse biter | %35 |
| Kalkan Fırlat | Bir karta 16 hasar. Sonraki tur açıkta kalır. Zaten açıktaysa yapamaz | %30 |
| Silahsızlandır | Bir karta 11 hasar. Kartın son kullandığı hamle 2 tur kilitlenir. Son kalan kartı kilitlemez | %35 |

### 3. Kumarbaz, 140 can

**Açık Bahis:** tur başında d20'sini açık atar. Oyuncunun zarı eşit veya büyükse oyuncu bahsi kazanır.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Yüksek Bahis | Bir karta, bahis kazanıldıysa 8, kaybedildiyse 26 hasar | %40 |
| Rehin | Bir karttan 12 can alır, en az 1 bırakır. Sonraki bahis kazanılırsa can karta döner, kaybedilirse boss iyileşir | %30 |
| Ya Çift Ya Hiç | O tur vurmaz. Sonraki tur bahis kazanılırsa boss 20 hasar yer, kaybedilirse tüm kartlar 12. Boss o tur normal hamlesini de yapar. Üst üste gelmez | %30 |

### 4. Yenilenen Canavar, 105 can

**Açık Yara:** tur sonunda 5 can yeniler. O tur 15+ hasar yediyse yenilenmez.

**Deri Değiştir:** canı ilk kez yarının altına inince, kendi sırasında bir kez 12 can yeniler ve normal hamlesini de yapar. Zehir'i ve Avcı İşareti'ni de siler.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Et Koparma | Bir karta 12 hasar. Karttan giden can kadar iyileşir | %70 |
| Kırık Mızraklar | Tüm kartlara 5 hasar. O tur ve sonraki tur yenilenemez | %30 |

### 5. Ayna, 130 can

**Yansıma:** hamleleri o tur oynanan karta göre işler.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Taklit | Bir karta oyuncunun saldırısı kadar, en az 11 hasar. Oyuncu kalkan oynadıysa aynı miktarda kalkan alır (oyuncunun sonraki hamlesine kadar), iyileştirme oynadıysa o kadar iyileşir | %40 |
| İkiz | 20 canlı cam kopya. Çıktığı turdan başlayarak her tur bir karta 7 hasar verir, saldırıları önce karşılar. Kopya yaşarken yenisi çıkmaz | %25 |
| Ayna Hapsi | Oynanan karta 14 hasar. Kart 2 tur oynanamaz | %35 |

### 6. Lanetçi, 145 can

**Lanet Damgası:** kart başına en fazla 3. Her damga kartın zarını 3 düşürür, zar 1'in altına inmez. Kart ham zar 15+ ile oynanırsa damgaları silinir; o hamlede ceza yine geçerlidir. İyileştirme, hedefinden 1 damga siler.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Lanetli Sikke | Bir karta 14 hasar ve 1 damga | %45 |
| Buhurdan | Tüm kartlara 5 hasar ve 1'er damga | %30 |
| Damga Patlat | Her damga kendi kartına 7 hasar verir ve silinir. En az 2 damga gerekir | %25 |

### 7. Saatçi, 160 can

**Gece Yarısı:** 12 saatle başlar, tur sonunda 1 saat ilerler. Süre bitince koşu kaybedilir. Bir turda 20+ hasar yerse o tur saat ilerlemez.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Akrep Mızrağı | Bir karta 14 hasar, geçen her saat için +2 | %45 |
| Saati İleri Al | Bir karta 20 hasar, saat 1 fazladan ilerler. Gece yarısını getirecekse yapamaz | %30 |
| Kum Saati | Bir karta 10 hasar ve kum saati. Kart sonraki 2 turda oynanmazsa 30 hasar daha. Kart başına tek kum saati | %25 |

### 8. Salonun Sahibi, 135 can

**Ev de Oynar:** her hamlesinde d20 atar, gücü x0,7 ile x1,3 arasında değişir.

**Maske Kırılır:** canı ilk kez yarıya inince hasarı x2 olur ve savaş sonuna kadar öyle kalır. İyileşmesi ikiye katlanmaz.

| Hamle | Etki | Sıklık |
| --- | --- | --- |
| Krupiye Küreği | Canı en az karta 16 hasar. Kart ölürse boss 15 can yeniler | %45 |
| Eski Şampiyonlar | Rastgele biri: Deprem (herkese 6), Et Koparma (12, iyileşir), Lanetli Sikke (12 ve 1 damga) | %35 |
| Kasadan Çek | 15 can yeniler. Savaşta en fazla 2 kez, üst üste gelmez, canı doluyken seçilmez | %20 |

## 4. Formulas

- `sayılan zar = max(1, ham zar - 3 x damga)`
- `açıkta alınan hasar = floor(hasar x 1,5 + 0,5)`, `düelloda diğer kartın hasarı = floor(hasar x 0,5 + 0,5)`
- `Akrep Mızrağı = 14 + 2 x geçen saat` (14 ile 36 arası)
- `ev katsayısı = 0,7 + 0,6 x (zar - 1) / 19`
- `Salonun Sahibi'nin hasarı = floor(temel x ev katsayısı + 0,5) x (maske kırıksa 2, değilse 1)`. Örnek: Kürek 11-21, maske kırıkken 22-42.
- `kart hasarı = min(can, max(0, hasar - kalkan))`

## 5. Edge Cases

- Oynanabilir son kart sersemlemez ve hapsolmaz, yalnız hasar yer.
- Tek serbest kart ölürse engelli kartlar serbest kalır. Oyuncu hiçbir tur hamlesiz kalmaz.
- Ya Çift Ya Hiç boss'u öldürürse boss o tur vurmaz.
- Rehin sonuçlanmadan kart ölürse can geri dönmez.
- Damga Patlat için 2 damga yoksa Lanetli Sikke, kopya yaşıyorsa İkiz yerine Taklit gelir.
- Boss, saatin bittiği turda ölürse oyuncu kazanmıştır.

## 6. Dependencies

- **Kart hamleleri:** hasar, kalkan, iyileştirme ve bekleme bu kurallara girer. 6 karakterin güçleri ve boss kurallarıyla etkileşimleri: `design/gdd/character-powers.md`.
- **Koşu ve ödüller** (`design/gdd/run-rewards.md`): boss sonrası toparlanma, 3 ödülden 1'i ve en fazla 5 kartlık deste.

## 7. Tuning Knobs

Hepsi boss dosyasındadır, kod değişmez: can, hamle hasarı, ikinci sayı, süre, sıklık, kullanım sınırı ve özel kuralın sayıları. 0 yazılan özel kural kapanır.

**Ölçüm (30 Ara 2026, denge ayarından sonra).** "Tam canla": 20 farklı üçlü takım, ödülsüz, boss başına 4000 savaş. "Koşuda": boss'a ulaşan takımın, taşıdığı can ve ödüllerle kazanma oranı, 4000 koşu; ödülü makul seçen oyuncu (Yeni Kart çıkarsa onu, canı %60'ın altındaysa Büyük Şifa'yı alır, yoksa rastgele). Simüle oyuncu boss'un özel kurallarını hesaba katmaz.

| Boss | Tam canla: düşünen | Tam canla: yalnız saldıran | Koşuda: düşünen |
| --- | --- | --- | --- |
| Taş Golem | %94 | %91 | %93 |
| Kalkanlı Şövalye | %95 | %92 | %83 |
| Kumarbaz | %90 | %88 | %83 |
| Yenilenen Canavar | %74 | %55 | %80 |
| Ayna | %74 | %64 | %80 |
| Lanetçi | %66 | %60 | %76 |
| Saatçi | %41 | %36 | %75 |
| Salonun Sahibi | %28 | %14 | %64 |

Tam canla oran hızlı düşer, çünkü takım koşu boyunca ödüllerle güçlenir. Asıl zorluk eğrisi "Koşuda" sütunudur. Yeniden ayarlarken hedef: bu sütun sırayla düşsün, ödülü makul seçen simüle oyuncu koşuların %10-20'sini bitirsin. Bunu `Balance_SensiblePlayerFinishesSomeRuns` testi denetler.

## 8. Acceptance Criteria

- [x] Her boss hamlesi ve özel kuralın otomatik testi geçer.
- [x] 8 boss'ta 300'er rastgele savaşta oyuncu hamlesiz kalmaz, savaş hep biter.
- [x] Boss yenilince sıradaki gelir, son boss'ta oyun biter.
- [x] Koşudaki kazanma oranı sırayla düşer ve hiçbir boss imkansız değildir (simülasyon, 30 Ara 2026).
- [ ] Bir insan 8 boss'u baştan sona oynadı.
