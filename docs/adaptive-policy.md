# AdaptiveRescuePolicy: adil telafi politikası

> **Yazarlık (dürüst not).** Bu politika, projenin ilk tasarım notunda (§4; bu depoda yer almaz, bkz. README) "asıl öneri" olarak açık bırakılmış bir parçaydı. Kuralın tasarımı, gövdenin yazımı, testleri ve bu belge yapay zekâ destekli geliştirmeyle, bir yapay zekâ modeli tarafından yapıldı. Başarısızlık ölçütü de aynı çalışmada, gövdeden ve koşudan önce yazılıp commit edildi.
>
> Bu belge kuralı ve gerekçesini anlatır; **hiçbir sonuç iddiası içermez**. Kohort sonucu ayrı yerdedir (`docs/results/cohort/cohort-report.md`, "Ölçüt kontrolü" bölümü) ve başarısızlık ölçütü koşudan önce `docs/owner-failure-criterion.md` dosyasına yazılmıştır.

## 1. Kural (sade dille)

Oyuncunun hamlesi bitti ve hedef tamamlanmadı. Politika şuna bakar:

1. **Kayıp anı mı?** Hedef tamamlanmışsa, hamle kalmışsa ya da bu denemede zaten telafi verildiyse: hiçbir şey verilmez.
2. **Kıl payı mı?** Hedefe 3 birimden (`NearMissUnits`) fazla kaldıysa: hiçbir şey verilmez ("kıl payı değil").
3. **Hedefin yarısından fazlası mı kaldı?** Öyleyse: hiçbir şey verilmez (ör. 4 birimlik hedefin 3'ü kalmışsa kıl payı sayılmaz).
4. **Ek hamle sayısı:** hedefe 1-2 birim kaldıysa +2, 3 birim kaldıysa +3 hamle.
5. **Ücretsiz mi, reklamlı mı?** Üç koşulun ÜÇÜ de doğruysa ücretsiz (`Free`):
   - oyuncunun hayal kırıklığı puanı eşikte ya da üstünde (`FrustrationScore >= 50`),
   - son 10 denemede verilen ücretsiz telafi sayısı sınırın altında (`FreeRescuesInWindow < 2`),
   - oyuncu **bu seviyede hiç ücretli devam almamış** (`PaidContinuesOnLevel == 0`).

   Biri bile tutmazsa aynı ek hamle **reklam karşılığı** (`RewardedAd`) sunulur.

Ücretli devam hiçbir durumda kaldırılmaz (o, oturum akışının sabit adımıdır; politika ona dokunamaz). Kural deterministiktir: aynı bağlam her zaman aynı teklifi verir; rastgelelik, saat ya da gizli ayar yoktur.

Gövde 10 satırdır: `Assets/SweetSpot/Core/Rescue/AdaptiveRescuePolicy.cs`. Ortak "kayıp anı" kuralı referans politikalarla aynı yerden gelir (`RescueRules.IsLossMoment`); iç mantık kopyası yoktur.

## 2. Altı rehber soruya cevaplar (ilk tasarım notu §4)

### 2.1 Ücretsiz telafi, ödemeyecek ve bırakmak üzere olan oyuncuyu mu tutar, ödeyecek oyuncunun ödeme anını mı yer? Hangi alan ikisini ayırır?

İkisini de yapabilir; politikanın bütün amacı bu ikisini ayırmaya çalışmaktır. Bağlamda bunu ayırmaya yarayan iki alan var:

- `FrustrationScore` (üst üste kayıp ve kıl payı birikimi): "bırakmak üzere" sinyalinin vekili.
- `PaidContinuesOnLevel`: bu seviyede ücretli devam almış oyuncu, en azından bu seviyede ödeme isteği göstermiştir. Ona ücretsiz hamle vermek, büyük olasılıkla yine ödeyeceği anı bedavaya çevirmek olur. Bu yüzden ona ücretsiz değil reklamlı telafi sunulur.

Sınır: bu alan yalnız **bu seviyedeki** ödemeyi görür; oyuncunun genel ödeme geçmişini görmez (bkz. §3).

### 2.2 Ne zaman Free, ne zaman RewardedAd? Reklam teklifi hangi oyuncuda ceza gibi hissettirir?

- **Free:** kıl payı + hayal kırıklığı eşiği aşılmış + pencerede hak var + bu seviyede ödeme yok. Yani "zorlanıyor, gitmek üzere ve zaten ödemiyor" oyuncu.
- **RewardedAd:** kıl payı ama yukarıdakilerden biri eksik: hayal kırıklığı düşük (oyuncu henüz bunalmamış), pencere dolu (son 10 denemede 2 ücretsiz telafi almış) ya da bu seviyede ödeme yapmış.

Reklam teklifi en çok **bunalmış ama ücretsiz hakkını doldurmuş** oyuncuda ceza gibi hissettirebilir ("yine mi reklam?"). Bunu hafifletmek için reklam teklifi her zaman isteğe bağlıdır, ücretli devam yine sunulur ve teklif metni suçlayıcı değil, yalnız durumu söyler. Ödeme yapmış oyuncuya reklam sunmak da bir risk: "para verdim, şimdi reklam mı?" hissi. Bu risk simülasyonda modellenmiyor (reklam kabulü sabit `p_ad`); açık sorudur.

### 2.3 Kıl payını oran mı, mutlak birim mi tanımlarsın? Neden?

**Mutlak birim** (`RemainingGoalUnits <= 3`), artı bir güvenlik kuralı: hedefin yarısından fazlası kalmışsa kıl payı sayılmaz.

- Oran (`kalan / toplam`) tanımı `TotalGoalUnits` ile bölmeyi gerektirir; ilk tasarım notu bunu bir tuzak olarak sayar: hedef türlerinin birimleri eşit değildir ve dev hedeflerde oran anlamsızlaşır (1 000 000 birimlik hedefte %1 = 10 000 birim).
- Mutlak birim oyuncunun ekranda gördüğüyle aynıdır: "hedefe 2 kaldı". Oyuncu kuralı kendisi doğrulayabilir.
- Yarı kuralı küçük hedeflerdeki saçmalığı engeller (4 birimlik hedefte 3 kalmışsa bu "kıl payı" değildir). Karşılaştırma tamsayıyla ve taşmaya karşı `long` ile yapılır, bölme yoktur.

Ek hamle de aynı mutlak ölçüyle seçilir (1-2 birim: +2, 3 birim: +3), en çok 3'tür (`MaxExtraMoves = 5` sınırının altında) ve deneme ya da kayıp sayısıyla **büyümez** (tuzak: "deneme sayısıyla sınırsız artan telafi ücretli devamı yer").

### 2.4 Hayal kırıklığı eşiğini neye bağlarsın: üst üste kayıp mı, kıl payı birikimi mi?

İkisine birden, ama politika bunu kendisi hesaplamaz: `FrustrationScore` oyunun sinyal katmanından gelir (`LossStreakSignals`: `min(100, 25·üstÜsteKayıp + 10·penceredekiKılPayıKayıp)`). Eşik 50'dir (`RescueLimits.FrustrationThreshold`). Bu sayılar VARSAYIM'dır; örneğin 2 üst üste kayıp tek başına eşiğe ulaşır, 1 kayıp + 3 kıl payı da ulaşır. Politika eşiği kendi içinde değiştirmez; böylece sinyal katmanı gerçek analitikle değiştirildiğinde politika aynı kalır.

### 2.5 Oyuncu Reason'ı okuyunca "hak ettim" mi, "acındım" mı hisseder?

Hedeflenen "hak ettim / kural belli" hissidir. Metinler yalnız gerçek koşulları söyler:

- Ücretsiz: `"3 kayıp üst üste; hedefe 2 kaldı: ücretsiz +2 hamle"`. Oyuncuya neden şimdi verildiğini (zorlandığını ve çok yaklaştığını) açıkça söyler; "şanslısın" ya da sürpriz ödül dili yoktur (değişken ödül anti-hedeftir).
- Reklam: `"Hedefe 2 kaldı: reklam izle, +2 hamle"`. Neden ücretsiz verilmediği oyuncuya söylenmez (ör. "bu seviyede ödeme yaptın" demek suçlayıcı ve gözetleyici hissettirir); karar log'da `Kind` ve bağlam alanlarıyla izlenebilir.
- Reddetme (yalnız log): `"hedefe 4 kaldı: kıl payı değil"`, `"hedefin yarısından fazlası kaldı"`, `"hedef tamamlandı"`, `"hamle henüz bitmedi"`, `"bu denemede telafi zaten verildi"`.

"Acındım" riski "3 kayıp üst üste" ifadesinde var. Bu bir tercih: kuralı görünür kılmak, gizli bir "acıma" ayarından daha dürüsttür. Gerçek oyuncu tepkisi ölçülmedi.

### 2.6 Kohortta hangi sonucu görürsen politikayı başarısız sayarsın?

Koşudan önce `docs/owner-failure-criterion.md` dosyasına yazıldı ve commit edildi (bu belgeden ve gövdeden önceki commit). Özeti:

- **(a)** Herhangi bir matris senaryosunda, ısı haritası hücresinde ya da tek eksen noktasında ARPDAU proxy ya da D7, None'a göre aralığı sıfırı dışlayarak gerideyse: KISMİ BAŞARISIZ.
- **(b)** Orta senaryoda ARPDAU proxy, D7 ve D1'in hiçbiri None'a göre sıfırı dışlayarak önde değilse: BAŞARISIZ.
- **(c)** Isı haritasında ya da matriste en az bir Çatışma hücresi varsa: KISMİ BAŞARISIZ.
- **(d)** Orta senaryoda hem ARPDAU proxy hem D7, RewardedAd'e göre sıfırı dışlayarak gerideyse: BAŞARISIZ.
- **BAŞARILI** ancak hiçbiri tetiklenmez ve orta senaryoda hayal kırıklığı sıklığı None'a göre sıfırı dışlayarak düşükse.

Kontrol kohort raporunda kodla üretilir. Politika sonuçtan sonra ayarlanmaz; ayarlama yeni bir deney sayılır (yeni EK NOTU, yeni koşu, eski sonuç silinmez).

## 3. Bilinen sınırlar

- **Ödeyen oyuncu sinyali zayıf.** `PaidContinuesOnLevel` yalnız bu seviyedeki ücretli devamları sayar ve seviye kazanılınca sıfırlanır. Oyuncunun genel harcama geçmişi, mağaza alımları ya da "ödeme olasılığı" bağlamda yoktur. Bu yüzden "ödeyecek oyuncu" ayrımı kabadır: bu seviyede henüz ödememiş ama ödeyecek oyuncu da ücretsiz telafi alabilir.
- **Simülasyondaki karşılığı daha da sınırlı.** Kohort modelinde ücretli devam olasılığı (`b_near`, `b_far`) oyuncudan bağımsız sabittir; "ödeyen oyuncu tipi" yoktur. Politika bu yüzden kohortta "ödeme anını korumayı" yalnız aynı seviyede daha önce ödeme yapılmış denemelerde gösterebilir.
- **Parametreler VARSAYIM.** Eşik (50), pencere (10 deneme, 2 ücretsiz), kıl payı (3 birim), ek hamle (2-3), sinyal katsayıları (25, 10): hepsi kaynaksız varsayımdır; tahmin değildir.
- **Hedef birimleri eşit değil.** "Hedefe 2 kaldı" farklı hedef türlerinde farklı zorluktadır; mutlak birim bunu düzeltmez, yalnız oyuncunun gördüğüyle tutarlı kalır.
- **Reklam tepkisi modellenmedi.** Ödeme yapmış ya da bunalmış oyuncunun reklam teklifine olumsuz tepkisi kohortta yoktur (reklam kabulü sabit olasılık).
- **Simülasyon.** Bot gerçek oyuncu değildir; ücretsiz telafinin her zaman kabul edildiği varsayılır. Gerçek karar için gerçek oyuncularla A/B testi gerekir.
- **Reason metni ve hayal kırıklığı kaynağı.** Ücretsiz teklifin metni her zaman "N kayıp üst üste" der (`ConsecutiveLossesOverall`). Oysa hayal kırıklığı puanı kıl payı birikiminden de gelebilir (ör. 1 kayıp + 3 kıl payı kayıp eşiğe ulaşır); bu durumda "1 kayıp üst üste" metni garip okunabilir ve ücretsiz teklifin asıl nedenini tam söylemez. Kod bu turda değiştirilmedi; bilinen sınırdır.

### 3.1 Yapısal geçerlilik tehdidi: RewardedAd ile örtüşme

- Adaptive'in reklam dalı, RewardedAd politikasıyla neredeyse aynıdır: kıl payı kayıpta ücretsiz dalın koşullarından biri eksikse (hayal kırıklığı eşiğin altında, pencere dolu ya da bu seviyede ödeme yapılmış) `RewardedAd(N)` sunulur. RewardedAd ise her kıl payı kayıpta `RewardedAd(3)` sunar. İki politika yalnız ücretsiz dalın verildiği denemelerde, yarı kuralında ve N'de (2 ya da 3) ayrışır.
- Ölçüt (`docs/owner-failure-criterion.md`) yazılırken RewardedAd'in önceki koşudaki güçlü sonucu (ARPDAU proxy'de çoğu bölgede None'un önünde, geride bölgesi yok) biliniyordu. Bu örtüşme yüzünden (b) "None'a göre bir şey kazandırıyor mu" ve (d) "RewardedAd'den her iki eksende kötü mü" ölçütlerinin geçilmesi yapısal olarak KOLAYDI: Adaptive'in gelir ve tutma davranışının büyük kısmı RewardedAd'den miras kalır.
- Bu yüzden raporun "BAŞARILI" genel sonucu, Adaptive'in RewardedAd'den ayrıştığı anlamına GELMEZ. Raporun §1.6 (d) dayanağı da bunu gösterir: orta senaryoda Adaptive, gelir ve tutma bakımından RewardedAd'den ayırt edilemiyor (iki fark da belirsiz). Rapordaki kodla üretilmiş §1.6 cümlesi koşu tekrarı gerektireceği için değiştirilmedi; §1.6 (d) satırı bu notla ve hipotez dosyasındaki EK NOTU 6 ile birlikte okunmalıdır.
- Adaptive'in RewardedAd'e göre tek ayırt edici katkısı, ücretsiz dalın kime verildiği (bunalmış, pencerede hakkı olan, bu seviyede ödeme yapmamış oyuncu) ve buna bağlı hayal kırıklığı eksenidir. Bu katkı ayrıca ve temkinli okunmalıdır: başarı koşulu yalnız None'a göre hayal kırıklığı farkına bakar, RewardedAd'e göre değil; ayrıca bu ölçütler aynı koşuda tek bir önceden kayıtlı karşılaştırma değildir ve aralıklar çoklu karşılaştırma için düzeltilmemiştir.

## 4. Testler

`Assets/SweetSpot/Tests/Core/Rescue/AdaptiveRescuePolicyTests.cs`: ilk tasarım notunun T1-T11, O1, O2 ölçütleri ve olumsuz sözleşme testleri (değiştirilmeden; sınıf düzeyindeki `[Explicit]` kaldırıldı) ve her karar dalı için tam teklifi (`Kind`, `ExtraMoves`, `Reason`) sınayan `Rule_` testleri: Free; ödeme yapmış oyuncuya RewardedAd; hayal kırıklığı düşük oyuncuya RewardedAd; pencere dolu oyuncuya RewardedAd; kıl payı sınırı (3) dahil; uzak kayıpta, hedefin yarısından fazlası kalmışken, kazanılmışken, hamle varken ve aynı denemede ikinci kez reddetme; telafinin deneme/kayıp sayısıyla büyümemesi; dev hedefte bölme olmaması. Her kural koşulu elle mutantla sınandı: koşul kaldırılınca ya da değiştirilince en az bir test kırmızıya döndü, sonra geri alındı.
