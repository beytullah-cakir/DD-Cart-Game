# Koşu ve ödüller

Durum (30 Ara 2026): **hepsi oyunda.** Sayılar `Assets/Data/Run.asset` dosyasında. Ödül değerleri ilk tahmindir; simülasyonla ölçüldü, oyuncuyla denenmedi.

## 1. Overview

Oyuncu koşuya rastgele adaylardan seçtiği 3 karakterle başlar. Her boss'tan sonra kartlar biraz toparlanır ve oyuncu 3 ödülden birini seçer. 8 boss vardır ve son boss'tan sonra ödül verilmez, yani tam bir koşuda 7 ödül seçilir. Koşu bitince ödüller silinir.

## 2. Player Fantasy

Her koşu başka bir plana döner. Oyuncu her boss'tan sonra "iyileşeyim mi, güçleneyim mi, zarımı mı düzelteyim?" diye tartar ve seçtiği ödülleri birleştirerek kendi stratejisini kurar.

## 3. Detailed Rules

### Koşu akışı

1. **Başlangıç:** 3 rastgele karakter gösterilir, oyuncu birini alır. Bu 3 kez tekrarlanır. Alınan karakter bir daha çıkmaz.
2. **Toparlanma:** Boss yenilince yaşayan kartlar azami canın %30'u kadar iyileşir. Ölen kartlar azami canın %30'u ile döner. Kalan hasar sonraki boss'a taşınır.
3. **Ödül:** Toparlanmadan sonra 3 seçenek çıkar: 1 can, 1 güç, 1 zar. Oyuncu birini alır.
4. **Özel ödül:** %50 ihtimalle güç ya da zar seçeneğinin yerine bir özel ödül gelir. Can seçeneğinin yerini almaz.
5. **Son boss:** Yenilince oyun biter, ödül çıkmaz.

### Ödüller

| Tür | Ödül | Etki |
| --- | --- | --- |
| Can | Büyük Şifa | Tüm kartların canı dolar |
| Can | Dayanıklılık | Seçilen kartın azami canı +15, o kadar da iyileşir |
| Can | Kan Emici | Seçilen kart, verdiği hasarın %20'si kadar iyileşir |
| Can | İkinci Şans | Koşuda bir kez, ölecek ilk kart 1 canla kalır |
| Güç | Bileme | Seçilen gücün temel değeri +%25 |
| Güç | Çabuk El | Seçilen özel gücün beklemesi 2 turdan 1 tura iner |
| Güç | Sağlam Zırh | Tüm kalkanlar +%40 |
| Güç | Son Nefes | Canı yarının altındaki kartlar +%30 hasar verir |
| Zar | Altın Zar | Seçilen kartın tüm katsayıları x1,2 |
| Zar | Keskin Uç | Seçilen kartın en yüksek iki katsayısı x1,5 |
| Zar | Hileli Zar | Seçilen kartın en düşük iki katsayısı en az x0,8 olur |
| Zar | Uğurlu Sayı | Zar 20 gelirse o hamlenin etkisi x2 |
| Zar | Çift Zar | Her savaşın ilk 2 turunda iki zar atılır, yükseği geçerlidir |
| Zar | Yeniden Atma Jetonu | 2 jeton. Her jeton bir zarı yeniden attırır |
| Özel | Yeni Kart | Desteye yeni bir karakter katılır, deste en fazla 5 kart olur |
| Özel | Kanlı Anlaşma | Tüm kartlar canının %20'sini kaybeder, tüm saldırılar +%15 |

### Tekrar alma

- Büyük Şifa her zaman tekrar alınabilir. Yeni Kart, deste 5 kart olana kadar alınabilir.
- Bir karta ya da güce verilen ödül, aynı karta ya da güce ikinci kez verilemez. Başka hedefe verilebilir.
- Takımın tamamını etkileyen ödüller koşuda bir kez alınır.

### Örnek stratejiler

- **Kumarbaz:** Soytarı + Keskin Uç + Uğurlu Sayı + Yeniden Atma Jetonu.
- **Kan:** Barbar + Kan Emici + Son Nefes + Kanlı Anlaşma.
- **Zırh:** Şövalye + Dayanıklılık + Sağlam Zırh.

## 4. Formulas

- `toparlanma = floor(azami can x 0,30 + 0,5)`. Örnek: Şövalye 20/60 canla bitirirse 20 + 18 = 38 canla devam eder.
- `ödüllü katsayı = max(katsayı, Hileli Zar tabanı 0,8) x Keskin Uç (1,5) x Altın Zar (1,2)`. Hileli Zar yalnız en düşük iki, Keskin Uç yalnız en yüksek iki değere işler. Ödüller 6 zar değerini değiştirir, ara d20 sonuçları yine bu değerlerin arasına yayılır.
- `güç = floor(temel güç x Bileme (1,25) x ödüllü katsayı x diğer çarpanlar + 0,5)`. Alınmamış ödülün çarpanı 1'dir. Yuvarlama yalnız en sonda yapılır.
- Örnek: Büyük Numara (19), zar 20, Bileme + Altın Zar + Keskin Uç + Kanlı Anlaşma: 19 x 1,25 x (2,2 x 1,5 x 1,2) x 1,15 = 108. Uğurlu Sayı ile 216. Ödülsüz hali 42.

## 5. Edge Cases

