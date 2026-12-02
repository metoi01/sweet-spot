# Seviye biçimi (`.level.txt`) ve ilk seviye seti

Tarih: 2026-11-29 · Paket (c) · Kaynak: ilk tasarım notu (bu depoda yer almaz; bkz. README) §3 (seviye biçimi), §2 (Açık Dolum), §5 (deney düzeni), §7 (paket c), §11.1 (seviye ritmi); gerçek davranış: `Assets/SweetSpot/Core/**` (paket a).

**Durum ve dürüstlük notu.** Bu belge, çekirdekteki gerçek `LevelTextParser`, `DefaultPieces`, `GameSession` ve `GravityResolver` kodu okunarak **gerçeğe göre düzeltildi**. Etiketler: **DOĞRULANDI: dosya:satır** = çekirdek kodundan okundu (yol `Assets/SweetSpot/Core/` altındadır); **TASARIM** = ilk tasarım notundan gelir; **VARSAYIM** = tahmin. Seviye setindeki hiçbir sayı ölçüm değildir: botlar (paket b) henüz koşmadı. `tier` alanı **tasarım niyetidir**, ölçülmüş zorluk değildir; `moves` ve hedef adetleri gerekçeli tahminlerdir ("ölçülmedi").

---

## 1. Dosya adı ve sıra

- Konum: `Assets/SweetSpot/Levels/`. Dosya adı `NN.level.txt` (iki haneli, sıfır dolgulu), `NN` = `id` alanı. (Unity bu klasörü açınca her dosya için `.meta` üretir.)
- Oyun sırası = dosya adının sıralı (ordinal) sırası: `01`, `02`, ... `10`. Çekirdek sırayı belirlemez; sıra kararı yükleyiciye (görünüm, bot koşucusu) aittir. Bu sette dosya adı sırası ile `id` sırası aynıdır ve testle denetlenir.
- Kodlama: UTF-8; BOM okunur (**DOĞRULANDI: Levels/LevelTextParser.cs:52**), satır sonu `\n` ya da `\r\n` (**DOĞRULANDI: :51**). Bu sette BOM yoktur, satır sonu LF'dir (Windows'ta git `autocrlf` çalışma kopyasını CRLF yapabilir; parser için fark etmez).

## 2. Dosya yapısı

Satır tabanlı; önce başlık alanları, sonra `grid:` ve ızgara satırları. Bu setteki her dosya alanları şu sırayla yazar:

```
id: <iki haneli kimlik>
tier: <easy|normal|hard>   # tasarım niyeti; ölçülmüş zorluk DEĞİL (bot henüz koşmadı)
moves: <tamsayı>
continue: <tamsayı>
colors: <tamsayı>
preview: <tamsayı>
goal: <hedef>
goal: <hedef>            (isteğe bağlı ikinci hedef)
grid:
<satır 1: 9 işaret, boşlukla ayrılmış>
...
<satır 9>
```

- Alan sırası serbesttir; parser her satırı anahtarına göre okur (**DOĞRULANDI: LevelTextParser.cs:72-119**). Bu set tek tip olsun diye aynı sırayı kullanır.
- Anahtarlar büyük-küçük harfe duyarsızdır (`ToLowerInvariant`, **:69**); alan değerleri (`id` hariç) de küçük harfe çevrilerek karşılaştırılır (`tier`, hedef fiili). Ayrıştırma `CultureInfo.InvariantCulture` ve ordinal karşılaştırmayla yapılır; `tr-TR` altında sonuç aynıdır (test: §13).

## 3. Alanlar

