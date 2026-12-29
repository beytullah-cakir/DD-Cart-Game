# Karakterler ve güçleri

6 karakter, 18 güç. Durum (29 Ara 2026): **güçler seçildi, oyunda henüz yok ve dengesi denenmedi.** Oyundaki 3 kart hâlâ eski hamleleri kullanıyor (bkz. `design/game-overview.md`, "Kartlar"). Aynı tablo Miro'da 12. çerçevede.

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

| Karakter | Can | Zar katsayısı |
| --- | --- | --- |
| Şövalye | 60 | x0,8-1,3 |
| Elf | 45 | x0,5-1,6 |
| Soytarı | 40 | x0,2-2,2 |
| Büyücü | 35 | x0,4-1,8 |
| Cadı | 40 | x0,5-1,6 |
| Barbar | 55 | x0,5-1,6 |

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
| Çifte Bıçak | 9 hasar. Zar 16 veya üstüyse aynı hasarı bir kez daha vurur | 2-40 | 0 |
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

## 5. Edge Cases

**Kararlaştırılanlar**

- Barbar'ın 8 veya daha az canı varsa Kan Bedeli kullanılamaz.
- Can Oku, iyileştirdiği karttan 1 Lanet Damgası siler.
- Zehir hasarı, Yenilenen Canavar'ın 15 hasar eşiğine sayılır. Deri Değiştir Zehir'i ve işaretleri siler.
- Taklit yalnız o tur gerçekleşen etkiyi kopyalar: Zehir'in sonraki turlarını ve düşmemiş Meteor'u kopyalamaz.
- Lanet ve Sarmaşık, Ya Çift Ya Hiç cezasını da azaltır.

**Açık, eklemeden önce karar ister**

- Tüm kartlara gelen vuruşta Lanet ve Sarmaşık her karttan mı düşer?
- Odaklan ve Avcı İşareti aynı saldırıda birleşir mi (x3)?
- Avcı İşareti Zehir ve Meteor'a işler mi, işlerse atıldığı an mı, düştüğü an mı?
- Meteor beklerken Büyücü ölürse Meteor düşer mi?
- Kışkırtma'nın seçtiği kart ölürse ve Meydan Okuma ile çakışırsa kim hedef olur?
- Kışkırtma ve Meydan Okuma, hedefini kendi seçen boss hamlelerini (Krupiye Küreği, Ayna Hapsi) çeker mi?

## 6. Dependencies

- **Boss savaşları** (`design/gdd/boss-battles.md`): boss özel kuralları bu güçlerle etkileşir.
- **Zar:** d20 ve katsayı eğrisi.
- **Oyunda hazır etki türü:** Kılıç, Ağır Darbe, Büyük Numara, Kıvılcım. Diğer 14 güç yeni kod ister.
- **Deste:** 3 kartla başlar, 1. boss'tan sonra 4, 2. boss'tan sonra 5 kart olur. Oyunda henüz yok.

## 7. Tuning Knobs

- Can, temel güç, bekleme, 6 değerlik zar eğrisi, süreler ve eşikler (Çifte Bıçak 16, Son Koz yarı can).
- Şövalye, Elf ve Soytarı'nın eğrisi oyundaki kartlarla aynıdır. **Büyücü, Cadı ve Barbar'ın ara değerleri henüz seçilmedi**, yalnız uçları belli.

**İlk bakılacak riskler**

- Takım kırılgan: iyileştirme yalnız Can Oku'nda.
- Dikenli Zırh, boss başka karta vurursa boşa gider. Tek kart kalınca çok güçlü olabilir.
- Kan Bedeli beklemesiz 20 hasar verir. Bedeli az kalırsa diğer hamleleri gereksiz kılar.

## 8. Acceptance Criteria

- [ ] 18 gücün her birinin otomatik testi geçer.
- [ ] Her karakterin her tur kullanabileceği bir saldırısı vardır (can yetmediği için kapanan Kan Bedeli dahil denenir).
- [ ] Simülasyonda hiçbir güç neredeyse hiç seçilmeyen ya da hep seçilen hamle değildir.
- [ ] 6 karakterin güçleriyle 8 boss'un hiçbiri imkansız değildir.
