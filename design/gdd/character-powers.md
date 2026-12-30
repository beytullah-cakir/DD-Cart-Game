# Karakterler ve güçleri

6 karakter, 18 güç. Durum (30 Ara 2026): **hepsi oyunda çalışıyor, denge ayarlanmadı.** Sayıların kaynağı `Assets/Data/*.asset`, kuralların kaynağı `Assets/Scripts/Battle.cs`. Aynı tablo Miro'da 12. çerçevede.

## 1. Overview

Her karakterin canı, zar aralığı ve 3 gücü vardır. Her karakterde beklemesiz en az bir saldırı bulunur, yani hiçbir karakter boş tur geçirmek zorunda kalmaz. Zar gücün tutup tutmadığını değil, ne kadar güçlü olduğunu belirler.

## 2. Player Fantasy

| Karakter | His |
| --- | --- |
| Şövalye | Darbeyi göğüsler ve geri verir. Zarına güvenilir |
| Elf | Okçu destek. Vururken takımı ayakta tutar, büyük vuruşu hazırlar |
| Soytarı | Her tur küçük bir kumar. Boss'u istediği karta kışkırtır |
| Büyücü | Kırılgan. Sabredip oyunun en büyük vuruşunu indirir |
| Cadı | Önce zehirler, sonra daha sert vurur. Boss'u zayıflatır |
| Barbar | Canını harcar, canı azaldıkça tehlikeli olur |

## 3. Detailed Rules

Bekleme: güç kullanıldıktan sonra kaç tur kullanılamaz. "Aralık" en düşük ve en yüksek zardaki gerçek değerdir.

| Karakter | Can | Zar katsayıları (düşük zardan yükseğe) | d20 ortalaması |
| --- | --- | --- | --- |
| Şövalye | 60 | 0,8 / 0,9 / 1,0 / 1,1 / 1,2 / 1,3 | x1,05 |
| Elf | 45 | 0,5 / 0,7 / 0,9 / 1,1 / 1,3 / 1,6 | x1,01 |
| Soytarı | 40 | 0,2 / 0,5 / 0,8 / 1,2 / 1,7 / 2,2 | x1,09 |
| Büyücü | 35 | 0,4 / 0,6 / 0,9 / 1,1 / 1,4 / 1,8 | x1,02 |
| Cadı | 40 | 0,5 / 0,7 / 0,9 / 1,1 / 1,3 / 1,6 | x1,01 |
| Barbar | 55 | 0,5 / 0,6 / 0,8 / 1,1 / 1,4 / 1,6 | x0,99 |

### Şövalye

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Kılıç | 12 hasar | 10-16 | 0 |
| Dikenli Zırh | Kendine 14 kalkan. Engellediği hasarı boss'a geri vurur | 11-18 | 0 |
| Ağır Darbe | 20 hasar | 16-26 | 2 |

### Elf

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Can Oku | 7 hasar. En yaralı karta 7 can | 4-11 | 0 |
| Sarmaşık | 5 hasar. Boss'un o turki vuruşu 5 azalır | 3-8 | 0 |
| Avcı İşareti | 5 hasar. Takımın sonraki saldırısı %50 daha güçlü | 3-8 | 2 |

### Soytarı

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Çifte Bıçak | 8 hasar. Zar 16 veya üstüyse aynı hasarı bir kez daha vurur | 2-36 | 0 |
| Büyük Numara | 19 hasar | 4-42 | 2 |
| Kışkırtma | 6 hasar. Boss'un sonraki turdaki tek hedefli vuruşu, seçilen karta gelir | 1-13 | 2 |

### Büyücü

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Kıvılcım | 12 hasar | 5-22 | 0 |
| Odaklan | Kendine 6 kalkan. Büyücü'nün sonraki saldırısı 2 kat vurur. Birikmez | 2-11 | 0 |
| Meteor | 24 hasar, 2 tur sonra düşer | 10-43 | 2 |