| Alan | Anlam | Değer | Zorunlu / varsayılan (DOĞRULANDI) |
|---|---|---|---|
| `id` | Seviye kimliği; CSV raporlarında `level` | boş olmayan metin; baştaki sıfır korunur | Zorunlu (:123) |
| `tier` | Tasarımcının niyeti. **Ölçülmüş zorluk değildir.** Ritim kuralı için (ardışık iki `hard` yok) | `easy` \| `normal` \| `hard` (büyük-küçük harf farketmez) | İsteğe bağlı; yoksa `normal` (:36, :165-172). Bu set hep yazar |
| `moves` | Asıl hamle sayısı | tamsayı >= 1 (:87) | Zorunlu (:124) |
| `continue` | Ücretli devamın verdiği ek hamle `N`; `0` = devam sunulmaz | tamsayı >= 0 (:92) | İsteğe bağlı; yoksa 5 (`DefaultContinueMoves`, :19). Bu setin hepsi açıkça 5 yazar: seviyeler arası fark karıştırıcı değişken olmasın |
| `colors` | Rastgele (`.`) taşların renk sayısı; renkler kayıttaki ilk `colors` renktir | tamsayı, 3 (`MinColors`, Levels/LevelDefinition.cs:24) ile kayıtlı renk sayısı arası; **varsayılan kayıtla en çok 5** (LevelTextParser.cs:98-99; Pieces/DefaultPieces.cs:45-49) | Zorunlu (:125). Bu sette 4 ya da 5 |
| `preview` | Açık Dolum önizleme derinliği `P`; `0` = mekanik kapalı | tamsayı 0..5 (`MaxPreview`, LevelDefinition.cs:29; LevelTextParser.cs:104-106) | İsteğe bağlı; yoksa 2 (`DefaultPreview`, LevelDefinition.cs:27). Bu sette 2 ya da 0, hep açıkça yazılır |
| `goal` | Hedef; birden çok satır olabilir (§4) | `collect <renk> <adet>` ya da `clear <engel> <adet>` | En az bir satır (:126) |
| `grid` | Izgara başlığı (satırda değer olmamalı, :113); sonraki satırlar ızgaradır (§5) | satırlar | Zorunlu (:127), en az bir ızgara satırı (:128) |

Bot deneyi (belge §5) her seviyeyi önizleme açık ve kapalı koşar; botun dosyadaki `preview` değerinin üstüne yazıp yazmayacağını paket (b) belirler (burada doğrulanamadı).

## 4. Hedefler

Her `goal:` satırı bir hedeftir; **tüm hedefler tamamlanınca seviye kazanılır** (**DOĞRULANDI: Goals/GoalTracker.cs:55-66** `IsComplete` her hedefi ister; Session/GameSession.cs:571 `goals.IsComplete` ise `Won`). Kalan birim toplamı `RemainingUnits` hedeflerin kalanlarının toplamıdır (GoalTracker.cs:45-53).

| Biçim | Anlam | Örnek |
|---|---|---|
| `goal: collect <renk> <adet>` | Eşleşmede yok olan `<renk>` taşlarını say; `<adet>` kadarı hedeftir (`CollectColorGoal`) | `goal: collect red 18` |
| `goal: clear <engel> <adet>` | Yok olan `<engel>` taşlarını say (`ClearBlockerGoal`; `<adet>` engel yok olunca birer artar) | `goal: clear box 6` |

Biçim: tam üç sözcük, fiil `collect` ya da `clear` (LevelTextParser.cs:176-183). Taş adı `PieceRegistry` kimliğidir (`TryGetById`, :186); `collect` renkli taş ister, `clear` renksiz (engel) taş ister (:189-192); adet >= 1 (:194). `collect` hedefindeki renk `colors` ile oyunda olmalıdır: renk kimliği `colors`'tan küçük olmalı (:136-137).

**Renk adları ve sırası (DOĞRULANDI: Pieces/DefaultPieces.cs:45-49):** renk kimliği 0..4 sırasıyla `red`, `green`, `blue`, `yellow`, `purple` (ızgara harfleri `R`, `G`, `U`, `Y`, `P`). `colors: N` ilk N rengi açar: `colors: 4` iken `purple` ve `colors: 5` olmadan `purple` geçersizdir; `yellow` için en az `colors: 4` gerekir. Altıncı renk yok ve eklenmeyecek (tasarım kararı, 2026-11-29); `orange` gibi adlar bilinmeyen taş adı hatasıdır.

