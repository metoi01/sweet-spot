# AdaptiveRescuePolicy: başarısızlık ölçütü (koşudan ÖNCE yazıldı)

> **Yazarlık ve zaman damgası.** Bu dosya, `AdaptiveRescuePolicy` gövdesi yazılmadan ve Adaptive gerçek gövdesiyle kohortta HİÇ koşulmadan önce yazılıp commit edildi (commit sırası özgün geliştirme geçmişinde denetlenebilir; bu depo tek bir ilk commit ile başlar, bkz. README, "Process note"). Ölçüt, gövde ve belgeler yapay zekâ destekli geliştirmeyle yazıldı; ölçütün metnini bir yapay zekâ modeli yazdı. Ölçüt yazılırken diğer politikaların (None, FrustrationGated, RewardedAd, FixedExtraMoves) mevcut kohort sonuçları biliniyordu; Adaptive'in gerçek gövdeyle sonucu bilinmiyordu.
>
> Çalışma **parametrik simülasyondur**: gerçek oyuncu verisi, gerçek gelir ya da gerçek davranış yoktur. Bu ölçüt "politika iyidir" demek için değil, "politika hangi sonuçta başarısız sayılır" sorusunu sonuçtan önce sabitlemek içindir.

## 1. Okuma kuralları (hepsi `docs/results/hypothesis-cohort.md` ve kohort raporunun kendi kurallarıdır)

- **Yön kuralı.** Bir farkın yönü yalnız 5 tekrar üzerinden hesaplanan eşli farkın %95 aralığı (Student t, serbestlik derecesi 4, kritik değer 2,776) sıfırı DIŞLIYORSA sayılır. `alt = ortalama - yarıGenişlik`, `üst = ortalama + yarıGenişlik`:
  - **negatif (geride)**: `üst < 0`;
  - **pozitif (önde)**: `alt > 0`;
  - aralık sıfırı kapsıyorsa (`alt <= 0 <= üst`) fark **belirsiz**dir; belirsiz eksen yön sayılmaz (hipotez EK NOTU 2).
- **Bilgi taşımayan eksen.** Raporun "bilgi yok" kuralına göre (Adaptive, None) çiftinde tüm koşularda sabit kalan ölçüt (`information = yok`) yön üretmez; ölçütlere katılmaz.
- **Eşikler.** Ayrıca bir büyüklük eşiği YOKTUR: yalnız işaret ve aralık. Aralıklar çoklu karşılaştırma için düzeltilmemiştir (rapor §8).
- **Karşılaştırma tabanı.** (a), (b), (c) ve başarı koşulu için `None`; (d) için `RewardedAd` (ürün adayı kıyas tabanı).
- **"Orta senaryo"** = karşılaştırma matrisinin `profile = Orta`, `scenario = orta` hücresi: `b_near = 0,1`, `g = 0,25`, diğer tüm parametreler aralık ortasında (`CohortParams.Scenarios`; raporda §2.3 ve §3.2).
- **Yapılandırma.** Resmi koşu: `docs/results/records.csv`, `CohortScale.Mvp` (1000 oyuncu, 30 gün, 5 tekrar, 7 noktalı ızgara, BaseSeed 20261129), `SensitivitySweep.MvpPolicies()`; toplam 1825 koşu.

## 2. Ölçütler

Ölçütlerin her biri kohort raporunun "Ölçüt kontrolü" bölümünde **kod tarafından** hesaplanır (elle doldurulmaz); her ölçüt için "tetiklendi / tetiklenmedi" ve dayanak hücreler yazılır. Kod, aşağıdaki CSV sütunlarının yazıldığı aynı bellek değerlerinden okur (CSV 6 ondalığa yuvarlar).

### (a) Koruma sağlanmayan bölge: KISMİ BAŞARISIZ

Adaptive'in None'a göre **ARPDAU proxy** ya da **D7** farkının aralığı sıfırı dışlayarak NEGATİF olduğu (geride) en az bir nokta varsa tetiklenir. Taranan yerler (hepsi):