### Cadı

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Kara İğne | 8 hasar. Boss zehirliyse 14 | 4-13, zehirliyse 7-22 | 0 |
| Zehir | 3 tur boyunca 5'er hasar. Tekrar atılırsa süre yenilenir, birikmez | tur başına 3-8 | 0 |
| Lanet | Boss'un o turki vuruşu 10 azalır, kime vurursa vursun | 5-16 | 2 |

### Barbar

| Güç | Etki | Aralık | Bekleme |
| --- | --- | --- | --- |
| Kan Bedeli | 8 can verir, 20 hasar | 10-32 | 0 |
| Meydan Okuma | 9 hasar. Boss'un tek hedefli vuruşu o tur Barbar'a gelir | 5-14 | 0 |
| Son Koz | 14 hasar. Canı yarının altındaysa 28 | 7-22, yarının altında 14-45 | 2 |

### Birlikte çalışan güçler

- **Kışkırtma + Dikenli Zırh:** hedef Şövalye yapılır, sonraki tur zırh boşa gitmez.
- **Avcı İşareti + Ağır Darbe, Büyük Numara ya da Meteor:** büyük vuruş büyür.
- **Odaklan + Meteor:** 48 temel hasar, en yüksek zarda 86.
- **Zehir + Kara İğne:** önce zehirle, sonra 14 vur.
- **Kan Bedeli ve Meydan Okuma + Son Koz:** can yarının altına iner, Son Koz ikiye katlanır.

## 4. Formulas

- `güç = floor(temel güç x katsayı + 0,5)`. Hasar, kalkan, iyileştirme, zehir ve boss vuruşunu azaltma zarla değişir.
- Zarla değişmeyenler: Kan Bedeli'nin 8 canı, Avcı İşareti'nin %50'si, Odaklan'ın 2 katı, süreler.
- `Dikenli Zırh'ın geri vuruşu = min(kalkan, gelen hasar)`
- `güçlendirilmiş saldırı = floor(temel güç x katsayı x Odaklan (2) x Avcı İşareti (1,5) + 0,5)`. Etkin olmayan çarpan 1 sayılır. Örnek: ikisiyle Meteor en yüksek zarda 24 x 1,8 x 3 = 130.

## 5. Edge Cases

- Barbar'ın 8 veya daha az canı varsa Kan Bedeli kullanılamaz.
- Can Oku, iyileştirdiği karttan 1 Lanet Damgası siler.
- Zehir hasarı, Yenilenen Canavar'ın 15 hasar eşiğine sayılır. Deri Değiştir Zehir'i ve işaretleri siler.
- Taklit yalnız o tur gerçekleşen etkiyi kopyalar: Zehir'in sonraki turlarını ve düşmemiş Meteor'u kopyalamaz.
- Lanet ve Sarmaşık, Ya Çift Ya Hiç cezasını da azaltır.
- Boss tüm kartlara vurursa Lanet ve Sarmaşık'ın azaltması her karttan ayrı düşer.
- Odaklan ve Avcı İşareti aynı saldırıda çarpılır (x3).
- Avcı İşareti Meteor'a atıldığı an işler. Zehir'e işlemez, Zehir işareti harcamaz.
- Meteor, Büyücü ölse de tam hasarla düşer. Son kart ölürse koşu o anda biter, havadaki Meteor kurtarmaz.
- Kışkırtma ile Meydan Okuma aynı vuruşta çakışırsa son oynanan geçerlidir.
- Kışkırtma'nın seçtiği kart ölürse etki düşer ve boss kendi hedefine vurur. O da ölmüşse yaşayan rastgele bir karta vurur.
- Zehir ve Meteor, oyuncunun hamlesinden sonra, boss vurmadan önce işler. Zehir'in ilk vuruşu atıldığı turdadır.
- Lanet ve Sarmaşık, cam kopyanın ve kum saatinin o turki hasarını da azaltır. Cam kopyanın vuruşu da çekilebilir.
- Cam kopya, Kule Kalkanı ve çalınan kalkan; Zehir, Meteor ve dikenlerin hasarını da önce karşılar.
- Taklit, Zehir ve Lanet için en az hasarıyla (16) vurur. Güçlerin yan etkilerini kopyalamaz.
- Düello, Zehir ve Meteor'u atıldığı an yarıya indirir.
- Çifte Bıçak'ın 16 eşiği damga cezasından sonraki zara bakar.
- Dikenler boss'u kendi sırasında öldürebilir; o anda oyuncu kazanır.
- Kışkırtma ve Meydan Okuma, Krupiye Küreği ile Ayna Hapsi'ni de çeker. Hamlenin yan etkileri de yeni hedefe geçer.