**Kutu:** kimlik `box`, harf `B`, 1 can, düşmez, takas edilemez (DefaultPieces.cs:50: `MaxHp = 1`, `FallsWithGravity = false`, `Swappable = false`). Yani **bir kutu, komşu hücrelerinden biri bir eşleşmeye girdiğinde ya da bir roket vurduğunda yok olur** (Pieces/Behaviors/BlockerBehavior.cs:17-35; GameSession.cs:447-470, bir adımda en çok bir kez hasar). Çok canlı engel (örn. `Crate`) yalnız test derlemesinde var (belge §6).

**Hedef birimleri karşılaştırılamaz** (belge §9 risk 4): "12 kırmızı topla" ile "4 kutu temizle" aynı ağırlıkta değildir. Aşağıdaki "hedef/hamle" oranı yalnız aynı türdeki hedefleri kabaca kıyaslamak içindir.

## 5. Izgara ve işaretler

`grid:` satırından sonra, dosyanın sonuna kadar her boş olmayan satır bir ızgara satırıdır; ızgara içindeki boş satırlar yok sayılır (LevelTextParser.cs:54-61). Bu sette ızgara **9 sütun x 9 satır**dır (belge örneği 9 sütun gösterir; satır sayısını belge vermez: 9 seçildi, VARSAYIM). Satır uzunlukları aynı olmalıdır (:202-204). Hücreler **boşluk ya da sekmeyle** ayrılmış tek karakterdir (:200, :208); çoklu boşluk hata değildir (bu sette hep tek boşluk). **Ilk satır tahtanın üstüdür; son satır zemindir (DOĞRULANDI:** parser satırları sırayla `row = 0, 1, ...` yazar, :58-59; `Rules/GravityResolver.cs:38-39` zemini `Height - 1` sayar; dolum `GameSession.cs:486` alttan yukarı gider).

| İşaret | Anlam | Kaynak (DOĞRULANDI) |
|---|---|---|
| `.` | Rastgele renkli taş. Başlangıç değeri seviye dosyasında yoktur: başlangıç tahtası tohumdan, ayrı `Initial` akışıyla, soldaki/üstteki iki taşla üçlü oluşturmayacak renkten seçilir; hazır eşleşme yok ve en az bir geçerli hamle olana dek en çok 1000 deneme yapılır, olmazsa `InvalidOperationException` (Session/GameSession.cs:303-340) | PieceRegistry.RandomGlyph |
| `#` | Delik: oyun alanı dışı hücre; yerçekimi ve dolumda sınırdır (§8) | PieceRegistry.HoleGlyph |
| `B` | Kutu engeli (`box`) | Pieces/DefaultPieces.cs:32,50 |
| `R` `G` `U` `Y` `P` | Sabit renkli taş (red, green, **blue = U**, yellow, purple); `colors` dışındaki bir rengi yazmak oturum kurulumunda hata vermez ama oyunda rengi yoktur: bu sette **kullanılmaz** (test: §13 madde vi) | DefaultPieces.cs:27-31 |
| `H` `V` | Yatay / dikey roket (booster); bu sette kullanılmaz | DefaultPieces.cs:33-34 |
| başka harf | Kayıtta yoksa **satır numaralı hata**: `satır N: bilinmeyen harf 'Q'` (LevelTextParser.cs:222-223). Harf büyük-küçük harfe duyarlıdır (`r` ≠ `R`) | |

Seviye dosyası hücrelere hazır renk yazmaz (`.` yeterli); tahta dolumu `Hash(seed, sütun, sıra)` ile sütun bazlı yapılır (belge §2).

## 6. Yorumlar ve boşluklar

**DOĞRULANDI (LevelTextParser.cs:54-65, :63-64):**

- `grid:` satırından **önce** her yerde `#` satır sonuna kadar yorumdur: değer satırlarının sonunda (`tier: easy   # ...`) ve tam yorum satırı olarak (`# başlık`). Boş satırlar yok sayılır.
- `grid:` satırından **sonra** `#` daima deliktir; ızgarada yorum yoktur ve ızgara içindeki boş satırlar yok sayılır.
- Bu set yorumu yalnız `tier:` satırının sonunda kullanır (tasarım niyeti uyarısı); tam yorum satırı ve boş satır kullanılmaz (zorunlu değil, sadelik).

## 7. Hata durumları

