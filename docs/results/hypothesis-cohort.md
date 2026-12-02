# Kohort çalışması: koşudan önce yazılmış hipotez ve karar kuralları

Bu dosya kohort koşularından (`SensitivitySweep.RunMvp`, `CohortReportWriter`) önce commit edilir. Koşu sonucuna göre değiştirilmez; sonuç hipotezi desteklemese de dosya aynı kalır. Çalışma **parametrik simülasyondur**: gerçek oyuncu verisi, gerçek gelir ya da gerçek davranış yoktur. Her parametre, projenin ilk tasarım notundaki (bu depoda yer almaz; bkz. README) §10.2 tablosunda yer alan bir VARSAYIM'dır ve `Assets/SweetSpot/Cohort/CohortParams.cs` içinde tanımlıdır; kaynaksızdır, tahmin değil tarama aralığıdır.

`Adaptive` için ayrı bir başarısızlık ölçütü `docs/owner-failure-criterion.md` dosyasındadır (koşudan önce yazılıp commit edilecekti; bu dosya henüz yoksa o ölçüt bu hipotez için "doğrulanamadı" sayılır ve koşu sonrası rapor bunu açıkça yazar). Bu dosyadaki kurallar o ölçütün yerine geçmez, onu tamamlar.

## 1. Soru

Ücretli devamı kaldırmadan, yanına sınırlı ve açıkça gösterilen bir telafi politikası konduğunda (a) tutma ve göreli gelir ile (b) oyuncu tatmini proxy'leri birlikte korunuyor mu; korunuyorsa **hangi varsayım aralıklarında**, korunmuyorsa **hangilerinde**?

Bu bir "evet/hayır" sorusu olarak sorulmaz. Beklenen çıktı: duyarlılık analizi, kırılma noktaları ve farkın belirsiz kaldığı bölgeler.

## 2. Hipotez (yön söylemeden)

H0: Karşılaştırılan politika ile None arasında D7 ve ARPDAU proxy'si bakımından tarama aralığının tamamında fark yoktur (her noktada %95 aralığı sıfırı kapsar).

H1: Politika ile None arasındaki fark, taranan parametre aralığının en az bir bölümünde sıfırdan ayırt edilir ve işareti taranan parametreye göre değişebilir.

Bu çalışma hangi yönün çıkacağını önceden belirtmez. Sonuç H0 yönünde de, H1'in herhangi bir yönünde de aynı biçimde raporlanır.

## 3. Karşılaştırmalar ve ölçütler (önceden sabit)

- Politikalar: `None`, `FrustrationGated`, `RewardedAd`, `Adaptive`. `Adaptive` gövdesi yazılana kadar iskelettir (her zaman Decline); bu durumda None ile aynı sayaçları verir ve bir sonuç sayılmaz, raporda bu not düşülür. Politikalar yalnız Core'daki gerçek `IRescuePolicy` uygulamalarıdır; kohort iç mantık kopyası içermez.
- Karşılaştırma tabanı: `None`. Tüm politikalar aynı tohumları kullanır (eşli tasarım).
- Gelir/tutma ölçütleri: D7 (7. günün başında oynayan oran) ve ARPDAU proxy'si (göreli gelir birimi / gün başında oynayan oyuncu-gün; ücretli devam = 1 birim, reklam = `r_ad`). D1 yardımcıdır.
- Tatmin proxy'leri (§11.1): hayal kırıklığı sıklığı (100 denemede ardışık 3. kayıp olayı), kurtarma anı oranı, kutlama anı sıklığı, akış seviyesi oranı, seviye ritmi cezası. Bunlar proxy'dir, duygu ölçümü değildir. Kutlama sıklığı tek başına iyi sayılmaz ve sıralamada kullanılmaz.
- Gelir/tutma ile tatmin **ayrı ayrı** raporlanır; bileşik skor yoktur.

## 4. Karar kuralları (koşudan önce sabit)