## 6. Dependencies

- **Boss savaşları** (`design/gdd/boss-battles.md`): boss özel kuralları bu güçlerle etkileşir.
- **Zar:** d20 ve katsayı eğrisi.
- **Koşu ve ödüller** (`design/gdd/run-rewards.md`): deste 3 kartla başlar, Yeni Kart ödülüyle en fazla 5 karta çıkar. Ödüller can, güç ve zar katsayılarını değiştirir. Hepsi oyunda.

## 7. Tuning Knobs

- Can, temel güç, bekleme, 6 değerlik zar eğrisi, süreler ve eşikler (Çifte Bıçak 16, Son Koz yarı can).
- Şövalye, Elf ve Soytarı'nın eğrisi oyundaki kartlarla aynıdır. Cadı'nınki Elf ile aynıdır. Barbar'ın ortalaması bilerek en düşüktür, çünkü Kan Bedeli beklemesiz 20 hasar verir.
- Riskli kart ortalamada üstün değildir, temel gücü düşük tutulur: Çifte Bıçak ortalama 12,5, Kılıç 12,6; Büyük Numara 20,7, Ağır Darbe 21,0.

**Ölçüm (30 Ara 2026):** 20 farklı takım, her boss'a tam canla, boss başına 200 savaş. Simüle oyuncu boss'un özel kurallarını hesaba katmaz ve Kışkırtma, Odaklan, Avcı İşareti'nin değerini tahminle biçer; bu üçünün payı kesin sonuç değildir.

| Karakter | Kazanma | Seçilen güçler |
| --- | --- | --- |
| Şövalye | %80 | Kılıç %19, Dikenli Zırh %16, Ağır Darbe %65 |
| Elf | %62 | Can Oku %86, Sarmaşık %14, Avcı İşareti %0 |
| Soytarı | %68 | Çifte Bıçak %19, Büyük Numara %81, Kışkırtma %0 |
| Büyücü | %75 | Kıvılcım %23, Odaklan %51, Meteor %26 |
| Cadı | %63 | Kara İğne %39, Zehir %57, Lanet %3 |
| Barbar | %70 | Kan Bedeli %33, Meydan Okuma %7, Son Koz %60 |

**İlk bakılacak riskler**

- Takım kırılgan: iyileştirme yalnız Can Oku'nda.
- Dikenli Zırh, boss başka karta vurursa boşa gider. Tek kart kalınca çok güçlü olabilir.
- Kan Bedeli beklemesiz 20 hasar verir. Bedeli az kalırsa diğer hamleleri gereksiz kılar.
- Odaklan, Avcı İşareti ve Meteor birlikte en çok 130 vurur. Fazla gelirse önce Meteor'un 24'ü düşürülür.

## 8. Acceptance Criteria

- [x] 18 gücün her birinin otomatik testi geçer.
- [x] Her karakterin her tur kullanabileceği bir saldırısı vardır (can yetmediği için kapanan Kan Bedeli dahil denenir).
- [ ] Simülasyonda hiçbir güç neredeyse hiç seçilmeyen ya da hep seçilen hamle değildir.
- [ ] 6 karakterin güçleriyle 8 boss'un hiçbiri imkansız değildir.