Her hata `LevelParseException` olarak, mesajı `satır N: ...` ile başlayan ve `Line` özelliğinde 1 tabanlı satır numarası taşıyan bir istisnadır (Levels/LevelParseException.cs). **DOĞRULANDI** (LevelTextParser.cs):

| Durum | Hata satırı |
|---|---|
| `anahtar: değer` biçimi yok (iki nokta yok) | o satır (:68) |
| bilinmeyen alan adı | o satır (:118) |
| aynı alan ikinci kez (`goal` hariç) | ikinci satır (:149-153) |
| `id` boş | o satır (:76) |
| `tier` easy/normal/hard dışı | o satır (:171) |
| sayısal alan işaretsiz tamsayı değil ya da alt sınırın altında (`moves < 1`, `colors < 3`, `continue < 0`, `preview < 0`) | o satır (:155-163) |
| `colors` kayıtlı renk sayısından büyük (varsayılan: 6 ve üstü) | o satır (:98-99) |
| `preview` > 5 | o satır (:105-106) |
| `goal` biçimi bozuk, fiil bilinmiyor, taş adı bilinmiyor, `collect`'e renksiz / `clear`'a renkli taş, adet < 1 | o satır (:176-194) |
| `collect` hedefi `colors` dışında bir renkte | hedef satırı (:136-137) |
| ızgarada bilinmeyen harf | o ızgara satırı (:223) |
| ızgara satırı genişliği ilk satırdan farklı | o satır (:202-204) |
| hücre tek karakter değil | o satır (:208-209) |
| zorunlu alan eksik: `id`, `moves`, `colors`, `goal`, `grid` | dosyanın son satırı (:122-127) |
| `grid:` var ama ızgara satırı yok | `grid:` satırı (:128) |
| `grid:` satırında değer var | o satır (:113) |

Aynı `Glyph`/`Id` ikinci kez kaydedilirse **kayıt anında** `ArgumentException` (Pieces/PieceRegistry.cs:45-48); parser'a ulaşmaz.

Parser'ın **denetlemediği**, bu yüzden seviye yazarının ve `Tests/Levels` testlerinin denetlediği şeyler: `clear` adedinin ızgaradaki engel sayısını aşmaması (aşarsa seviye kazanılamaz; parser hata vermez); ızgara boyutunun 9 x 9 olması; delik/kutu yerleşiminin bölünmeye yol açmaması; ardışık `hard` olmaması. Oturum kurulumunda (`GameSession` kurucusu) `colors` kayıtlı renk sayısını aşarsa ve ızgara kayıtta olmayan tür içerirse hata verir (GameSession.cs:77-86).

## 8. Yerleşim kuralları (bu seti kuran) ve çekirdeğin gerçek davranışı

**Gerçek davranış (DOĞRULANDI):**

- **Yerçekimi** (Rules/GravityResolver.cs:36-58): her sütun alttan yukarı taranır; **delik ve düşmeyen taş (kutu) sınırdır**, üstündeki taşlar onun altına geçemez; düşen taşlar sınırın üstünde kayar.
- **Dolum** (GameSession.cs:484-495): her sütunda **bütün boş hücreler** (sınırın altındakiler dahil) alttan yukarı sütunun kendi kuyruğundan doldurulur. Yani bir kutu ya da delik sütunun ortasında olsa bile altındaki hücreler dolum alır; çekirdek bu yerleşimlerde "dolmayan hücre" bırakmaz.
- **Başlangıç tahtası** (:303-340): hazır eşleşmesiz ve en az bir geçerli hamleli; olmazsa kurucu istisna verir. **Hamle kalmazsa** deterministik karıştırma (:578-583).

**Bu setin kuralları** (parser kuralı değil; testlerle denetlenir):

