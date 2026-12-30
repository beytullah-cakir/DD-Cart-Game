# Kart oyunu: oyunun tamamı

İki bölüm var. **Bölüm 1** oyunun bugünkü gerçek halidir (30 Ara 2026, koddan ve veriden okundu). **Bölüm 2** hedef tasarımın taslağıdır, olduğu gibi alındı. Çeliştikleri yerde Bölüm 1 geçerlidir. Kurallar, sayılar veya kapsam değişince bu dosya da güncellenir.

# Bölüm 1: Bugünkü durum

## Var olan ve olmayan

- **Var:** tek savaş sahnesi, sırayla 8 boss ve özel kuralları, 6 karakter ve 18 güç, koşu başında takım seçimi (3 adaydan 1'i, 3 kez), boss sonrası %30 toparlanma ve 3 ödülden 1'i (16 ödül), en fazla 5 kartlık deste, savaştan önce boss konuşması, d20, kazanma/kaybetme, "Yeni koşu" düğmesi.
- **Yok:** boss'a özel arenalar, coin, kalıcı açılımlar, kayıt, hikaye, ses, menü.

## Taslaktan sapmalar (kullanıcı kararları)

| Konu | Taslak | Bugün |
| --- | --- | --- |
| Boss niyeti | Önceden gösterilir | Gizli. Vuruştan sonra alınan hasar gösterilir. Fareyle boss kartının üzerine gelince yapabileceği tüm hamleler okunur, sıradaki belli edilmez |
| Zar | 6 yüzlü | 3D d20. Altı katsayı, 1-20 arasına doğrusal yayılır |
| Kart yüzü | Can ve zar riski ikonu | Yalnızca resim; isim ve zar profili yok. Can çubuğu resmin alt kısmında (boss kartında da aynı). Kalkan, çubukta candan sonra gelen mavi alandır |
| Hamleler | En altta | Ortada kart olarak: ikon, ad, güç aralığı, bekleme. Fareyle üzerine gelince hamlelerin sağında ne yaptığını anlatan baloncuk açılır |
| Kart ve ödül seçimi | Yok | Masa yarı saydam siyahla kararır, boss ve yazıları gizlenir, seçenekler ortada. Kartlar yukarıdan uçarak gelir; seçilen aşağı, diğerleri yukarı gider. Boss yenilince ödüller kendiliğinden gelir |
| Boss konuşması | Yok | Kartlar gelince boss sağda büyük görünür, sözleri alttaki kutuda harf harf akar. Ekrana ilk tıklama metni tamamlar, ikincisi savaşı başlatır |
| Zar görünümü | Hep ortada | Yalnızca hamle çözülürken görünür |
| Tema | Kumarhane, lacivert/mor ve altın | Gotik: parşömen masa, gravür kartlar, kırmızı can çubuğu, Grenze Gotisch yazı tipi |
| El | Yan yana | Yan yana ve dik, alt kısmı ekran dışında. Seçilen kart altın çerçeveli, diğerleri karartılmış |

## Tur kuralları

1. Boss saldırısını ve hedefini gizlice seçer.
2. Oyuncu yaşayan bir kart ve bir hamle seçer. Kışkırtma için yaşayan bir hedef kart da seçer (kendisi olabilir).
3. d20 atılır, hamle uygulanır. Sonra zamanı gelen Meteor düşer, Zehir vurur. Boss'un canı biterse oyuncu kazanır, boss vurmaz.
4. Boss vurur, tüm kalkanlar silinir, beklemeler 1 azalır.
5. Tüm kartlar ölürse koşu kaybedilir ve ilk boss'a dönülür. Boss ölürse kartlar toparlanır, oyuncu bir ödül seçer ve sıradaki boss gelir. Son boss ölürse oyun biter.

- `güç = floor(temel güç × katsayı + 0,5)`. Ödüller bu çarpıma katılır, yuvarlama en sonda yapılır.
- `alınan hasar = min(can, max(0, boss hasarı - kalkan))`. Kalkan tek tur sürer.
- İyileştirme azami canı geçmez. Ölü kart oynanamaz, hedef olamaz, savaşta diriltilemez; boss yenilince döner.
- Normal hamleler her tur oynanabilir. Özel hamle kullanıldıktan sonra 2 tur bekler.
- Enerji/mana yok. Zar yalnız Yeniden Atma Jetonu ile yeniden atılır.

## Koşu ve ödüller

Ayrıntılar `design/gdd/run-rewards.md` dosyasında. Bölüm 2'deki "Koşu yapısı ve ilerleme" ile çeliştiği yerde bunlar geçerlidir.

- Hasar sonraki boss'a taşınır. Boss yenilince yaşayanlar azami canın %30'u kadar iyileşir, ölenler %30 canla döner.
- Her boss'tan sonra 1 can, 1 güç, 1 zar seçeneğinden biri alınır, bazen güç ya da zar yerine özel ödül çıkar. Havuzda 16 ödül var, etkileri yalnız o koşuda sürer.
- Kart eklemek artık bir ödül seçeneği. Deste en fazla 5 kart, 1. ve 2. boss'tan sonra kesin kart verilmez.
- Zarı yeniden atmak yalnız Yeniden Atma Jetonu ödülüyle olur.

## Kararlaştırılan, oyunda henüz olmayan

- **Hikaye** (`design/narrative/story.md`): Salonun Sahibi 6 kahramanın her birinden bir şey çaldı. Boss konuşmaları oyunda; açılış metni, kahraman hikayeleri ve finaller henüz yok. Son boss'tan sonra takımdaki kahramanların finali gösterilir.
- **Ana menü:** Yeni koşu, Kartlar, Çıkış. Kartlar bölümünde açık bir kahraman seçilince hikayesi, canı, zarı ve güçleri görünür. Kapalı kahraman siluet olarak durur ve nasıl açılacağı yazar.
- **Kahraman açma** (`design/gdd/run-rewards.md`): 4 kahraman açık başlar, 2'si boss yenince açılır. Bunun için kayıt sistemi gerekir.

## Kartlar

6 karakter: Şövalye, Elf, Soytarı, Büyücü, Cadı, Barbar. Can, zar katsayıları, 18 gücün etkisi ve ölçümleri: `design/gdd/character-powers.md`. Sayıların kaynağı `Assets/Data/` içindeki kart dosyalarıdır.

18 gücün hepsinin kendi ikonu var (`Assets/Art/Moves`). Eski Guardian, Trickster ve Healer dosyaları duruyor ama oyunda kullanılmıyor.

## Boss'lar

Sıra: Taş Golem (140 can), Kalkanlı Şövalye (95), Kumarbaz (140), Yenilenen Canavar (105), Ayna (130), Lanetçi (145), Saatçi (160), Salonun Sahibi (135). Hamleler, özel kurallar ve ölçülen kazanma oranları: `design/gdd/boss-battles.md`.

## Açık sorunlar

- **Denge insanla denenmedi:** boss'lar simülasyonla ayarlandı. Ödülü makul seçen simüle oyuncu koşuların %16'sını, rastgele seçen %7'sini bitiriyor; koşudaki kazanma oranı Taş Golem'de %93'ten Salonun Sahibi'nde %64'e iniyor (`design/gdd/boss-battles.md`).
- Testler: son kayıt 109/109 geçiyor. `Balance_SensiblePlayerFinishesSomeRuns` dengeyi tam koşuyla korur: makul simüle oyuncu koşuların %10-20'sini bitirmeli (ölçülen %17), yalnız saldırandan (%13) fazla bitirmeli, rastgele hamle yapan %1'in altında kalmalı (%0).
- **Savunma az işe yarıyor:** ilk üç boss'ta yalnız saldıran oyuncu, düşünen oyuncudan en çok 3 puan geride.
- Simüle oyuncu Kışkırtma'yı hiç, Avcı İşareti'ni neredeyse hiç, Lanet'i nadiren seçiyor.
- Henüz oyuncu testi yapıldığına dair kayıt yok. Başarı ölçütü: 10 kişiden en az 6'sı kendiliğinden ikinci koşuya başlar.

Taslağın sonundaki listeden bugünkü kodda yanıtlananlar: kalkan hasardan düşülür ve tek tur sürer; yalnız özel hamle bekler; oyuncu ve boss sırayla oynar; enerji yok. Tasarımda kararlaştırılanlar: boss sayısı ve sırası, başlangıç kartları, yeniden atma, riskli kartın ortalaması (temel gücü düşük tutulur), hikaye.

## Teknik

- Unity 6000.6.3f1, C#, URP 2D, UI Toolkit (1920x1080), animasyonlar DOTween. Zarın kendi atışı coroutine.
- Sahne: `Assets/Scenes/Battle.unity`. Oyun metinleri Türkçe, kod ve dosya adları İngilizce.

| Dosya | Görev |
| --- | --- |
| `Assets/Scripts/Battle.cs` | Arayüzsüz savaş kuralları |
| `Assets/Scripts/BattleView.cs` | Ekran, girdi, tur akışı; derlenmiş oyunda `playlog.txt` yazar |
| `Assets/Scripts/Run.cs` | Arayüzsüz koşu kuralları: takım, toparlanma, ödüller |
| `Assets/Scripts/CardData.cs`, `BossData.cs`, `RunData.cs` | Kart, boss ve koşu ScriptableObject türleri |
| `Assets/Scripts/D20.cs` | Zar modeli ve atışı (karşılıklı yüzler 21 eder) |
| `Assets/Scripts/HpBar.cs` | Can çubuğu, sarsıntı, kırmızı parlama |
| `Assets/Data/*.asset` | Tüm denge sayıları (boss sırası sahnedeki `BattleView` bileşeninde) |
| `Assets/UI/Battle.uxml`, `Battle.uss` | Ekran düzeni ve renkler |
| `Assets/Tests/EditMode/BattleTests.cs` | Kural, zar ve denge testleri |
| `production/qa/evidence/card-battle/` | Ekran görüntüleri |

# Bölüm 2: Hedef tasarım (taslak)

28 Ara 2026 · @Birkan

## Genel konsept

Oyun, tek oyunculu ve offline bir roguelike kart oyunudur: oyuncu 3 kartla başlar, her arenada bir boss’u zarın gücünü belirlediği hamlelerle yenmeye çalışır, kaybedince başa döner ama açtığı kartlar kalır.

- **Platform:** PC (öncelikli), mobil sonradan. 2D.
- **Yapı:** Lineer ilerleme. Arenalar sabit sırada, her arenada bir boss.
- **Ana fikir:** Kart stratejisi ile zarın yarattığı kontrollü belirsizliği birleştirmek. Zar hamlenin tutup tutmadığını değil, ne kadar güçlü gerçekleştiğini belirler.
- **Oyuncunun kararları:** Hangi kartı alacağı, hangi kartı oynayacağı, hangi hamleyi yapacağı ve kartın zar riskini göze alıp almayacağı.

## Kartlar

Her kart, kendi canı, 3 gücü ve zar profiliyle ayrı bir karakterdir.

- **Can:** Her kartın kendi canı vardır. Tüm kartların canı bitince koşu sona erer.
- **3 güç:** Her kartın 3 hamlesi vardır ve rolleri farklı olmalıdır (ör. saldırı, savunma, riskli özel hamle). Üçü de saldırı olursa seçim anlamsızlaşır.
- **Zar profili:** Her kartın zar katsayıları farklıdır. Güvenilir kartta katsayılar birbirine yakındır, riskli kartta aralık geniştir.
- **Koleksiyon:** Oyuna sabit başlangıç kartlarıyla başlanır. Yeni kartlar coinle ve boss sonrası ödüllerle açılır ve kalıcıdır.
- **Seviye:** İlk sürümde yoktur. Sonradan eklenirse güç artışı küçük tutulur, asıl değişim zar katsayısında ya da yeni bir hamlede olur.

Örnek zar profilleri (değerler denge aşamasında değişebilir):

| Zar | Güvenilir kart | Riskli kart |
| --- | --- | --- |
| 1 | x0,80 | x0,20 |
| 2 | x0,90 | x0,50 |
| 3 | x1,00 | x0,80 |
| 4 | x1,10 | x1,20 |
| 5 | x1,20 | x1,70 |
| 6 | x1,30 | x2,20 |

Bu değerlerde güvenilir kartın ortalaması x1,05, riskli kartınki x1,10’dur. Riskli kartın ortalamada da üstün olmaması için temel gücü daha düşük tutulmalıdır.

## Maç mekaniği

Her turda oyuncu bir kart ve o kartın bir hamlesini seçer, zar atılır ve hamlenin gerçek gücü zar katsayısıyla hesaplanır: gerçek güç = temel güç × zar katsayısı. Örnek: temel gücü 20 olan bir saldırı, zar katsayısı x1,25 ise 25 güçle gerçekleşir.

1. Boss’un niyeti ekranda görünür (hangi karta, ne kadar hasar).
2. Oyuncu elindeki kartlardan birini seçer.
3. Seçilen kartın 3 gücünden birini seçer.
4. Zar atılır ve kartın zar profiline göre katsayı uygulanır.
5. Hamle uygulanır. Sonra boss kendi hamlesini yapar.

- **Zarın rolü:** Zar hamlenin başarısını değil gücünü belirler. Düşük zarda hamle boşa gitmez, daha düşük etkiyle gerçekleşir.
- **Boss hedef seçimi:** Boss çoğu hamlesinde tek bir kartı hedefler ve hedefi önceden gösterir. Savunma, hedef kartı korumak için kullanılır. Bazı boss hamleleri tüm kartlara hasar verir.
- **Tur kazanma:** Boss’un canı bitince oyuncu bir sonraki arenaya geçer.
- **Tur kaybetme:** Tüm kartların canı bitince koşu sona erer.

## Boss tasarımı

Boss, oyuncunun kartlarıyla aynı yapıda büyük bir karttır ve her boss oyuncuya tek bir mekaniği öğretir ya da sınar.

- **Yapı:** Kendi canı, saldırı/savunma değerleri ve 3 hamlesi vardır. Oyuncu kartlarıyla aynı sistem kullanıldığı için ek kod gerekmez.
- **Farkı:** Büyük görsel ve boss’a özel bir kural (2-3 özellik).
- **Niyet gösterme:** Boss bir sonraki hamlesini ve hedef kartını önceden gösterir. Oyuncunun kararı buradan doğar.
- **Aşamalar:** Can yarıya inince boss yeni hamle ya da yeni kural kazanabilir.
- **İlk sürüm:** 6-8 boss. Normal düşman yok. İlgi görülürse boss’lar arasına 1-2 basit düşman (tek özellikli, düşük can) eklenir.

Örnek boss listesi (isimler ve kurallar taslaktır, zorluk sırasıyla):

| Boss | Öğrettiği mekanik |
| --- | --- |
| Taş Golem | Temel saldırı/savunma. Öğretici. |
| Kalkanlı Şövalye | Çok yüksek savunma. Yüksek zarlı riskli kartları öğretir. |
| Kumarbaz | Oyuncunun zarını yeniden attırabilir. Güvenilir kartların değerini öğretir. |
| Yenilenen Canavar | Her tur can yeniler. Patlayıcı hasar gerektirir. |
| Ayna | Oyuncunun son hamlesini kopyalar. Hamle sırasını önemli kılar. |
| Lanetçi | Düşük zar katsayılarını daha da düşürür. Dar aralıklı kartları öne çıkarır. |
| Saatçi | Belli bir tur sayısı içinde bitirilmezse oyuncu kaybeder. Risk almayı zorlar. |
| Final boss | Önceki mekaniklerin karışımı, aşamalı. |

## Koşu yapısı ve ilerleme

Bir koşu, sabit sıradaki arenaların boss’larını sırayla yenerek final boss’a ulaşmaktır. Kaybedilirse koşu başa döner, açılan kartlar kalır.

- **Başlangıç:** Oyuncu açılmış kartlardan 3 rastgele seçenek görtür ve birini seçer. Bu 3 kez tekrarlanır, deste 3 kart olur.
- **Boss sonrası:** 3 rastgele karttan 1’i seçilir. 1. boss sonrası deste 4, 2. boss sonrası 5 kart olur.
- **Deste doluyken:** Yeni kart ödülü gelirse eski bir kartın yerine geçer ya da geçilir.
- **Coin:** Her maçta coin kazanılır. Coinle kalıcı olarak yeni kart açılır ve açılan kartlar sonraki koşulardaki seçim havuzuna girer.
- **Kaybın anlamı:** Koşu sıfırlanır ama kalıcı açılımlar kalır, böylece her koşu bir ilerleme hissi bırakır.
- **İlk sürümde olmayanlar:** Boss arası dükkân, kart seviyesi, sandık ve tekrar düşen kart sistemi. Demo ilgi görürse sandık (ara sıra bonus) ve kart seviyesi eklenebilir.

## Ekran tasarımı

Maç ekranı üç bölgeden oluşur: üstte boss, ortada zar, altta oyuncunun kartları.

```text
+------------------------------------+
|  BOSS (büyük kart, can, özel kural)  |
|  Niyet: "Kart 2'ye 25 hasar"        |
+------------------------------------+
|                                    |
|              [ ZAR ]               |
|       zarın yanında katsayı (x1,5)  |
|                                    |
+------------------------------------+
|  [Kart 1]    [Kart 2]    [Kart 3]  |
|  can / zar   can / zar   can / zar |
|  profili     profili     profili   |
+------------------------------------+
|  Seçili kartın güçleri: [A] [B] [C] |
+------------------------------------+
```

- **Boss:** Üstte, büyük kart olarak. Canı, özel kuralı ve bir sonraki hamlesi (hedef kart ve hasar) hemen altında yazılır.
- **Zar:** Ekranın ortasında. Atılınca büyür ve katsayısı yanında gösterilir. Oyunun heyecan anı burasıdır.
- **Kartlar:** Altta yan yana. Her kartta can ve zar riski (güvenilir ya da riskli) küçük bir ikonla görünür; oyuncu zar atmadan riski görmelidir.
- **Hamle seçimi:** Kart seçilince kartın 3 gücü en altta belirir.
- **Sonuç:** Hasar ve iyileşme sayıları ilgili kartın üstünde çıkar.

## Tema ve renk paleti

Tema, karanlık bir kumarhane ya da gizemli bir oyun salonudur: kartlar eski tılsımlı kartlar, bosslar bu salonun “ev sahipleri”. Tema zar mekaniğine ve zaman döngüsü hikayesine uyar, yaygın fantastik (ejderha, şövalye) temalarından ayırt edicidir.

Koyu lacivert/mor zemin üstüne altın vurgu kullanılır. Renkler işlev taşır, böylece oyuncu ekrana bakınca ne olduğunu hemen anlar. Aşağıdaki kodlar öneridir:

| Kullanım | Renk | Kod |
| --- | --- | --- |
| Zemin | Derin lacivert-mor | #1B1030 |
| Kart/panel zemini | Koyu mor | #2C1B4D |
| Vurgu, zar, özel hamle | Altın | #E8B23A |
| Hasar, saldırı | Kırmızı | #D64545 |
| Savunma | Mavi | #4A90D9 |
| Can | Yeşil | #4CAF7A |
| Yazı | Açık krem | #F3E9D2 |

- **Zar profili ikonları:** Güvenilir kart için sakin, riskli kart için keskin bir işaret. Renk tek başına anlam taşımasın, ikon da olsun.
- **Boss:** Kendi arenasının rengine bir ton kayar ama altın vurgu sabit kalır.
- **Görsel üretim:** Tek bir çerçeve şablonu, sade ikonlar ve az animasyon. Görsel iş yükü en büyük risklerden biridir.

## İlk sürüm kapsamı ve geliştirme sırası

İlk sürüm bilerek küçük tutulur: aslı risk kod değil, görsel üretim, denge ve tanıtımdır.

| Konu | İlk sürüm |
| --- | --- |
| Boss | 6-8, her birine 2-3 özellik |
| Kart | 20-25 (3 hamleyle 60-75 hamle) |
| Kazanma koşulu | Can (boss canı sıfır = arena geçilir, tüm kart canları sıfır = koşu biter) |
| Başlangıç kartları | 3 rastgele seçenekten 1’ini seç, 3 kez tekrarla |
| Boss arası | Dükkân yok, 3 ödülün 1’ini seç |
| Kart seviyesi | Yok. Coin yalnızca yeni kart açar |
| Sandık | Yok |
| Hikaye | Boss başına 2-3 cümle ve tek final |
| Görsel | Tek çerçeve şablonu, sade ikonlar, az animasyon |
| Mobil | PC sürümü satıyorsa |

1. **Görselsiz prototip:** 1 boss, 3 kart, 9 hamle. 10 kişiden en az 6’sı kendiliğinden ikinci koşuya başlamıyorsa çekirdek mekaniği değiştir.
2. **3 boss’luk demo:** Steam sayfasını aç. İstek listesi büyümüyorsa içerik üretmeyi durdur, fikri ya da sunumu düzelt.
3. **Kalan içerik:** Yalnızca demo ilgi görürse üret.

Bu eşikler (10 kişiden 6’sı) tahmindir, sektör standardı değildir. Motor olarak çoklu platform destekleyen bir motor (Godot ya da Unity) seçilmeli ve arayüz basit tutulmalıdır; böylece mobil sonradan eklenebilir.

## Henüz kararlaştırılmamış konular

Prototipten önce aşağıdaki kuralların yazılması gerekir; özellikle ilk ikisi 60-75 hamlenin anlamını belirler.

- [ ] Saldırı ve savunma nasıl çarpışır? (saldırı eksi savunma mı, savunma tek tur mu kalıcı mı)
- [ ] Kart tekrar kullanımı: sınırsız mı, bekleme süreli mi, tek seferlik mi? Sınırsızsa oyuncu hep en iyi hamleyi basar.
- [ ] Tur yapısı: oyuncu ve boss sırayla mı oynar, yoksa aynı anda mı?
- [ ] Kaynak sistemi (enerji/mana) olacak mı? Yoksa güçlü hamlenin bedeli olmaz.
- [ ] Zar denge: riskli kart ortalamada da üstün kalıyor, temel güç nasıl dengelenecek?
- [ ] Köt zar serisi için yeniden atma jetonu ya da şans dengeleyici olacak mı?
- [ ] Başlangıç kartları sabit mi, açılan kartların havuzundan mı seçilecek?
- [ ] Kesin boss sayısı ve boss sırası.
- [ ] Hikaye çerçevesi (örn. zaman döngüsü: kaybedip başa dönmek hikayenin parçası).