- Toparlanma ve Büyük Şifa azami canı geçmez.
- Kanlı Anlaşma kart öldürmez, en az 1 can bırakır.
- İşe yaramayacak ödül ya da hedef sunulmaz. Örnek: en düşük katsayısı zaten x0,8 olan Şövalye, Hileli Zar için seçilemez.
- Yeni Kart, hangi karakter olduğunu baştan gösterir. Destede olmayan rastgele bir karakterdir ve tam canla katılır. Deste 5 kartsa çıkmaz.
- Koşu kaybedilirse bütün ödüller ve eklenen kartlar silinir.

- Ödüller kararmış masada seçilir, boss görünmez. Sıradaki boss'un adı üstte yazar, eldeki kartlar altta görünür.
- "Saldırı" yalnız hasar hamlesidir. Kanlı Anlaşma ve Son Nefes, Zehir'i güçlendirmez.
- Bileme gücün asıl sayısını artırır, ek etkisini (Can Oku'nun iyileştirmesi, Sarmaşık'ın azaltması) artırmaz. Kara İğne ve Son Koz'un yükselen değeri de artar.
- Uğurlu Sayı, damga düşüldükten sonraki zara bakar ve ek etkiyi de ikiye katlar.
- Kan Emici; Zehir, Meteor ve Dikenli Zırh hasarında da çalışır, kalkana giden hasarı da sayar. Damga silmez.
- Kumarbaz yenildiğinde elinde kalan rehin can geri gelmez.

## 6. Dependencies

- **Karakterler** (`design/gdd/character-powers.md`): ödüller 6 karakterin canını, güçlerini ve zar katsayılarını değiştirir.
- **Boss savaşları** (`design/gdd/boss-battles.md`): boss dengesi artık taşınan cana ve alınan ödüllere göre ölçülmeli.

## 7. Tuning Knobs

| Ayar | Bugün | Etkisi |
| --- | --- | --- |
| Toparlanma oranı | %30 | Düşerse oyuncu hep can seçmek zorunda kalır, yükselirse can ödülleri değersizleşir |
| Özel ödül ihtimali | %50 | Destenin ne kadar hızlı büyüdüğünü belirler |
| En büyük deste | 5 | Toplam canı ve hamle çeşidini belirler |
| Ödül değerleri | Tablodaki gibi | Güç artışının hızını belirler |

**Ölçüm (30 Ara 2026):** rastgele takımla 1000 koşu. Simüle oyuncu ödülünü rastgele seçer ve boss'un özel kurallarını hesaba katmaz, yani iyi bir insan daha ileri gider.

| Boss | Ödülsüz: ulaşan, kazanan | Rastgele ödülle: ulaşan, kazanan |
| --- | --- | --- |
| Taş Golem | 1000, %94 | 1000, %94 |
| Kalkanlı Şövalye | 940, %70 | 940, %77 |
| Kumarbaz | 660, %61 | 720, %75 |
| Yenilenen Canavar | 402, %52 | 543, %77 |
| Ayna | 211, %32 | 417, %65 |
| Lanetçi | 68, %40 | 270, %70 |
| Saatçi | 27, %15 | 190, %63 |
| Salonun Sahibi | 4, %0 | 120, %58 |

- Bu ölçüm boss dengesi ayarlandıktan sonradır. Yenilen boss ortalaması ödülsüz 2,31, ödüllü 3,27. Ödülsüz koşuların %0'ı, rastgele ödüllülerin %6,9'u bitti: oyunu ödüller kazandırıyor.
- Ödülü makul seçen simüle oyuncu (Yeni Kart çıkarsa onu, canı %60'ın altındaysa Büyük Şifa'yı alır) 4000 koşunun %16'sını bitirdi. Yalnız ilk koşuda açık olacak 4 kahramanla bu oran %20.
- İlk ödüle göre ortalama yenilen boss: Yeni Kart 4,78 ve Son Nefes 4,07 en yüksek; Hileli Zar 2,56 ve Uğurlu Sayı 2,64 en düşük. Ödül başına 36-92 koşu var, küçük farklar şans olabilir.

Ödüllerin güvenli aralıkları henüz ölçülmedi.

**İlk bakılacak riskler**

- Zar ve güç ödülleri çarpılarak büyür. Odaklan ve Avcı İşareti de eklenince tek vuruş bir boss'u bitirebilir.
- Başlangıç takımı kırılgan çıkabilir: Büyücü + Cadı + Soytarı 115, Şövalye + Barbar + Elf 160 can.

**Kahraman açma (karar, oyunda henüz yok, bugün 6 kahraman da açık):**

- Şövalye, Elf, Soytarı ve Barbar açık başlar. Taş Golem ilk kez yenilince Cadı, Kalkanlı Şövalye ilk kez yenilince Büyücü açılır.
- Takım adayları ve Yeni Kart ödülü yalnız açık kahramanlardan gelir. Yeni açılan kahraman sonraki koşudan itibaren çıkar.
- Açılanlar kaydedilir, koşu kaybedilince silinmez.
- Açık kahraman sayısı 4'ten az olamaz, yoksa ilk koşuda herkes aynı takımı alır.
- Coin ilk sürümde yok, kart sayısı artınca yeniden konuşulur.

## 8. Acceptance Criteria

- [x] Koşu 3 ayrı karakterle başlar, her seçimde 3 farklı aday vardır.
- [x] Boss sonrası can, toparlanma formülüne uyar ve sonraki boss'a taşınır.
- [x] Her ödül ekranında tam 3 seçenek ve en az 1 can ödülü vardır.
- [x] 16 ödülün her birinin otomatik testi geçer.
- [x] Aynı hedefe aynı ödül ikinci kez sunulmaz.
- [ ] Simülasyonda hiçbir ödül neredeyse hiç seçilmeyen ya da hep seçilen ödül değildir.