| kaynak | dosya | satır seçimi | okunan sütunlar |
|---|---|---|---|
| matris (3 senaryo) | `docs/results/cohort/cohort-matrix.csv` | `policy = Adaptive`, `metric ∈ {ARPDAU proxy, D7}` | `diffVsNoneMean`, `diffVsNoneHalfWidth`, `information` |
| ısı haritası (7×7) | `docs/results/cohort/cohort-heatmap.csv` | `policy = Adaptive`, `baseline = None`, `metric ∈ {ARPDAU proxy, D7}` | `diffMean`, `halfWidth`, `upper`, `information` |
| tek eksen (b_near, g, q0; 7'şer nokta) | `docs/results/cohort/cohort-sweep.csv` | `policy ∈ {Adaptive, None}`, aynı `axis`, `value`, `repeat` | `arpdau`, `d7` (tekrar başına eşli fark Adaptive − None, Student t %95) |

Anlamı: bu varsayım aralığında Adaptive, ücretli devam ya da tutma bakımından kontrol grubunun gerisinde ölçülüyor; "kar koruma" iddiası orada tutmuyor (hipotez §5).

### (b) Telafi bir şey kazandırmıyor: BAŞARISIZ

Orta senaryoda (`cohort-matrix.csv`, `profile = Orta`, `scenario = orta`, `policy = Adaptive`) aşağıdakilerin ÜÇÜ birden doğruysa tetiklenir:

1. `metric = ARPDAU proxy`: fark sıfırı dışlayarak pozitif DEĞİL (belirsiz ya da negatif);
2. `metric = D7`: fark sıfırı dışlayarak pozitif DEĞİL;
3. `metric = D1`: fark sıfırı dışlayarak pozitif DEĞİL (D1 hipotezde yardımcıdır; burada yalnız "tutmaya hiçbir katkı yok" koşulunu sıkılaştırmak için kullanılır).

Okunan sütunlar: `diffVsNoneMean`, `diffVsNoneHalfWidth`, `information`. Anlamı: telafi ne gelir ne tutma bakımından kontrol grubundan ayırt edilebilir bir şey üretmiyor; politika (simülasyonda) kendi maliyetini gerekçelendiremiyor.

### (c) Çatışma: KISMİ BAŞARISIZ

Adaptive için en az bir **Çatışma** hücresi varsa tetiklenir (gelir/tutma "geride" iken tatmin "önde", ya da tersi; hipotez §4 kural 3-5):

- **ısı haritası**: `cohort-heatmap.csv`, `policy = Adaptive`; her (`bNear`, `g`) hücresinde `metric ∈ {D7, ARPDAU proxy}` satırlarından gelir/tutma hükmü, `metric = hayal kırıklığı sıklığı (100 denemede)` satırından tatmin hükmü (düşük = önde) kurulur; raporun §5 bölge haritasındaki `!` işaretiyle aynı kural;
- **matris**: `cohort-matrix.csv`, `policy = Adaptive`, `conflict = Çatışma` olan herhangi bir satır.

Anlamı: Adaptive bir eksende kazandırırken öbüründe kaybettiriyor; "adil telafi" ile "kar koruma" bu bölgede bağdaşmıyor.

### (d) RewardedAd'den kötü: BAŞARISIZ

Orta senaryoda Adaptive − RewardedAd eşli farkı (aynı tohumlar, tekrar başına) hem **ARPDAU proxy** hem **D7** için sıfırı dışlayarak NEGATİF ise tetiklenir.

Kaynak: `cohort-matrix.csv` yalnız None'a göre farkı tutar; bu yüzden kod, aynı matris hücresinin (`Orta / orta`) tekrar başına sonuçlarından (`cohort-matrix.csv` satırlarının üretildiği aynı `RunSet`) Adaptive − RewardedAd farkını raporun kullandığı aynı yöntemle (`Stats.OfDifference`, Student t %95) hesaplar ve "Ölçüt kontrolü" bölümüne ortalama ± yarı genişlikle yazar. Anlamı: zaten var olan basit reklam politikası her iki eksende de daha iyi; Adaptive'in karmaşıklığı simülasyonda karşılığını vermiyor.

### BAŞARILI

(a), (b), (c), (d)'nin HİÇBİRİ tetiklenmez **VE** orta senaryoda tatmin ekseninde None'a göre önde ölçülür: `cohort-matrix.csv`, `profile = Orta`, `scenario = orta`, `policy = Adaptive`, `metric = hayal kırıklığı sıklığı (100 denemede)` satırında fark sıfırı dışlayarak NEGATİF (`diffVsNoneMean + diffVsNoneHalfWidth < 0`).

### Genel sonuç (öncelik sırası)

1. (b) ya da (d) tetiklendiyse: **BAŞARISIZ**;
2. değilse, (a) ya da (c) tetiklendiyse: **KISMİ BAŞARISIZ**;
3. değilse, başarı koşulu sağlandıysa: **BAŞARILI**;
4. değilse: **SONUÇSUZ** (hiçbir başarısızlık ölçütü tetiklenmedi ama tatmin farkı belirsiz; başarı iddia edilmez).

"BAŞARILI" bile yalnız "bu varsayım aralığında, bu simülasyonda bu ölçütlerin hiçbiri tetiklenmedi" demektir; gerçek oyuncu davranışı, gelir ya da tutma hakkında bir iddia değildir.

## 3. Sonuç yorumlama kuralı

- Sonuç ne çıkarsa çıksın (BAŞARISIZ dahil) raporlanır; raporun "Ölçüt kontrolü" bölümü kod tarafından üretilir ve elle düzeltilmez.
- Politika **sonuçtan sonra ayarlanmaz**. Eşik, ek hamle, kural ya da bu ölçütlerden biri sonuç görüldükten sonra değiştirilirse bu **yeni bir deneydir**: önce `docs/results/hypothesis-cohort.md` dosyasına yeni bir EK NOTU yazılıp commit edilir, sonra yeni koşu yapılır; eski sonuç ve bu dosyanın bu sürümü silinmez, üzerine yazılmaz.
- Bu dosya koşudan sonra değiştirilmez. Bir yazım hatası düzeltilmesi gerekirse dosyanın sonuna tarihli bir "Düzeltme" notu eklenir; ölçüt metni değişmez.
- Gerçek bir karar için gerçek oyuncularla A/B testi gerekir; bu ölçüt yalnız simülasyonu okumanın kuralıdır.

## Neden bu ölçüt

- **Asıl öneri iki şeyi birden iddia ediyor**: ücretsiz telafiyi bırakmak üzere olan oyuncuya vererek tutmayı ve tatmini korumak, ama ödeme anını yemeyerek geliri korumak. (a) ve (c) bu iddianın "korumak" yarısını, (b) "bir şey kazandırmak" yarısını, (d) "basit alternatiften daha iyi olmak" yarısını sınar. Hepsi aynı anda sağlanmazsa iddia simülasyonda bile tutmuyor demektir.
- **Yön içermesi bilinçli**: başarısızlık ölçütü tanımı gereği hangi yönün kötü sayılacağını söyler; hipotez dosyası yön söylemez, bu dosya ise politikanın yazarının kendi politikası için "şunu görürsem kaybettim" demesidir.
- **Eşik yok, yalnız aralık**: büyüklük eşiği seçmek sonucu görünce ayarlanabilecek bir düğme olurdu; raporun zaten kullandığı "%95 aralığı sıfırı dışlıyor mu" kuralı tek ve önceden sabit bir okuma verir.
- **RewardedAd kıyası**: mevcut koşuda RewardedAd ARPDAU proxy'de çoğu bölgede None'un önünde ve geride bölgesi yok. Adaptive bunun her iki eksende de gerisindeyse, "adil telafi" fikri ürün açısından savunulamaz; bu yüzden (d) tam BAŞARISIZ sayılır.
- **Başarı için tatmin şartı**: politika yalnız "zarar vermiyor" diye başarılı sayılmaz; adının vaat ettiği şeyi (hayal kırıklığını azaltmak) orta senaryoda ölçülebilir biçimde yapmalıdır.
- **Simülasyon sınırı**: tüm parametreler VARSAYIM'dır; ölçüt bu varsayımlar altında okunur ve sonuç "gelir artar" türünden tek sayılık bir iddiaya çevrilmez.