1. Bir farkın yönü yalnızca tekrarlar üzerinden hesaplanan %95 aralığı (Student t, eşli fark) sıfırı dışlıyorsa sayılır. Aksi halde o nokta **belirsiz**dir.
2. Kırılma noktası: fark ortalamasının işaret değiştirdiği değer (ardışık noktalar arası doğrusal ara değer). Belirsiz bölge: aralığı sıfırı kapsayan ardışık tarama noktaları. Kırılma noktası belirsiz bölgenin içine düşüyorsa kesin değil yaklaşık okunur.
3. Gelir/tutma durumu (None'a göre): D7 ve ARPDAU farkının ikisi de sıfırdan ayırt edilemez ya da aynı yönde ise sırasıyla "belirsiz" / "önde" ya da "geride"; biri önde biri geride ise "karışık" (ayrıca raporlanır, Çatışma sayılmaz).
4. Tatmin durumu: yalnızca hayal kırıklığı sıklığı farkı (düşük iyi) ile belirlenir; diğer tatmin proxy'leri raporlanır ama sıralamada kullanılmaz.
5. **Çatışma**: bir (hücre, politika) çiftinde gelir/tutma "önde" iken tatmin "geride" (ya da tersi) ise o hücre "Çatışma" olarak işaretlenir ve özette önce listelenir. Aralıklar çoklu karşılaştırma için düzeltilmemiştir; bu rapora yazılır.
6. Önceden bilinen gerilimler, sonuç ne çıkarsa çıksın tabloya girer: (i) ücretsiz telafi x ücretli devam dönüşümü, (ii) reklam telafisi x hayal kırıklığı sıklığı, (iii) 2 kayıp sonrası booster teklifi (bu koşuda modellenmedi; "sonuç yok" olarak yazılır).

## 5. Bu koşuda "başarısız" sayılacak durumlar (yön söylemeden, simetrik)

Aşağıdakilerin her biri, hangi politikada çıkarsa çıksın, "bu varsayım aralığında koruma sağlanmıyor" diye raporlanır:

- Bir politika, tarama aralığının bir bölümünde D7 ya da ARPDAU bakımından None'a göre sıfırı dışlayan biçimde **geride** ise (o bölge adıyla yazılır).
- Bir politika için herhangi bir hücrede Çatışma işaretlenirse (hangi iki eksenin ayrıştığı yazılır).
- Sonuç tek bir senaryoda ya da tek bir parametre noktasında ortaya çıkıyor ve komşu noktalarda belirsizse "kırılgan" diye not edilir.

Aynı biçimde, sıfırı dışlayan **önde** kalma da aynı kesinlikle raporlanır; bir yönün sonucu diğerinden daha az ayrıntıyla yazılmaz.

## 6. Tasarım ve yük (önceden sabit)

- MVP: 1000 oyuncu x 30 gün, tek "orta" beceri profili (Random/Greedy kayıtlarından 0,5/0,5 karışım), `b_near x g` ısı haritası (7x7), tek eksen taramaları (`b_near`, `g`, `q0`; 7 nokta), 5 tekrar, üç senaryo (telafiye kötümser, orta, telafiye iyimser). Diğer parametreler aralık ortasında.
- Genişletme (bu koşuda yok): D30, booster dönüşümü, `q0 x δ` ısı haritası, tam parametre taraması, üç beceri profili.
- Kayıtlar: §5 CSV şeması. Gerçek seviye kayıtları (paket b çıktısı) gelene kadar yapılan koşular **fikstür/sentetik kayıtlarla** yapılan düzenek denemesidir; bunların sayıları hiçbir yerde sonuç olarak sunulmaz.

## 7. Geçerlilik tehditleri (koşudan önce kabul edilen)

- Bot gerçek oyuncu değildir; öğrenmez, sıkılmaz, bırakmaz. Ayrılma, ücretli devam ve reklam kabulü parametrik varsayımdır.
- Beceri profili bot karışımıdır; gerçek oyuncu beceri dağılımı değildir.
- Telafiden sonra oyuncunun botla aynı oynadığı varsayılır (§5); ücretsiz telafi her zaman kabul edilir.
- Hedef birimleri ve `k` (kıl payı eşiği) keyfidir; hedef türleri karşılaştırılamaz.
- Az sayıda seviye ve seviyelerin bota göre ayarlanması aşırı uyum riskidir.
- Çoklu karşılaştırma düzeltilmemiştir.
- Sonuç tamamen varsayımlara bağlıdır. Karar için gerçek oyuncularla A/B testi gerekir; bu testin hipotezi ve başarı ölçütü ayrıca hazırlanmalıdır.

## 8. Dil kuralı

Raporlarda "gelir şu kadar artar" türünden tek sayılık iddia kullanılmaz; her tablo başlığında "Simüle; gerçek oyuncu verisi değildir." yazar. Sonuçlar "bu varsayım aralığında, bu politika, bu eksende None'a göre öndedir/geridedir/belirsizdir" kalıbıyla anlatılır.

## EK NOTU (koşudan SONRA, 2026-11-29)

Bu bölüm koşudan sonra eklendi; yukarıdaki metin değiştirilmedi.

- D1 ve D3 ölçütleri, tam ölçekli sentetik koşuda D7'nin tüm hücrelerde sabit 0 çıkması nedeniyle (bağımsız inceleme bulgusu) eklendi; yön hakkında hipotez içermez; D7 ve D30 değişmedi. D1 ve D3 raporda yalnız bilgi olarak yazılır; §4'teki karar kurallarına (D7 ve ARPDAU proxy) katılmaz.
- Aynı düzeltme turunda `FixedExtraMoves` politikası rapora "naif cömertlik tabanı (ürün adayı değil)" notuyla eklendi (§4 kural 6'daki izleme listesi satırı için). §3'teki dört politikalı listeye koşudan sonra eklenen beşinci satırdır; karşılaştırma tabanı (`None`) ve §4'teki karar kuralları değişmedi; yön hakkında hipotez içermez.

## EK NOTU 2 (resmi koşudan ÖNCE, 2026-11-29): §4 kural 3'ün "biri anlamlı, diğeri belirsiz" durumu

Bu bölüm resmi kohort koşusundan (gerçek kayıtlar, `docs/results/records.csv`) önce eklendi; yukarıdaki metin değiştirilmedi. Yön hakkında hipotez içermez; yalnız §4 kural 3'ün zaten uyguladığı okumayı açık yazar:

- D7 ve ARPDAU proxy farklarından biri %95 aralığı sıfırı dışlayan (anlamlı), diğeri sıfırı kapsayan (belirsiz) ise gelir/tutma yönü anlamlı eksenden okunur; belirsiz eksen yön sayılmaz. Raporda bu durumda dayanak açıkça yazılır (ör. "ARPDAU proxy; D7 belirsiz") ve belirsiz fark hücresi `~` ile işaretlenir.
- İki eksen ters yönde anlamlıysa durum "karışık"tır (kural 3, değişmedi); ikisi de belirsizse "belirsiz"dir.

## EK NOTU 3 (resmi koşunun yeniden yapılmasından ÖNCE, 2026-11-29)

Bu bölüm eklendi; yukarıdaki metin değiştirilmedi. Yön hakkında hipotez içermez.

- Koşu sonrası raporlama eksikleri (özet Çatışma kapsamı, koruma sağlanmayan bölgeler, ısı haritası hayal kırıklığı sütunları) bağımsız inceleme bulgusu üzerine eklendi; hükmü değiştirmez, hipotezdeki §4.5 ve §5 kurallarını uygular.
- Aynı yapılandırma ve aynı `docs/results/records.csv` ile koşu yeniden yapılır; simüle edilen sayılar değişmez, yalnız raporlama ve CSV sütunları eklenir.

## EK NOTU 4 (resmi koşunun yeniden yapılmasından ÖNCE, 2026-11-29)

Bu bölüm eklendi; yukarıdaki metin değiştirilmedi. Yön hakkında hipotez içermez.

- Koşu sonrası: inceleme bulgusu üzerine test kapsamı genişletildi, kırılma satırlarında tamamen belirsiz taraf için "belirsiz" etiketi (kırılma değeri `~` ile yaklaşık) ve önde ölçülen bölgeler özeti eklendi; hükmü değiştirmez. §4 kural 1-2 ve §5'in "önde kalma da aynı kesinlikle raporlanır" cümlesini uygular.

## EK NOTU 5 (resmi koşunun Adaptive gerçek gövdesiyle yeniden yapılmasından ÖNCE, 2026-11-30)

Bu bölüm eklendi; yukarıdaki metin değiştirilmedi. Yön hakkında hipotez içermez.

- `AdaptiveRescuePolicy` artık gerçek gövdeyle koşulur (kural ve gerekçe: `docs/adaptive-policy.md`). Gövdeyi, ölçütü ve belgeleri bir yapay zekâ modeli yazdı. §3'teki "iskelet ... bir sonuç sayılmaz" notu artık geçerli değildir; rapor Adaptive'in None ile aynı sonuç verip vermediğini sabit cümleyle değil, veriden saptayarak yazar.
- Başarısızlık ölçütü `docs/owner-failure-criterion.md`, Adaptive gövdesi yazılmadan ve Adaptive gerçek gövdeyle koşulmadan ÖNCE commit edildi (commit sırası özgün geliştirme geçmişinde denetlenebilir, bu depoda yoktur; bkz. README, "Process note": ölçüt → gövde ve testler → rapor kodu → bu not → koşu çıktıları). Ölçüt yazılırken diğer politikaların önceki koşu sonuçları biliniyordu; Adaptive'in gerçek gövdeyle sonucu bilinmiyordu.
- Ölçüt kontrolü (a, b, c, d ve başarı koşulu) raporun "1.6 Adaptive: ölçüt kontrolü" bölümünde kod tarafından (`OwnerCriterion`) raporun kendi matris, ısı haritası ve tek eksen değerlerinden üretilir; elle yazılmış sonuç cümlesi yoktur. Sonuç ne çıkarsa çıksın (BAŞARISIZ dahil) raporlanır.
- Politika sonuçtan sonra ayarlanmaz. Bir ayarlama yeni bir deney sayılır: önce yeni bir EK NOTU, sonra yeni koşu; bu koşunun çıktıları silinmez.
- Aynı yapılandırma (`CohortScale.Mvp`, `SensitivitySweep.MvpPolicies()`) ve aynı `docs/results/records.csv` kullanılır. Politikalar aynı tohumları kullandığı için diğer politikaların satırları değişmemelidir; değişen yalnız Adaptive satırları, Adaptive içeren karşılaştırmalar, toplam deneme çekimi ve yeni ölçüt kontrolü bölümüdür. Koşu sayısı (1825) değişmez.

## EK NOTU 6 (resmi koşudan SONRA, 2026-11-30): yapısal geçerlilik tehdidi

Bu bölüm koşudan sonra, bağımsız inceleme bulgusu üzerine eklendi; yukarıdaki metin (EK NOTU 5 dahil) değiştirilmedi. Yön hakkında hipotez içermez. Koşu yeniden yapılmadı; `docs/results/cohort/**` çıktıları ve `docs/owner-failure-criterion.md` değişmedi.

- Adaptive'in reklam dalı RewardedAd politikasıyla neredeyse aynıdır: kıl payı kayıpta ücretsiz dalın koşullarından biri eksikse (hayal kırıklığı eşiğin altında, pencere dolu ya da bu seviyede ödeme yapılmış) `RewardedAd(N)` sunulur; RewardedAd her kıl payı kayıpta `RewardedAd(3)` sunar.
- EK NOTU 5'te yazıldığı gibi, ölçüt yazılırken RewardedAd'in önceki koşudaki güçlü sonucu biliniyordu. Bu örtüşme nedeniyle ölçütteki (b) ve (d)'nin geçilmesi yapısal olarak kolaydı.
- Bu yüzden raporun §1.6 "BAŞARILI" genel sonucu, Adaptive'in RewardedAd'den ayrıştığı anlamına gelmez. §1.6 (d) dayanağına göre orta senaryoda Adaptive, gelir ve tutma bakımından RewardedAd'den ayırt edilemiyor. Rapordaki kodla üretilmiş cümle değiştirilmedi (değişmesi koşu tekrarı gerektirir); §1.6 (d) satırı bu notla birlikte okunmalıdır.
- Adaptive'in RewardedAd'e göre tek ayırt edici katkısı ücretsiz dalın hedeflenmesi ve buna bağlı hayal kırıklığı eksenidir; bu katkı ayrıca ve temkinli okunmalıdır (başarı koşulu None'a göre ölçülür, RewardedAd'e göre değil; aralıklar çoklu karşılaştırma için düzeltilmemiştir).
- Ayrıntı: `docs/adaptive-policy.md` §3.1.