1. **Izgara boyutu sabit:** her seviye 9 x 9.
2. **Alttan başlayan statik blok (muhafazakâr yerleşim).** Bir sütunda `#` ve `B` hücreleri yalnız **alttan başlayan sürekli bir blok** oluşturur; üstlerinde yalnız `.` vardır. Çekirdek sütun ortasındaki engellerin altını da doldurduğu için bu **zorunlu değildir**; kural, hem yerçekimi sınırının hem dolumun hiçbir sürpriz üretmemesi (zemin gibi çalışması) ve görünümde (paket d) doğal görünmesi için tutuldu. Kutular yok olunca üstündeki taşlar o hücreye düşer (yerçekimi), yani seviye yerleşimi yerçekimiyle çelişmez.
3. **Bağlılık:** `.` hücreleri dört komşulukla **tek parça** olmalıdır; delikler ve kutular tahtayı bölmez.
4. **Oynanabilirlik:** en az 60 `.` hücresi ve en az 100 yan yana `.` çifti. Bu sette en küçük değerler 68 hücre ve 115 çifttir (seviye 10).
5. **Hedef kazanılabilirliği:** `clear box N` için `N` <= ızgaradaki `B` sayısı. Kutu dolumla geri gelmez.
6. **Renk kuralı:** `colors` 4 ya da 5; `collect` yalnız etkin renkleri adlandırır; sabit renk harfi (`R G U Y P`) kullanılmaz.
7. **Ritim:** hiçbir iki ardışık seviye `tier: hard` değildir (belge §7 testi ve §11.1 "seviye ritmi").

## 9. İlk set: 10 seviye

Sıra: kolay giriş (01) → öğretici (02: kutu) → orta/zor dalgalanması. `tier` dizisi: **easy, easy, normal, hard, easy, normal, hard, normal, easy, hard**. "Hedef/hamle" = hedef adedi / `moves` (hesap; ölçüm değil). "Hücre" = `.` hücresi sayısı. Renk sayısı en çok 5'tir (6. renk eklenmeyecek).

| id | tier (niyet) | Renk | Hamle | Önizleme | Hedefler | Hedef/hamle | Hücre / kutu / delik | Tasarım gerekçesi (ölçülmedi) |
|---|---|---|---|---|---|---|---|---|
| 01 | easy | 4 | 25 | 2 | collect red 12 | 0,48 | 81 / 0 / 0 | Tam 9x9, tek hedef, en az renk, bol hamle: hedef ve önizlemeyi tanıtır. |
| 02 | easy | 4 | 24 | 2 | clear box 4 | 0,17 | 76 / 5 / 0 | Öğretici: kutuyla ilk karşılaşma. 5 kutudan 4'ü gerekir (kutu hedefi yalnız burada tek hedeftir). Ortada 3'lü kule. |
| 03 | normal | 5 | 22 | 2 | collect red 11 + collect blue 11 | 0,50 + 0,50 | 75 / 0 / 6 | İki renk hedefi, alt köşelerde delikli basamak; orta yük. |
| 04 | hard | 5 | 20 | 2 | collect green 16 + clear box 7 | 0,80 + 0,35 | 73 / 8 / 0 | İki hedef türü bir arada; zeminde dişli kutu sırası dar kuyular açar. |
| 05 | easy | 4 | 24 | **0** | collect yellow 12 | 0,50 | 77 / 0 / 4 | Zordan sonra nefes; önizleme kapalı (kontrol grubu), kolay seviyede de dengeli olmalı (belge §9 risk 3). |
| 06 | normal | 5 | 22 | 2 | clear box 7 + collect red 12 | 0,32 + 0,55 | 73 / 8 / 0 | İki 2x2 kutu bloğu. Önceki sürümde 6 renkti; renk 5'e inince tek rengin toplanması kolaylaşacağı varsayımıyla (VARSAYIM) red hedefi 10'dan 12'ye çıkarıldı; bu yönde bir etki olduğu ölçülmedi. |
| 07 | hard | 5 | 20 | 2 | collect purple 18 + clear box 9 | 0,90 + 0,45 | 71 / 10 / 0 | Zemin kutuları ve en kısıtlı kuyular. Önceki sürümde 6 renkti (purple 16); renk 5'e inince purple hedefi 18'e çıkarıldı (aynı gerekçe; ölçülmedi). |
| 08 | normal | 5 | 22 | **0** | collect blue 13 + clear box 5 | 0,59 + 0,23 | 71 / 6 / 4 | Önizleme kapalı; ortada delikli vadi, köşelerde kutu kuleleri. |
| 09 | easy | 4 | 26 | 2 | collect green 14 | 0,54 | 78 / 0 / 3 | Finalden önce rahatlama; ortada üç delikli düz zemin. |
| 10 | hard | 5 | 19 | 2 | clear box 10 + collect yellow 12 | 0,53 + 0,63 | 68 / 12 / 1 | Final: en çok kutu, en az hamle. |

