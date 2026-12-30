# Hikaye

Durum (30 Ara 2026): **iskelet, kahraman hikayeleri ve finaller onaylandı. Boss konuşmaları oyunda, metinleri taslak. Gerisi henüz oyunda yok.**

Kesinlik düzeyi: İskelet ve Kahramanlar **Established**, Boss konuşmaları **Provisional**.

## İskelet

Ana kötü **Salonun Sahibi**. İnsanları masaya oturtur, zar attırır ve kazanır. 6 kahramanın her birinden bir şey çaldı ve herkesin kendi intikamı var. Yolu 7 boss kesiyor. Her koşuda bir takım yola çıkar, yenilirse baştan denenir. Sahip yenilince oyun biter.

Kahramanların kart olarak görünmesi yalnız gösterim şeklidir, hikayede açıklanmaz.

**Açılış metni:** Salonun Sahibi hiç kaybetmedi. Altı kişiden altı şey kazandı. Bu gece hepsini geri istiyorlar.

## Kahramanlar

Hikaye metni ana menüdeki **Kartlar** bölümünde, kahramanın canı, zarı ve güçleriyle birlikte görünür. Final metni son boss yenilince, yalnız o koşuda takımda olan kahramanlar için gösterilir.

| Kahraman | Çalınan | Hikaye metni | Final metni |
| --- | --- | --- | --- |
| Şövalye | Koruduğu kral | Kralının önünde duramadı. Artık her darbenin önünde duruyor. | Kralının önünde yeniden diz çöker. |
| Elf | Ormanı | Tek zarla bütün orman küle döndü. Geriye bir sarmaşık kaldı. | İlk filiz topraktan çıkar. |
| Soytarı | Gülüşü | Herkesi güldürürdü. Şimdi gülen yalnız maskesi. | Maskesini çıkarır ve güler. |
| Büyücü | Anıları | Büyülerini hatırlıyor, kime öğrettiğini hatırlamıyor. | Unuttuğu isimleri tek tek söyler. |
| Cadı | Kardeşi | Sahip'e ilk laneti o gün okudu. Tutana kadar okuyacak. | Kardeşi kapıda bekliyordur. |
| Barbar | Kabilesi | Kabilesinden bir tek o kaldı. Kaybedecek bir şeyi yok. | Ateşin başında yine kalabalık vardır. |

**Final açılışı:** Salonun Sahibi ilk kez kaybetti.

## Boss konuşmaları

Her boss, savaşı başlamadan önce takımı birkaç cümleyle tehdit eder. Sonra ilk tur başlar. Boss savaşta bir daha konuşmaz.

### Ekran

```text
+--------------------------------------------------+
|                                                  |
|   (masa arkada, karartılmış)            [ BOSS ] |
|                                         [büyük ] |
|                                       [Boss adı] |
| +----------------------------------------------+ |
| | Boss'un sözleri                              | |
| |                       Devam etmek için tıkla | |
| +----------------------------------------------+ |
+--------------------------------------------------+
```

- Boss'un büyük resmi sağda, sözleri altta geniş bir panelde. Boss'un adı resmin altında, panelin üst kenarında bir şeritte.
- Kartlar masaya geldikten sonra açılır. Sözler harf harf akar (saniyede 35 harf).
- Ekranın herhangi bir yerine ilk tıklama metni tamamlar, ikincisi konuşmayı kapatır ve tur başlar. Ayrı "Geç" düğmesi yok.
- Oyundaki metinler `Assets/Data` içindeki boss dosyalarında, `speech` alanında.
- Yerleşim kullanıcının gönderdiği örnek ekrandan alındı. Renk, yazı tipi ve çerçeve oyunun gotik stilinde kalır.

### Metinler (taslak)

Her konuşma en fazla 120 karakterdir, panele tek seferde sığar.

| # | Boss | Sözleri |
| --- | --- | --- |
| 1 | Taş Golem | Bu kapıdan altı kişi geçti. Altısı da eksik döndü. Dönün, yoksa taşın altında kalırsınız. |
| 2 | Kalkanlı Şövalye | Ben de bir zamanlar onu yenmeye geldim. Şimdi kapısını ben tutuyorum. Bu kalkan çok kahraman gömdü. |
| 3 | Kumarbaz | Zarımı açık atarım, saklayacak bir şeyim yok. Kaybedersem sizin canınızdan öderim. Hadi, önce kim batmak ister? |
| 4 | Yenilenen Canavar | Sırtımdaki her mızrağın bir sahibi vardı. Hepsini yedim. Benim yaram kapanır, sizinki kapanmayacak. |
| 5 | Ayna | Ne güzel, ben geldim. Her darbenizi tanıyorum, çünkü hepsi artık benim. Bakalım kendinize dayanabilecek misiniz? |
| 6 | Lanetçi | Birer sikke alın, benden. Bedelini hemen istemem. Zarınız her düştüğünde biraz biraz alırım. |
| 7 | Saatçi | On iki saatiniz var. Çan çaldığında hâlâ buradaysanız, sonsuza dek burada kalırsınız. |
| 8 | Salonun Sahibi | Altınızı da hatırlıyorum. Neyinizi aldığımı da. Oturun, bir el daha oynayalım. Bu sefer canınıza. |

### Açık

- "Bir kere", her koşuda bir kere mi, yoksa oyunda yalnız ilk karşılaşmada mı? Şimdilik her koşuda bir kere sayılıyor.