Çeşitlilik özeti: renk sayısı 4 (01, 02, 05, 09) ve 5 (diğerleri); kutu hedefi 6 seviyede (02, 04, 06, 07, 08, 10); renk toplama hedefi 9 seviyede; önizleme 2 (8 seviye) ve 0 (05, 08); `continue` hepsinde 5.

**Neden bu rakamlar.** `moves` ve hedef adetleri sezgisel tahmindir: kolay seviyelerde hedef/hamle oranı düşük, kutulu ve iki hedefli seviyelerde yüksek tutuldu; renk sayısı arttıkça tek bir rengi toplamak zorlaşır; bir kutu tek komşu eşleşmeyle kırıldığı için (§4) kutu hedeflerinin ağırlığı renk hedeflerinden düşüktür. Bunun hiçbiri bota ya da oyuncuya karşı doğrulanmadı. Seviyeleri bota göre ayarlamak aşırı uyum riskidir (belge §5 geçerlilik tehditleri); bu yüzden rakamlar (b) çıktısı gelene kadar olduğu gibi kalır. Ritim raporu (belge §7 paket b) "ardışık iki seviyenin Greedy kazanma oranı < 0,4" olan çiftleri listeleyecek; liste boş değilse bu set (c) tarafından revize edilir.

## 10. Açık noktalar

Önceki taslaktaki belirsizlikler çekirdek kodundan çözüldü (ızgara yönü, yerçekimi/dolum, çoklu hedef, yorum kuralı, alan zorunluluğu, renk adları; bkz. §1-§8). Kalanlar:

1. Seviye sırasını **yükleyici** belirler (çekirdekte yok); bu sette dosya adı sırası = `id` sırası.
2. `preview` değerinin bot koşucusunda dosyadan mı alınacağı yoksa deneyde üzerine mi yazılacağı paket (b)'ye bağlı.
3. Kutu 1 canlıdır; "iki isabette kırılan" engel çekirdekte yok. Zorluk ayarında bu not edilmeli.
4. Seviye zorlukları (`tier`) ve hedef adetleri **ölçülmedi**; bot koşuları çıkınca revize edilebilir.

## 11. Yeni taş eklemek: veri + `Glyph`

Belge §3: yeni taş (var olan davranışla) **yalnız veridir**; seviye dosyası ve parser değişmez.

1. `PieceRegistry`'ye bir `PieceDefinition` eklenir: `Id`, `Glyph` (seviye metninde kullanılacak **tek karakter**), `BehaviorKey`, `ColorId` (renkli ise 0'dan bitişik sıra; değilse -1), `MaxHp`, `FallsWithGravity`, `Swappable` (Pieces/PieceDefinition.cs).
2. `Register` şunlarda **kayıt anında** `ArgumentException` verir (PieceRegistry.cs:41-50): `Glyph` `.`, `#` ya da boşluk; davranış anahtarı kayıtlı değil; `Id` ya da `Glyph` zaten kayıtlı; renk kimliği bitişik sırada değil.
3. Seviye dosyasında ızgara hücresine o harf yazılır; parser harfleri `PieceRegistry`'deki `Glyph` alanından çözer, kayıtta olmayan harf satır numaralı hata verir. `clear <Id> <adet>` satırı o engelin `Id`'sini kullanır.
4. Yeni bir **davranış** gerekiyorsa (örn. iki canlı sandık) yeni `IPieceBehavior` yazılıp `RegisterBehavior` ile kaydedilir; `Board`, `MatchFinder`, `GameSession` değişmez.

Belge §6 "genişleme kanıtı" testi bunu `Crate` (`Glyph = 'C'`, 2 can) ile gösterir (`Tests/Core/Extension`). Bu setteki dosyalar yalnız `.`, `#` ve `B` kullanır.

## 12. Örnekler

### 12.1 Öğretici seviye: `02.level.txt` (kutu hedefi, alttan başlayan kule)

```
id: 02
tier: easy   # tasarım niyeti; ölçülmüş zorluk DEĞİL (bot henüz koşmadı)
moves: 24
continue: 5
colors: 4
preview: 2
goal: clear box 4
grid:
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . B . . . .
. . . . B . . . .
. B . . B . . B .
```

Okuma: 4 renk, 24 hamle, önizleme 2; ızgarada 5 kutu (orta sütunda üçlü kule, iki yan kutu), hedef 4 kutu temizlemek. Her kutu bir komşu eşleşmeyle yok olur (§4). Bütün kutuların altında yalnız zemin vardır (§8 kural 2). Tüm `.` hücrelerinin rengi tohumdan gelir.

### 12.2 Önizlemesiz, iki hedefli seviye: `08.level.txt` (delik + kutu + renk toplama)

```
id: 08
tier: normal   # tasarım niyeti; ölçülmüş zorluk DEĞİL (bot henüz koşmadı)
moves: 22
continue: 5
colors: 5
preview: 0
goal: collect blue 13
goal: clear box 5
grid:
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
. . . . . . . . .
B . . . # . . . B
B B . # # # . B B
```

Okuma: `preview: 0` Açık Dolum'u kapatır; iki hedefin ikisi de tamamlanınca kazanılır (§4). 4. ve 6. sütunlarda bir, 5. sütunda iki delik vardır (orta "vadi"); 1. ve 9. sütunda ikişer, 2. ve 8. sütunda birer kutu vardır (toplam 6 kutu; hedef 5).

## 13. Doğrulama: `Assets/SweetSpot/Tests/Levels`

Testler seviye dosyalarını çalışma zamanında diskten (`Application.dataPath/SweetSpot/Levels/*.level.txt`) okur ve gerçek `LevelTextParser` / `GameSession` ile sınar (derleme `SweetSpot.Levels.Tests`, EditMode; `tools/run-tests.ps1` ile koşulur). Kapsam:

- (i) 10 dosyanın hepsi hatasız ayrışır; dosya adı = `id`, id'ler 01..10 sıralı.
- (ii) Ardışık iki `tier: hard` yok; üç tier'ın hepsi kullanılır; ilk seviye `easy`.
- (iii) Her `clear` hedefinin adedi, ızgaradaki o engelin sayısını aşmaz; ızgarada kutu varsa `clear` hedefi vardır ve tersi.
- (iv) Her seviyede 8 tohumla `GameSession` kurulur ve `GetValidMoves()` en az bir hamle döner; ayrıca her seviyede 3 tohumla ilk geçerli hamleyle oynanır (istisna, bütçe aşımı yok).
- (v) `tr-TR` kültüründe her dosya aynı `LevelDefinition`'ı verir (hücreler, hedefler, alanlar).
- (vi) `colors` <= 5 ve kayıtlı renk sayısını aşmaz; sabit renk harfi ve `collect` hedefleri `colors` içinde.
- (vii) Çoklu hedef: hedeflerin yalnız bir kısmı tamamlandığında seviye tamamlanmaz, hepsi bitince tamamlanır (gerçek `GoalTracker` davranışı; oturumda `Won` bu `IsComplete`'e bağlıdır: GameSession.cs:571).
- Yerleşim: 9 x 9; yalnız `.`, `#`, `B`; statik hücreler alttan blok; `.` hücreleri tek parça, >= 60 hücre, >= 100 komşu çift.
- Çeşitlilik: renk 4 ve 5; kutu hedefi >= 2 seviye; renk hedefi >= 3 seviye; önizleme 0 ve 2; `continue` = 5; `moves` 15-30.
- Her dosyanın `tier` satırında "ölçülmüş zorluk DEĞİL" uyarısı durur.

Bu testler **zorluk** hakkında hiçbir şey ölçmez; yalnız biçim, kural ve oynanabilirlik denetler.
