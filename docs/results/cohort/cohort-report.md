Simüle; gerçek oyuncu verisi değildir.

# Sweet Spot: kohort, duyarlılık ve tatmin raporu

*Simüle edilmiştir; gerçek oyuncu verisi değildir.*

Bu rapor parametrik simülasyondur: oyuncu davranışı §10.2'deki VARSAYIM parametreleriyle üretilir ve bu parametrelerin hiçbiri gerçek veriye dayanmaz. Tek sayılık bir gelir ya da tutma iddiası yoktur; yalnız hangi varsayım aralığında hangi politikanın önde/geride olduğu ve farkın belirsiz kaldığı bölgeler gösterilir. Gerçek karar için gerçek oyuncularla A/B testi gerekir.

> **Bilgi taşımayan eksenler (bu koşu).** Bu koşuda matris ve ısı haritası ölçütlerinin her biri, her karşılaştırmada en az bir koşuda farklı değer aldı.
>
> Hüküm yalnız bilgi taşıyan eksenlere dayanır. Karşılaştırma başına dayanak:
> - matris, FrustrationGated - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - matris, RewardedAd - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - matris, Adaptive - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - matris, FixedExtraMoves - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - ısı haritası, FrustrationGated - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - ısı haritası, RewardedAd - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - ısı haritası, Adaptive - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
> - ısı haritası, FixedExtraMoves - None: gelir/tutma = D7 ve ARPDAU proxy; tatmin = hayal kırıklığı sıklığı (100 denemede)
>
> D1 ve D3 koşudan sonra eklendi; yalnız bilgi verir, hükme katılmaz (önceden yazılmış karar kuralları D7 ve ARPDAU proxy ile sınırlıdır).
>
> q0 ve δ kayıp başına uygulanır (model tanımı: her kayıptan sonra ayrılma kararı); kayıp sıklığı yüksek kayıtlarda tutma hızla düşebilir; bu koşuda D7'nin bilgi taşıyıp taşımadığı raporun "Bilgi taşımayan eksenler" kutusunda yazılıdır. Kayıp başına mı oturum başına mı: bir modelleme varsayımıdır; oturum başına varyant koşulmadı.

## 1. Özet

*Simüle; gerçek oyuncu verisi değildir.*

### 1.1 Çatışmalar

Çatışma = gelir/tutma sıralaması ile tatmin sıralaması çelişen (hücre, politika) çifti; ısı haritası ve matris hücreleri birlikte sayılır. Karşılaştırma tabanı None; yalnız %95 aralığı sıfırı dışlayan fark yön sayılır (aralıklar çoklu karşılaştırma için düzeltilmemiştir). Yalnız bilgi taşıyan eksenler kullanılır; dayanak eksikse gelir/tutma hükmünün yanında parantez içinde yazılır.

Toplam: ısı haritasında 2, matriste 0 Çatışma hücresi.

ısı haritasında Çatışma hücresi: 2.

- **Çatışma (ısı haritası)**: FrustrationGated, b_near = 0.1667, g = 0: gelir/tutma geride (ARPDAU proxy; D7 belirsiz), tatmin önde; D7 farkı +0.001 ±0.003~, ARPDAU farkı -0.002 ±0.002, hayal kırıklığı farkı -0.162 ±0.033; komşu hücreler: (0.1333; 0) B/Ö, (0.2; 0) K/Ö, (0.1667; 0.0833) B/Ö; kırılgan (§5): komşu hücrelerin hiçbirinde Çatışma yok
- **Çatışma (ısı haritası)**: FrustrationGated, b_near = 0.2, g = 0.0833: gelir/tutma geride (ARPDAU proxy; D7 belirsiz), tatmin önde; D7 farkı +0.002 ±0.002~, ARPDAU farkı -0.003 ±0.001, hayal kırıklığı farkı -0.152 ±0.030; komşu hücreler: (0.1667; 0.0833) B/Ö, (0.2; 0) K/Ö, (0.2; 0.1667) K/Ö; kırılgan (§5): komşu hücrelerin hiçbirinde Çatışma yok

Bu koşuda matriste Çatışma hücresi yok.

### 1.2 Koruma sağlanmayan bölgeler (hipotez §5)

Hipotez §5 kuralı: bir politika D7 ya da ARPDAU proxy bakımından None'un gerisinde (fark < 0, %95 aralığı sıfırı dışlıyor) ölçüldüğü bölgede "bu varsayım aralığında koruma sağlanmıyor" diye yazılır. Belirsiz fark ve bilgi taşımayan eksen sayılmaz. Komşu hücrelerinde aynı eksende aynı yönde ölçülmeyen ısı haritası hücresi "kırılgan" diye not edilir (§5). Ardışık tarama değerleri "a - b" aralığı olarak yazılır. Çatışma hücreleri §1.1'dedir.

- **FrustrationGated**: None'un gerisinde ölçülen bölgeler ve 2 Çatışma hücresi (§1.1); bu varsayım aralığında koruma sağlanmıyor (hipotez §5).
  - ısı haritası, ARPDAU proxy: b_near 0.1667: g 0; b_near 0.2: g 0 - 0.25
  - tek eksen taraması b_near, ARPDAU proxy: 0.2
- **RewardedAd**: D7 ve ARPDAU proxy bakımından None'un gerisinde ölçülen bölge ve Çatışma hücresi yok.
- **Adaptive**: D7 ve ARPDAU proxy bakımından None'un gerisinde ölçülen bölge ve Çatışma hücresi yok.
- **FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil)**: None'un gerisinde ölçülen bölgeler; bu varsayım aralığında koruma sağlanmıyor (hipotez §5).
  - matris, ARPDAU proxy: Orta / telafiye kötümser (-0.025 ±0.006); Orta / orta (-0.014 ±0.005)
  - ısı haritası, ARPDAU proxy: b_near 0.0333: g 0 - 0.25; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, ARPDAU proxy: 0.0333 - 0.2
  - tek eksen taraması g, ARPDAU proxy: 0 - 0.5
  - tek eksen taraması q0, ARPDAU proxy: 0.01 - 0.15

#### Önde ölçülen bölgeler (hipotez §5: önde kalma da aynı kesinlikle raporlanır)

Aynı yöntem: yalnız %95 aralığı sıfırı dışlayan farklar. ARPDAU proxy ve D7 için fark > 0; hayal kırıklığı sıklığı için fark < 0 (düşük hayal kırıklığı tatmin bakımından önde sayılır, §4 kural 4).

- **FrustrationGated**: None'un önünde ölçülen bölgeler:
  - matris, D7: Orta / telafiye iyimser (+0.005 ±0.004)
  - ısı haritası, D7: b_near 0: g 0.1667 - 0.5; b_near 0.0333: g 0.25 - 0.5; b_near 0.0667: g 0.4167 - 0.5; b_near 0.1: g 0.5; b_near 0.1667: g 0.5; b_near 0.2: g 0, 0.1667 - 0.5 (kırılgan, komşusunda aynı eksende aynı yönde ölçülmeyen tek hücre: b_near 0.2, g 0)
  - tek eksen taraması b_near, D7: 0 - 0.0333, 0.2
  - tek eksen taraması g, D7: 0.5
  - tek eksen taraması q0, D7: 0.01 - 0.0333, 0.1267 - 0.15
  - matris, hayal kırıklığı sıklığı (100 denemede), düşük = önde: Orta / telafiye kötümser (-0.156 ±0.032); Orta / orta (-0.143 ±0.044); Orta / telafiye iyimser (-0.150 ±0.061)
  - ısı haritası, hayal kırıklığı sıklığı (100 denemede), düşük = önde: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.2
  - tek eksen taraması g, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.5
  - tek eksen taraması q0, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0.01 - 0.15
- **RewardedAd**: None'un önünde ölçülen bölgeler:
  - matris, ARPDAU proxy: Orta / telafiye kötümser (+0.030 ±0.003); Orta / orta (+0.033 ±0.002); Orta / telafiye iyimser (+0.035 ±0.002)
  - ısı haritası, ARPDAU proxy: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, ARPDAU proxy: 0 - 0.2
  - tek eksen taraması g, ARPDAU proxy: 0 - 0.5
  - tek eksen taraması q0, ARPDAU proxy: 0.01 - 0.15
  - matris, D7: Orta / orta (+0.005 ±0.004); Orta / telafiye iyimser (+0.007 ±0.003)
  - ısı haritası, D7: b_near 0: g 0.1667 - 0.5; b_near 0.0333: g 0.1667 - 0.5; b_near 0.0667: g 0.1667 - 0.5; b_near 0.1: g 0.25 - 0.5; b_near 0.1333: g 0.25 - 0.5; b_near 0.1667: g 0.25 - 0.5; b_near 0.2: g 0.25 - 0.5
  - tek eksen taraması b_near, D7: 0 - 0.2
  - tek eksen taraması g, D7: 0.25 - 0.5
  - tek eksen taraması q0, D7: 0.01 - 0.1267
  - matris, hayal kırıklığı sıklığı (100 denemede), düşük = önde: Orta / telafiye kötümser (-0.125 ±0.057); Orta / orta (-0.095 ±0.062)
  - ısı haritası, hayal kırıklığı sıklığı (100 denemede), düşük = önde: b_near 0: g 0 - 0.25; b_near 0.0333: g 0 - 0.3333; b_near 0.0667: g 0 - 0.4167; b_near 0.1: g 0 - 0.4167; b_near 0.1333: g 0 - 0.3333; b_near 0.1667: g 0 - 0.3333; b_near 0.2: g 0 - 0.3333
  - tek eksen taraması b_near, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.2
  - tek eksen taraması g, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.4167
  - tek eksen taraması q0, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0.01 - 0.0333, 0.08 - 0.15
- **Adaptive**: None'un önünde ölçülen bölgeler:
  - matris, ARPDAU proxy: Orta / telafiye kötümser (+0.027 ±0.002); Orta / orta (+0.030 ±0.002); Orta / telafiye iyimser (+0.032 ±0.002)
  - ısı haritası, ARPDAU proxy: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, ARPDAU proxy: 0 - 0.2
  - tek eksen taraması g, ARPDAU proxy: 0 - 0.5
  - tek eksen taraması q0, ARPDAU proxy: 0.01 - 0.15
  - matris, D7: Orta / orta (+0.007 ±0.005); Orta / telafiye iyimser (+0.012 ±0.005)
  - ısı haritası, D7: b_near 0: g 0.1667 - 0.5; b_near 0.0333: g 0.1667 - 0.5; b_near 0.0667: g 0.1667 - 0.5; b_near 0.1: g 0.1667 - 0.5; b_near 0.1333: g 0.25 - 0.5; b_near 0.1667: g 0.3333 - 0.5; b_near 0.2: g 0.25 - 0.5
  - tek eksen taraması b_near, D7: 0 - 0.1333, 0.2
  - tek eksen taraması g, D7: 0.1667 - 0.5
  - tek eksen taraması q0, D7: 0.01 - 0.15
  - matris, hayal kırıklığı sıklığı (100 denemede), düşük = önde: Orta / telafiye kötümser (-0.167 ±0.071); Orta / orta (-0.139 ±0.075); Orta / telafiye iyimser (-0.124 ±0.109)
  - ısı haritası, hayal kırıklığı sıklığı (100 denemede), düşük = önde: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.2
  - tek eksen taraması g, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.5
  - tek eksen taraması q0, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0.01 - 0.15
- **FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil)**: None'un önünde ölçülen bölgeler:
  - matris, D7: Orta / telafiye kötümser (+0.013 ±0.005); Orta / orta (+0.024 ±0.003); Orta / telafiye iyimser (+0.038 ±0.004)
  - ısı haritası, D7: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, D7: 0 - 0.2
  - tek eksen taraması g, D7: 0 - 0.5
  - tek eksen taraması q0, D7: 0.01 - 0.15
  - matris, hayal kırıklığı sıklığı (100 denemede), düşük = önde: Orta / telafiye kötümser (-0.367 ±0.067); Orta / orta (-0.279 ±0.103); Orta / telafiye iyimser (-0.234 ±0.135)
  - ısı haritası, hayal kırıklığı sıklığı (100 denemede), düşük = önde: b_near 0: g tüm değerler; b_near 0.0333: g tüm değerler; b_near 0.0667: g tüm değerler; b_near 0.1: g tüm değerler; b_near 0.1333: g tüm değerler; b_near 0.1667: g tüm değerler; b_near 0.2: g tüm değerler
  - tek eksen taraması b_near, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.2
  - tek eksen taraması g, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0 - 0.5
  - tek eksen taraması q0, hayal kırıklığı sıklığı (100 denemede), düşük = önde: 0.01 - 0.15

### 1.3 Politikaların None'a göre durumu

*Simüle; gerçek oyuncu verisi değildir.*

Gelir/tutma ve tatmin ayrı ayrı yazılır; bileşik skor yoktur. Gelir/tutma hükmü D7 ile ARPDAU proxy'den birinin bilgi taşımadığı karşılaştırmada parantez içinde dayanağını yazar.

| hücre (profil / senaryo) | politika | gelir/tutma | tatmin | Çatışma |
|---|---|---|---|---|
| Orta / telafiye kötümser | FrustrationGated | belirsiz | önde | - |
| Orta / telafiye kötümser | RewardedAd | önde (ARPDAU proxy; D7 belirsiz) | önde | - |
| Orta / telafiye kötümser | Adaptive | önde (ARPDAU proxy; D7 belirsiz) | önde | - |
| Orta / telafiye kötümser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | karışık | önde | - |
| Orta / orta | FrustrationGated | belirsiz | önde | - |
| Orta / orta | RewardedAd | önde | önde | - |
| Orta / orta | Adaptive | önde | önde | - |
| Orta / orta | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | karışık | önde | - |
| Orta / telafiye iyimser | FrustrationGated | önde (D7; ARPDAU proxy belirsiz) | önde | - |
| Orta / telafiye iyimser | RewardedAd | önde | belirsiz | - |
| Orta / telafiye iyimser | Adaptive | önde | önde | - |
| Orta / telafiye iyimser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | önde (D7; ARPDAU proxy belirsiz) | önde | - |

Adaptive için önceden yazılmış başarısızlık ölçütünün (docs/owner-failure-criterion.md) kod tarafından yapılan kontrolü §1.6'dadır.

### 1.4 Ölçütlerin bilgi durumu

*Simüle; gerçek oyuncu verisi değildir.*

Bir ölçüt kapsamındaki tüm koşularda (tüm hücreler, politikalar ve tekrarlar) aynı değeri alıyorsa bilgi taşımaz; bir karşılaştırmanın iki politikası tüm hücrelerde aynı sabit değerdeyse o karşılaştırmada bilgi taşımaz. Bilgi taşımayan eksen Çatışma ve önde/geride hükümlerine katılmaz. `-` = o kapsamda ölçülmedi.

| ölçüt | matris | ısı haritası |
|---|---|---|
| D1 | bilgi var | - |
| D3 | bilgi var | - |
| D7 | bilgi var | bilgi var |
| ARPDAU proxy | bilgi var | bilgi var |
| hayal kırıklığı sıklığı (100 denemede) | bilgi var | bilgi var |
| kurtarma anı oranı | bilgi var | - |
| kutlama anı (deneme başına) | bilgi var | - |
| akış seviyesi oranı | bilgi var | - |
| ücretli devam dönüşümü | - | bilgi var |

### 1.5 Günlük hayatta kalma eğrisi (matris hücreleri)

*Simüle; gerçek oyuncu verisi değildir.*

Eğri = n. günün başında hâlâ oynayan oran, gün 1..30, tekrar ortalaması; mutlak ölçek: `·` = 0, ▁ sıfırdan büyük en düşük basamak, █ = 1. Bileşik skor değildir; tam eğri cohort-survival.csv dosyasındadır.

| hücre (profil / senaryo) | politika | eğri (gün 1..30) | gün 1 | gün 2 | gün 3 | gün 7 | herkesin ayrıldığı ilk gün |
|---|---|---|---|---|---|---|---|
| Orta / telafiye kötümser | None | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.658 ±0.017 | 0.412 ±0.021 | 0.238 ±0.010 | 0.032 ±0.007 | 19 |
| Orta / telafiye kötümser | FrustrationGated | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.661 ±0.019 | 0.417 ±0.019 | 0.243 ±0.009 | 0.034 ±0.005 | 19 |
| Orta / telafiye kötümser | RewardedAd | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.664 ±0.019 | 0.423 ±0.022 | 0.249 ±0.009 | 0.034 ±0.008 | 19 |
| Orta / telafiye kötümser | Adaptive | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.664 ±0.021 | 0.422 ±0.023 | 0.252 ±0.011 | 0.035 ±0.006 | 19 |
| Orta / telafiye kötümser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | ▆▄▃▂▂▂▁▁▁▁▁▁▁▁▁▁·············· | 0.684 ±0.020 | 0.445 ±0.020 | 0.274 ±0.011 | 0.045 ±0.009 | 17 |
| Orta / orta | None | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.655 ±0.017 | 0.409 ±0.019 | 0.235 ±0.011 | 0.031 ±0.006 | 19 |
| Orta / orta | FrustrationGated | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.660 ±0.018 | 0.419 ±0.019 | 0.245 ±0.010 | 0.034 ±0.004 | 19 |
| Orta / orta | RewardedAd | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.668 ±0.017 | 0.428 ±0.019 | 0.257 ±0.009 | 0.036 ±0.007 | 19 |
| Orta / orta | Adaptive | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁········ | 0.670 ±0.018 | 0.432 ±0.021 | 0.263 ±0.011 | 0.038 ±0.005 | 23 |
| Orta / orta | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | ▆▄▃▂▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁········ | 0.705 ±0.019 | 0.473 ±0.014 | 0.302 ±0.014 | 0.055 ±0.006 | 23 |
| Orta / telafiye iyimser | None | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.652 ±0.017 | 0.405 ±0.016 | 0.230 ±0.010 | 0.031 ±0.006 | 19 |
| Orta / telafiye iyimser | FrustrationGated | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁············ | 0.660 ±0.020 | 0.421 ±0.015 | 0.247 ±0.011 | 0.035 ±0.006 | 19 |
| Orta / telafiye iyimser | RewardedAd | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁·············· | 0.672 ±0.018 | 0.433 ±0.017 | 0.262 ±0.008 | 0.038 ±0.007 | 17 |
| Orta / telafiye iyimser | Adaptive | ▆▄▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁········ | 0.675 ±0.018 | 0.442 ±0.019 | 0.274 ±0.009 | 0.042 ±0.006 | 23 |
| Orta / telafiye iyimser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | ▆▅▃▃▂▂▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁▁········ | 0.728 ±0.015 | 0.502 ±0.015 | 0.332 ±0.011 | 0.069 ±0.005 | 23 |

### 1.6 Adaptive: ölçüt kontrolü (docs/owner-failure-criterion.md)

*Simüle; gerçek oyuncu verisi değildir.*

Ölçütler docs/owner-failure-criterion.md dosyasındadır (koşudan önce commit edildi). Bu bölüm kod tarafından üretilir (OwnerCriterion): aşağıdaki durumlar ve dayanak hücreler bu raporun matris, ısı haritası ve tek eksen değerlerinden (cohort-matrix.csv, cohort-heatmap.csv, cohort-sweep.csv satırlarının yazıldığı aynı koşular) hesaplanır; elle yazılmış sonuç cümlesi yoktur. Yön yalnız %95 aralığı sıfırı dışlıyorsa sayılır; bilgi taşımayan eksen yön sayılmaz. Orta senaryo = matrisin "Orta / orta" hücresi.

| ölçüt | tanım | durum | dayanak hücre sayısı |
|---|---|---|---|
| (a) | ARPDAU proxy ya da D7, None'a göre anlamlı negatif (matris, ısı haritası, tek eksen); tetiklenirse KISMİ BAŞARISIZ | tetiklenmedi | 0 |
| (b) | orta senaryoda ARPDAU proxy, D7 ve D1'in hiçbiri None'a göre anlamlı pozitif değil; tetiklenirse BAŞARISIZ | tetiklenmedi | 3 |
| (c) | ısı haritası ya da matriste en az bir Çatışma hücresi; tetiklenirse KISMİ BAŞARISIZ | tetiklenmedi | 0 |
| (d) | orta senaryoda hem ARPDAU proxy hem D7, RewardedAd'e göre anlamlı negatif; tetiklenirse BAŞARISIZ | tetiklenmedi | 2 |
| başarı koşulu | orta senaryoda hayal kırıklığı sıklığı None'a göre anlamlı negatif (tatmin önde) | sağlandı | 1 |

- **(a)** tetiklenmedi: dayanak hücre yok.
- **(b)** tetiklenmedi: dayanak:
  - matris, orta, ARPDAU proxy (Adaptive - None): +0.030 ±0.002 (anlamlı pozitif)
  - matris, orta, D7 (Adaptive - None): +0.007 ±0.005 (anlamlı pozitif)
  - matris, orta, D1 (Adaptive - None): +0.015 ±0.003 (anlamlı pozitif)
- **(c)** tetiklenmedi: dayanak hücre yok.
- **(d)** tetiklenmedi: dayanak:
  - matris, orta, ARPDAU proxy (Adaptive - RewardedAd): -0.003 ±0.004~ (anlamlı negatif değil)
  - matris, orta, D7 (Adaptive - RewardedAd): +0.002 ±0.003~ (anlamlı negatif değil)
- **başarı koşulu** sağlandı: dayanak:
  - matris, orta, hayal kırıklığı sıklığı (100 denemede) (Adaptive - None): -0.139 ±0.075 (anlamlı negatif: tatmin önde)

Genel sonuç (öncelik: (b) ya da (d) → BAŞARISIZ; (a) ya da (c) → KISMİ BAŞARISIZ; başarı koşulu → BAŞARILI; aksi → SONUÇSUZ): **BAŞARILI**.

Bu, simülasyonda önceden yazılmış ölçütlerin mekanik uygulamasıdır; gelir, tutma ya da oyuncu memnuniyeti hakkında bir iddia değildir. Politika bu sonuçtan sonra ayarlanmaz; ayarlama yeni bir deney sayılır.

## 2. Varsayımlar ve yük

### 2.1 Parametreler (CohortParams; hepsi VARSAYIM)

*Simüle; gerçek oyuncu verisi değildir.*

| sembol | anlam | tarama aralığı | taban değer (aralık ortası) | bu koşuda kullanılan |
|---|---|---|---|---|
| q0 | kayıp sonrası taban ayrılma | 0.01 - 0.15 | 0.08 | 0.08 |
| δ | ardışık kayıp başına ayrılma artışı | 0 - 0.1 | 0.05 | 0.05 |
| b_near | kıl payı kayıpta ücretli devam alma | 0 - 0.2 | 0.1 | 0.1 |
| b_far | uzak kayıpta ücretli devam alma | 0 - 0.05 | 0.025 | 0.025 |
| p_ad | reklam telafisini kabul | 0 - 0.6 | 0.3 | 0.3 |
| r_ad | reklam değeri (devam = 1) | 0 - 0.2 | 0.1 | 0.1 |
| g | telafi sonrası ayrılmada göreli azalma | 0 - 0.5 | 0.25 | 0.25 |
| λ | günlük doğal ayrılma | 0.02 - 0.2 | 0.11 | 0.11 |
| A | günlük deneme | 3 - 15 | 9 | 9 |

Gelir göreli birimdir: ücretli devam = 1 birim, reklam izlenmesi = r_ad birim. Gerçek fiyat ya da gelir iddia edilmez. Ücretsiz telafi her zaman kabul edilir (VARSAYIM).

### 2.2 Eşikler, yük ve kayıtlar

*Simüle; gerçek oyuncu verisi değildir.*

| öğe | değer | kaynak |
|---|---|---|
| oyuncu / koşu | 1000 | CohortScale |
| gün | 30 | CohortScale |
| tekrar (tohum BaseSeed + r) | 5 | CohortScale |
| ızgara noktası | 7 | CohortScale |
| BaseSeed | 20261129 | CohortScale |
| kayıt önizleme ayarı | 2 | CohortScale |
| beceri profili | Orta (Random 0.5, Greedy 0.5) | CohortParams |
| hayal kırıklığı olayı: ardışık kayıp | 3 | CohortParams |
| kutlama: kaskad derinliği >= | 3 | CohortParams |
| akış seviyesi: kalan hamle | 1 - 3 | CohortParams |
| ritim eşiği (Greedy kazanma oranı <) | 0.4 | CohortParams |
| kayıt kaynağı | docs/results/records.csv (paket b resmi bot koşusu; 40000 satır; sha256 6237eeabce6df70365c1b2dfde91ca261e065b161233783d31af9c4a0abe284e) | çağıranın beyanı |
| kayıt sayısı (CSV satırı) | 40000 | girdi CSV'si |
| seviye sayısı | 10 | girdi CSV'si |
| toplam koşu / deneme çekimi | 1825 / 40694822 | bu çalışma |

### 2.3 Senaryolar

*Simüle; gerçek oyuncu verisi değildir.*

| senaryo | b_near | g |
|---|---|---|
| telafiye kötümser | 0.16 | 0.05 |
| orta | 0.1 | 0.25 |
| telafiye iyimser | 0.04 | 0.45 |

Diğer parametreler aralık ortasındadır.

Politikalar: None (karşılaştırma tabanı); FrustrationGated; RewardedAd; Adaptive (asıl öneri; ölçüt kontrolü §1.6); FixedExtraMoves (naif cömertlik tabanı (ürün adayı değil)).

q0 ve δ kayıp başına uygulanır (model tanımı: her kayıptan sonra ayrılma kararı); kayıp sıklığı yüksek kayıtlarda tutma hızla düşebilir; bu koşuda D7'nin bilgi taşıyıp taşımadığı raporun "Bilgi taşımayan eksenler" kutusunda yazılıdır. Kayıp başına mı oturum başına mı: bir modelleme varsayımıdır; oturum başına varyant koşulmadı.

### 2.4 Tutma ölçütleri tek eksen noktalarında: bilgi taşıyor mu?

*Simüle; gerçek oyuncu verisi değildir.*

Hücre = politikaların tekrar ortalamalarının en düşüğü - en yükseği. "D7 bilgi" = o noktada D7 tüm politika ve tekrarlarda aynı değilse "var". Diğer parametreler aralık ortasında.

| eksen | değer | D1 | D3 | D7 | D7 bilgi |
|---|---|---|---|---|---|
| b_near | 0 | 0.651 - 0.703 | 0.228 - 0.297 | 0.029 - 0.052 | var |
| b_near | 0.0333 | 0.652 - 0.703 | 0.230 - 0.299 | 0.031 - 0.053 | var |
| b_near | 0.0667 | 0.653 - 0.704 | 0.232 - 0.299 | 0.031 - 0.054 | var |
| b_near | 0.1 | 0.655 - 0.705 | 0.235 - 0.302 | 0.031 - 0.055 | var |
| b_near | 0.1333 | 0.657 - 0.706 | 0.237 - 0.303 | 0.032 - 0.056 | var |
| b_near | 0.1667 | 0.658 - 0.707 | 0.238 - 0.304 | 0.032 - 0.056 | var |
| b_near | 0.2 | 0.659 - 0.708 | 0.240 - 0.306 | 0.032 - 0.056 | var |
| g | 0 | 0.655 - 0.677 | 0.235 - 0.264 | 0.031 - 0.041 | var |
| g | 0.0833 | 0.655 - 0.688 | 0.235 - 0.276 | 0.031 - 0.046 | var |
| g | 0.1667 | 0.655 - 0.696 | 0.235 - 0.287 | 0.031 - 0.049 | var |
| g | 0.25 | 0.655 - 0.705 | 0.235 - 0.302 | 0.031 - 0.055 | var |
| g | 0.3333 | 0.655 - 0.716 | 0.235 - 0.317 | 0.031 - 0.061 | var |
| g | 0.4167 | 0.655 - 0.726 | 0.235 - 0.331 | 0.031 - 0.069 | var |
| g | 0.5 | 0.655 - 0.736 | 0.235 - 0.345 | 0.031 - 0.077 | var |
| q0 | 0.01 | 0.760 - 0.787 | 0.382 - 0.435 | 0.092 - 0.131 | var |
| q0 | 0.0333 | 0.723 - 0.762 | 0.328 - 0.388 | 0.066 - 0.099 | var |
| q0 | 0.0567 | 0.688 - 0.730 | 0.274 - 0.341 | 0.042 - 0.071 | var |
| q0 | 0.08 | 0.655 - 0.705 | 0.235 - 0.302 | 0.031 - 0.055 | var |
| q0 | 0.1033 | 0.623 - 0.680 | 0.199 - 0.265 | 0.021 - 0.041 | var |
| q0 | 0.1267 | 0.593 - 0.656 | 0.171 - 0.238 | 0.013 - 0.031 | var |
| q0 | 0.15 | 0.564 - 0.631 | 0.146 - 0.204 | 0.009 - 0.023 | var |

δ bu koşuda taranmadı (MVP tek eksen listesi: b_near, g, q0); δ'nın düşük ucunda tutmanın bilgi taşıyıp taşımadığı bu koşuda doğrulanamadı.

## 3. Karşılaştırma matrisi (politika x beceri profili x senaryo)

Değerler tekrarların ortalaması ve %95 yarı genişliğidir (±). Fark sütunları politika - None (eşli tohumlar). Gelir/tutma (D1, D3, D7, ARPDAU proxy) ve tatmin proxy'leri ayrı ayrı yazılır; bileşik skor yoktur. Matrisin tüm hücrelerinde sabit kalan ölçütün hücreleri; fark sütunlarında ise iki politikası tüm hücrelerde aynı sabit değerde kalan karşılaştırma "bilgi yok" yazar (değer §1.4'te).

### 3.1 Orta / telafiye kötümser (b_near = 0.16, g = 0.05)

*Simüle; gerçek oyuncu verisi değildir.*

| politika | D1 | D3 | D7 | ARPDAU proxy | hayal kırıklığı sıklığı (100 denemede) | kurtarma anı oranı | kutlama anı (deneme başına) | akış seviyesi oranı | fark D7 | fark ARPDAU | gelir/tutma | tatmin | Çatışma |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| None | 0.658 ±0.017 | 0.238 ±0.010 | 0.032 ±0.007 | 0.212 ±0.007 | 1.997 ±0.139 | n/a | 3.498 ±0.018 | 0.027 ±0.001 | (taban) | (taban) | - | - | - |
| FrustrationGated | 0.661 ±0.019 | 0.243 ±0.009 | 0.034 ±0.005 | 0.211 ±0.008 | 1.841 ±0.116 | 0.134 ±0.017 | 3.510 ±0.019 | 0.027 ±0.001 | +0.002 ±0.003~ | -0.002 ±0.002~ | belirsiz | önde | - |
| RewardedAd | 0.664 ±0.019 | 0.249 ±0.009 | 0.034 ±0.008 | 0.242 ±0.008 | 1.872 ±0.101 | 0.139 ±0.017 | 3.525 ±0.016 | 0.027 ±0.001 | +0.002 ±0.004~ | +0.030 ±0.003 | önde (ARPDAU proxy; D7 belirsiz) | önde | - |
| Adaptive | 0.664 ±0.021 | 0.252 ±0.011 | 0.035 ±0.006 | 0.239 ±0.009 | 1.830 ±0.089 | 0.107 ±0.018 | 3.523 ±0.016 | 0.027 ±0.001 | +0.003 ±0.006~ | +0.027 ±0.002 | önde (ARPDAU proxy; D7 belirsiz) | önde | - |
| FixedExtraMoves | 0.684 ±0.020 | 0.274 ±0.011 | 0.045 ±0.009 | 0.187 ±0.012 | 1.630 ±0.095 | 0.139 ±0.009 | 3.591 ±0.017 | 0.027 ±0.001 | +0.013 ±0.005 | -0.025 ±0.006 | karışık | önde | - |

### 3.2 Orta / orta (b_near = 0.1, g = 0.25)

*Simüle; gerçek oyuncu verisi değildir.*

| politika | D1 | D3 | D7 | ARPDAU proxy | hayal kırıklığı sıklığı (100 denemede) | kurtarma anı oranı | kutlama anı (deneme başına) | akış seviyesi oranı | fark D7 | fark ARPDAU | gelir/tutma | tatmin | Çatışma |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| None | 0.655 ±0.017 | 0.235 ±0.011 | 0.031 ±0.006 | 0.141 ±0.007 | 2.026 ±0.129 | n/a | 3.490 ±0.016 | 0.027 ±0.001 | (taban) | (taban) | - | - | - |
| FrustrationGated | 0.660 ±0.018 | 0.245 ±0.010 | 0.034 ±0.004 | 0.141 ±0.009 | 1.882 ±0.100 | 0.132 ±0.015 | 3.505 ±0.015 | 0.027 ±0.001 | +0.003 ±0.004~ | -0.001 ±0.003~ | belirsiz | önde | - |
| RewardedAd | 0.668 ±0.017 | 0.257 ±0.009 | 0.036 ±0.007 | 0.175 ±0.007 | 1.930 ±0.094 | 0.139 ±0.016 | 3.521 ±0.014 | 0.027 ±0.001 | +0.005 ±0.004 | +0.033 ±0.002 | önde | önde | - |
| Adaptive | 0.670 ±0.018 | 0.263 ±0.011 | 0.038 ±0.005 | 0.171 ±0.009 | 1.886 ±0.066 | 0.108 ±0.016 | 3.523 ±0.014 | 0.027 ±0.001 | +0.007 ±0.005 | +0.030 ±0.002 | önde | önde | - |
| FixedExtraMoves | 0.705 ±0.019 | 0.302 ±0.014 | 0.055 ±0.006 | 0.127 ±0.009 | 1.747 ±0.075 | 0.140 ±0.008 | 3.591 ±0.017 | 0.027 ±0.001 | +0.024 ±0.003 | -0.014 ±0.005 | karışık | önde | - |

### 3.3 Orta / telafiye iyimser (b_near = 0.04, g = 0.45)

*Simüle; gerçek oyuncu verisi değildir.*

| politika | D1 | D3 | D7 | ARPDAU proxy | hayal kırıklığı sıklığı (100 denemede) | kurtarma anı oranı | kutlama anı (deneme başına) | akış seviyesi oranı | fark D7 | fark ARPDAU | gelir/tutma | tatmin | Çatışma |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| None | 0.652 ±0.017 | 0.230 ±0.010 | 0.031 ±0.006 | 0.068 ±0.006 | 2.071 ±0.148 | n/a | 3.479 ±0.013 | 0.027 ±0.001 | (taban) | (taban) | - | - | - |
| FrustrationGated | 0.660 ±0.020 | 0.247 ±0.011 | 0.035 ±0.006 | 0.069 ±0.006 | 1.921 ±0.106 | 0.132 ±0.016 | 3.496 ±0.013 | 0.027 ±0.001 | +0.005 ±0.004 | +0.000 ±0.002~ | önde (D7; ARPDAU proxy belirsiz) | önde | - |
| RewardedAd | 0.672 ±0.018 | 0.262 ±0.008 | 0.038 ±0.007 | 0.103 ±0.005 | 1.997 ±0.111 | 0.138 ±0.015 | 3.514 ±0.012 | 0.027 ±0.001 | +0.007 ±0.003 | +0.035 ±0.002 | önde | belirsiz | - |
| Adaptive | 0.675 ±0.018 | 0.274 ±0.009 | 0.042 ±0.006 | 0.100 ±0.006 | 1.947 ±0.098 | 0.107 ±0.016 | 3.516 ±0.011 | 0.027 ±0.000 | +0.012 ±0.005 | +0.032 ±0.002 | önde | önde | - |
| FixedExtraMoves | 0.728 ±0.015 | 0.332 ±0.011 | 0.069 ±0.005 | 0.064 ±0.007 | 1.837 ±0.091 | 0.139 ±0.010 | 3.589 ±0.014 | 0.027 ±0.001 | +0.038 ±0.004 | -0.004 ±0.005~ | önde (D7; ARPDAU proxy belirsiz) | önde | - |

## 4. Tatmin proxy'leri (§11.1)

Bunlar tatmin proxy'sidir; duygu ölçümü değildir. Kutlama sıklığının yüksek olması tek başına iyi sayılmaz ve sıralamada kullanılmaz.

### 4.1 Seviye ritmi (kayıtlardan; politikadan bağımsız)

*Simüle; gerçek oyuncu verisi değildir.*

Ardışık iki seviyenin Greedy telafisiz kazanma oranı ikisi de 0.4 altındaysa çift 1 ceza puanı. Doğrulanabilen çift: 9; ceza puanı: 0.

Hayal kırıklığı sıklığı, kurtarma anı oranı, kutlama anı ve akış oranı §3'teki matris tablolarındadır.

## 5. Isı haritası: b_near x g

Soru: ücretsiz telafi ödeme anını yer mi? Hücre = politika - None farkının tekrar ortalaması; sonundaki `~` %95 aralığının sıfırı kapsadığı (belirsiz) hücredir. Satır b_near, sütun g. Diğer parametreler aralık ortasında.

Bölge haritalarında hüküm yalnız bilgi taşıyan eksenlere dayanır (karşılaştırma başına dayanak rapor başındaki kutuda).

### 5.1.1 FrustrationGated - None: D7

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.002~ | +0.002~ | +0.003 | +0.003 | +0.004 | +0.004 | +0.005 |
| 0.0333 | +0.002~ | +0.002~ | +0.003~ | +0.003 | +0.004 | +0.004 | +0.005 |
| 0.0667 | +0.002~ | +0.002~ | +0.003~ | +0.003~ | +0.004~ | +0.005 | +0.005 |
| 0.1 | +0.002~ | +0.002~ | +0.003~ | +0.003~ | +0.004~ | +0.005~ | +0.005 |
| 0.1333 | +0.002~ | +0.002~ | +0.003~ | +0.003~ | +0.004~ | +0.005~ | +0.005~ |
| 0.1667 | +0.001~ | +0.002~ | +0.002~ | +0.003~ | +0.004~ | +0.004~ | +0.005 |
| 0.2 | +0.002 | +0.002~ | +0.003 | +0.003 | +0.004 | +0.005 | +0.005 |

### 5.1.2 FrustrationGated - None: ARPDAU proxy

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.001~ | +0.000~ |
| 0.0333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.001~ | +0.001~ |
| 0.0667 | -0.001~ | -0.001~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1 | -0.001~ | -0.001~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1333 | -0.002~ | -0.001~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1667 | -0.002 | -0.002~ | -0.002~ | -0.002~ | -0.001~ | -0.001~ | -0.001~ |
| 0.2 | -0.003 | -0.003 | -0.003 | -0.002 | -0.002~ | -0.001~ | -0.001~ |

### 5.1.3 FrustrationGated - None: hayal kırıklığı sıklığı (100 denemede)

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | -0.164 | -0.165 | -0.158 | -0.155 | -0.155 | -0.154 | -0.150 |
| 0.0333 | -0.165 | -0.165 | -0.158 | -0.155 | -0.154 | -0.155 | -0.151 |
| 0.0667 | -0.161 | -0.161 | -0.154 | -0.152 | -0.150 | -0.151 | -0.149 |
| 0.1 | -0.156 | -0.155 | -0.148 | -0.143 | -0.141 | -0.142 | -0.139 |
| 0.1333 | -0.154 | -0.153 | -0.146 | -0.140 | -0.138 | -0.139 | -0.137 |
| 0.1667 | -0.162 | -0.163 | -0.155 | -0.149 | -0.148 | -0.148 | -0.146 |
| 0.2 | -0.152 | -0.152 | -0.144 | -0.141 | -0.140 | -0.141 | -0.139 |

### 5.1.4 FrustrationGated - None: ücretli devam dönüşümü

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0667 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1667 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.2 | +0.000 | +0.000 | -0.001 | -0.001 | -0.001 | +0.000~ | -0.001~ |

### 5.1.5 FrustrationGated - None: bölge haritası

*Simüle; gerçek oyuncu verisi değildir.*

Hücre = gelir-tutma / tatmin: Ö = önde, G = geride, K = karışık, B = belirsiz, - = hüküm yok (eksen bilgi taşımıyor); `!` Çatışma.

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | B/Ö | B/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0333 | B/Ö | B/Ö | B/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0667 | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | Ö/Ö | Ö/Ö |
| 0.1 | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | Ö/Ö |
| 0.1333 | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö |
| 0.1667 | G/Ö! | B/Ö | B/Ö | B/Ö | B/Ö | B/Ö | Ö/Ö |
| 0.2 | K/Ö | G/Ö! | K/Ö | K/Ö | Ö/Ö | Ö/Ö | Ö/Ö |

### 5.2.1 RewardedAd - None: D7

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.001~ | +0.002~ | +0.003 | +0.004 | +0.005 | +0.007 | +0.008 |
| 0.0333 | +0.001~ | +0.002~ | +0.003 | +0.004 | +0.005 | +0.007 | +0.008 |
| 0.0667 | +0.001~ | +0.002~ | +0.003 | +0.004 | +0.005 | +0.007 | +0.008 |
| 0.1 | +0.001~ | +0.002~ | +0.004~ | +0.005 | +0.006 | +0.007 | +0.008 |
| 0.1333 | +0.002~ | +0.003~ | +0.004~ | +0.005 | +0.006 | +0.007 | +0.008 |
| 0.1667 | +0.001~ | +0.002~ | +0.003~ | +0.004 | +0.005 | +0.007 | +0.008 |
| 0.2 | +0.002~ | +0.003~ | +0.004~ | +0.005 | +0.006 | +0.008 | +0.009 |

### 5.2.2 RewardedAd - None: ARPDAU proxy

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.036 | +0.036 | +0.037 | +0.037 | +0.037 | +0.037 | +0.037 |
| 0.0333 | +0.034 | +0.035 | +0.035 | +0.035 | +0.035 | +0.036 | +0.036 |
| 0.0667 | +0.033 | +0.034 | +0.034 | +0.034 | +0.035 | +0.035 | +0.036 |
| 0.1 | +0.031 | +0.032 | +0.032 | +0.033 | +0.034 | +0.034 | +0.035 |
| 0.1333 | +0.031 | +0.032 | +0.032 | +0.034 | +0.034 | +0.035 | +0.035 |
| 0.1667 | +0.029 | +0.030 | +0.031 | +0.032 | +0.033 | +0.034 | +0.035 |
| 0.2 | +0.029 | +0.030 | +0.030 | +0.032 | +0.033 | +0.034 | +0.034 |

### 5.2.3 RewardedAd - None: hayal kırıklığı sıklığı (100 denemede)

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | -0.130 | -0.123 | -0.110 | -0.098 | -0.086~ | -0.078~ | -0.067~ |
| 0.0333 | -0.134 | -0.128 | -0.117 | -0.103 | -0.093 | -0.085~ | -0.073~ |
| 0.0667 | -0.135 | -0.129 | -0.116 | -0.102 | -0.091 | -0.082 | -0.071~ |
| 0.1 | -0.130 | -0.122 | -0.109 | -0.095 | -0.086 | -0.077 | -0.067~ |
| 0.1333 | -0.126 | -0.119 | -0.107 | -0.093 | -0.084 | -0.075~ | -0.066~ |
| 0.1667 | -0.128 | -0.120 | -0.108 | -0.095 | -0.084 | -0.076~ | -0.065~ |
| 0.2 | -0.129 | -0.121 | -0.108 | -0.096 | -0.086 | -0.077~ | -0.066~ |

### 5.2.4 RewardedAd - None: ücretli devam dönüşümü

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0667 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1 | -0.001~ | +0.000~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | -0.001~ |
| 0.1333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1667 | -0.001~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.2 | -0.001~ | +0.000~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |

### 5.2.5 RewardedAd - None: bölge haritası

*Simüle; gerçek oyuncu verisi değildir.*

Hücre = gelir-tutma / tatmin: Ö = önde, G = geride, K = karışık, B = belirsiz, - = hüküm yok (eksen bilgi taşımıyor); `!` Çatışma.

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B | Ö/B | Ö/B |
| 0.0333 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B | Ö/B |
| 0.0667 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B |
| 0.1 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B |
| 0.1333 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B | Ö/B |
| 0.1667 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B | Ö/B |
| 0.2 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/B | Ö/B |

### 5.3.1 Adaptive - None: D7

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.003~ | +0.004~ | +0.006 | +0.007 | +0.009 | +0.011 | +0.014 |
| 0.0333 | +0.003~ | +0.004~ | +0.006 | +0.007 | +0.009 | +0.011 | +0.014 |
| 0.0667 | +0.003~ | +0.004~ | +0.006 | +0.007 | +0.009 | +0.011 | +0.014 |
| 0.1 | +0.003~ | +0.004~ | +0.006 | +0.007 | +0.009 | +0.011 | +0.014 |
| 0.1333 | +0.003~ | +0.004~ | +0.005~ | +0.007 | +0.009 | +0.011 | +0.013 |
| 0.1667 | +0.002~ | +0.003~ | +0.004~ | +0.006~ | +0.008 | +0.010 | +0.013 |
| 0.2 | +0.002~ | +0.004~ | +0.005~ | +0.007 | +0.009 | +0.011 | +0.013 |

### 5.3.2 Adaptive - None: ARPDAU proxy

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.031 | +0.031 | +0.032 | +0.032 | +0.032 | +0.032 | +0.032 |
| 0.0333 | +0.030 | +0.031 | +0.031 | +0.031 | +0.032 | +0.032 | +0.032 |
| 0.0667 | +0.029 | +0.030 | +0.030 | +0.030 | +0.031 | +0.032 | +0.032 |
| 0.1 | +0.028 | +0.028 | +0.029 | +0.030 | +0.031 | +0.031 | +0.032 |
| 0.1333 | +0.027 | +0.028 | +0.028 | +0.030 | +0.031 | +0.032 | +0.033 |
| 0.1667 | +0.026 | +0.027 | +0.027 | +0.029 | +0.030 | +0.031 | +0.032 |
| 0.2 | +0.025 | +0.026 | +0.027 | +0.028 | +0.030 | +0.031 | +0.032 |

### 5.3.3 Adaptive - None: hayal kırıklığı sıklığı (100 denemede)

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | -0.191 | -0.184 | -0.170 | -0.162 | -0.152 | -0.142 | -0.128 |
| 0.0333 | -0.188 | -0.182 | -0.167 | -0.159 | -0.150 | -0.138 | -0.124 |
| 0.0667 | -0.180 | -0.174 | -0.162 | -0.150 | -0.141 | -0.127 | -0.118 |
| 0.1 | -0.171 | -0.162 | -0.151 | -0.139 | -0.129 | -0.117 | -0.108 |
| 0.1333 | -0.173 | -0.165 | -0.154 | -0.141 | -0.131 | -0.117 | -0.107 |
| 0.1667 | -0.171 | -0.164 | -0.153 | -0.140 | -0.128 | -0.115 | -0.104 |
| 0.2 | -0.166 | -0.158 | -0.144 | -0.131 | -0.121 | -0.110 | -0.098 |

### 5.3.4 Adaptive - None: ücretli devam dönüşümü

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0667 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1 | +0.000~ | +0.000~ | +0.000 | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.1667 | -0.001~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.2 | -0.001~ | +0.000~ | -0.001~ | -0.001~ | +0.000~ | +0.000~ | +0.000~ |

### 5.3.5 Adaptive - None: bölge haritası

*Simüle; gerçek oyuncu verisi değildir.*

Hücre = gelir-tutma / tatmin: Ö = önde, G = geride, K = karışık, B = belirsiz, - = hüküm yok (eksen bilgi taşımıyor); `!` Çatışma.

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0333 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0667 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.1 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.1333 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.1667 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.2 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |

### 5.4.1 FixedExtraMoves - None: D7

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.009 | +0.014 | +0.017 | +0.023 | +0.029 | +0.037 | +0.045 |
| 0.0333 | +0.008 | +0.013 | +0.016 | +0.022 | +0.028 | +0.037 | +0.044 |
| 0.0667 | +0.009 | +0.014 | +0.017 | +0.023 | +0.029 | +0.037 | +0.045 |
| 0.1 | +0.009 | +0.014 | +0.018 | +0.024 | +0.030 | +0.038 | +0.046 |
| 0.1333 | +0.010 | +0.015 | +0.018 | +0.024 | +0.030 | +0.038 | +0.046 |
| 0.1667 | +0.010 | +0.015 | +0.018 | +0.024 | +0.030 | +0.038 | +0.046 |
| 0.2 | +0.010 | +0.015 | +0.019 | +0.024 | +0.031 | +0.039 | +0.047 |

### 5.4.2 FixedExtraMoves - None: ARPDAU proxy

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.001~ | +0.001~ | +0.002~ | +0.002~ | +0.002~ | +0.002~ | +0.003~ |
| 0.0333 | -0.005 | -0.004 | -0.004 | -0.004 | -0.003~ | -0.003~ | -0.003~ |
| 0.0667 | -0.011 | -0.010 | -0.010 | -0.009 | -0.008 | -0.008 | -0.007 |
| 0.1 | -0.017 | -0.015 | -0.015 | -0.014 | -0.013 | -0.012 | -0.011 |
| 0.1333 | -0.022 | -0.021 | -0.020 | -0.019 | -0.017 | -0.016 | -0.015 |
| 0.1667 | -0.027 | -0.025 | -0.025 | -0.024 | -0.022 | -0.020 | -0.018 |
| 0.2 | -0.032 | -0.030 | -0.029 | -0.028 | -0.026 | -0.024 | -0.022 |

### 5.4.3 FixedExtraMoves - None: hayal kırıklığı sıklığı (100 denemede)

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | -0.410 | -0.374 | -0.339 | -0.299 | -0.280 | -0.254 | -0.228 |
| 0.0333 | -0.402 | -0.368 | -0.334 | -0.294 | -0.280 | -0.252 | -0.226 |
| 0.0667 | -0.397 | -0.364 | -0.327 | -0.288 | -0.274 | -0.246 | -0.222 |
| 0.1 | -0.390 | -0.356 | -0.319 | -0.279 | -0.265 | -0.238 | -0.216 |
| 0.1333 | -0.395 | -0.363 | -0.326 | -0.287 | -0.274 | -0.249 | -0.226 |
| 0.1667 | -0.388 | -0.358 | -0.320 | -0.280 | -0.265 | -0.240 | -0.215 |
| 0.2 | -0.372 | -0.342 | -0.304 | -0.264 | -0.249 | -0.225 | -0.202 |

### 5.4.4 FixedExtraMoves - None: ücretli devam dönüşümü

*Simüle; gerçek oyuncu verisi değildir.*

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | +0.001~ | +0.001 | +0.001 | +0.002 | +0.002 | +0.002 | +0.002 |
| 0.0333 | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ | +0.000~ |
| 0.0667 | -0.001~ | -0.001~ | -0.002~ | -0.002~ | -0.002~ | -0.002~ | -0.002~ |
| 0.1 | -0.003~ | -0.003 | -0.003 | -0.003 | -0.003~ | -0.003~ | -0.003 |
| 0.1333 | -0.004 | -0.004 | -0.004 | -0.005 | -0.004 | -0.004 | -0.005 |
| 0.1667 | -0.005 | -0.005 | -0.006 | -0.006 | -0.006 | -0.006 | -0.006 |
| 0.2 | -0.006 | -0.006 | -0.007 | -0.007 | -0.007 | -0.007 | -0.007 |

### 5.4.5 FixedExtraMoves - None: bölge haritası

*Simüle; gerçek oyuncu verisi değildir.*

Hücre = gelir-tutma / tatmin: Ö = önde, G = geride, K = karışık, B = belirsiz, - = hüküm yok (eksen bilgi taşımıyor); `!` Çatışma.

| b_near \ g | 0 | 0.0833 | 0.1667 | 0.25 | 0.3333 | 0.4167 | 0.5 |
|---|---|---|---|---|---|---|---|
| 0 | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0333 | K/Ö | K/Ö | K/Ö | K/Ö | Ö/Ö | Ö/Ö | Ö/Ö |
| 0.0667 | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö |
| 0.1 | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö |
| 0.1333 | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö |
| 0.1667 | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö |
| 0.2 | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö | K/Ö |

## 6. Kırılma noktaları (tek eksen taraması)

Kırılma noktası = fark (ilk politika - ikinci politika) ortalamasının işaret değiştirdiği değer (noktalar arası doğrusal ara değer). Belirsiz bölge = %95 aralığının sıfırı kapsadığı tarama noktaları. Diğer parametreler aralık ortasında. Bir yanın (komşu kırılmaya kadar) tüm noktaları belirsizse o yan "belirsiz" yazar; bir yan tamamen belirsizse ya da kırılma iki belirsiz nokta arasına düşüyorsa kırılma değeri yaklaşıktır ve `~` ile yazılır (CSV'de de).

*Simüle; gerçek oyuncu verisi değildir.*

| parametre | kırılma değeri | altında önde | üstünde önde | belirsiz bölge |
|---|---|---|---|---|
| b_near · D7 · FrustrationGated - None | yok (işaret değişmedi) | FrustrationGated | FrustrationGated | [0.0667, 0.1667] |
| b_near · ARPDAU proxy · FrustrationGated - None | ~0.0386 | belirsiz | None | [0, 0.1667] |
| b_near · D7 · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| b_near · ARPDAU proxy · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| b_near · D7 · RewardedAd - FrustrationGated | yok (işaret değişmedi) | belirsiz | belirsiz | tüm tarama aralığı [0, 0.2] |
| b_near · ARPDAU proxy · RewardedAd - FrustrationGated | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| b_near · D7 · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | [0.1667, 0.1667] |
| b_near · ARPDAU proxy · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| b_near · D7 · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | [0.1667, 0.2] |
| b_near · ARPDAU proxy · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| b_near · D7 · Adaptive - RewardedAd | yok (işaret değişmedi) | belirsiz | belirsiz | tüm tarama aralığı [0, 0.2] |
| b_near · ARPDAU proxy · Adaptive - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | [0.1, 0.1] |
| b_near · D7 · FixedExtraMoves - None | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| b_near · ARPDAU proxy · FixedExtraMoves - None | ~0.0104 | belirsiz | None | [0, 0] |
| b_near · D7 · FixedExtraMoves - FrustrationGated | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| b_near · ARPDAU proxy · FixedExtraMoves - FrustrationGated | ~0.0091 | belirsiz | FrustrationGated | [0, 0] |
| b_near · D7 · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| b_near · ARPDAU proxy · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| b_near · D7 · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| b_near · ARPDAU proxy · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| g · D7 · FrustrationGated - None | yok (işaret değişmedi) | FrustrationGated | FrustrationGated | [0, 0.4167] |
| g · ARPDAU proxy · FrustrationGated - None | yok (işaret değişmedi) | belirsiz | belirsiz | tüm tarama aralığı [0, 0.5] |
| g · D7 · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | [0, 0.1667] |
| g · ARPDAU proxy · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| g · D7 · RewardedAd - FrustrationGated | ~0.0625 | belirsiz | belirsiz | tüm tarama aralığı [0, 0.5] |
| g · ARPDAU proxy · RewardedAd - FrustrationGated | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| g · D7 · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | [0, 0.0833] |
| g · ARPDAU proxy · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| g · D7 · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | [0, 0] |
| g · ARPDAU proxy · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| g · D7 · Adaptive - RewardedAd | yok (işaret değişmedi) | Adaptive | Adaptive | [0, 0.4167] |
| g · ARPDAU proxy · Adaptive - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | [0.25, 0.5] |
| g · D7 · FixedExtraMoves - None | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| g · ARPDAU proxy · FixedExtraMoves - None | yok (işaret değişmedi) | None | None | yok |
| g · D7 · FixedExtraMoves - FrustrationGated | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| g · ARPDAU proxy · FixedExtraMoves - FrustrationGated | yok (işaret değişmedi) | FrustrationGated | FrustrationGated | yok |
| g · D7 · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| g · ARPDAU proxy · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| g · D7 · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| g · ARPDAU proxy · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| q0 · D7 · FrustrationGated - None | yok (işaret değişmedi) | FrustrationGated | FrustrationGated | [0.0567, 0.1033] |
| q0 · ARPDAU proxy · FrustrationGated - None | yok (işaret değişmedi) | belirsiz | belirsiz | tüm tarama aralığı [0.01, 0.15] |
| q0 · D7 · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | [0.15, 0.15] |
| q0 · ARPDAU proxy · RewardedAd - None | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| q0 · D7 · RewardedAd - FrustrationGated | ~0.0127 | belirsiz | belirsiz | tüm tarama aralığı [0.01, 0.15] |
| q0 · D7 · RewardedAd - FrustrationGated | ~0.1383 | belirsiz | belirsiz | tüm tarama aralığı [0.01, 0.15] |
| q0 · ARPDAU proxy · RewardedAd - FrustrationGated | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| q0 · D7 · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| q0 · ARPDAU proxy · Adaptive - None | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| q0 · D7 · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | [0.1267, 0.15] |
| q0 · ARPDAU proxy · Adaptive - FrustrationGated | yok (işaret değişmedi) | Adaptive | Adaptive | yok |
| q0 · D7 · Adaptive - RewardedAd | yok (işaret değişmedi) | Adaptive | Adaptive | [0.08, 0.15] |
| q0 · ARPDAU proxy · Adaptive - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | [0.08, 0.1033] |
| q0 · D7 · FixedExtraMoves - None | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| q0 · ARPDAU proxy · FixedExtraMoves - None | yok (işaret değişmedi) | None | None | yok |
| q0 · D7 · FixedExtraMoves - FrustrationGated | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| q0 · ARPDAU proxy · FixedExtraMoves - FrustrationGated | yok (işaret değişmedi) | FrustrationGated | FrustrationGated | yok |
| q0 · D7 · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| q0 · ARPDAU proxy · FixedExtraMoves - RewardedAd | yok (işaret değişmedi) | RewardedAd | RewardedAd | yok |
| q0 · D7 · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | FixedExtraMoves | FixedExtraMoves | yok |
| q0 · ARPDAU proxy · FixedExtraMoves - Adaptive | yok (işaret değişmedi) | Adaptive | Adaptive | yok |

## 7. Çatışma izleme listesi

Önceden bilinen gerilimler; sonuç ne çıkarsa çıksın raporlanır. Değerler politika - None farkıdır (tekrar ortalaması ve %95 yarı genişliği).

### 7.1 Ücretsiz telafi x ücretli devam dönüşümü

*Simüle; gerçek oyuncu verisi değildir.*

| hücre | politika | fark: ücretli devam dönüşümü | fark: ARPDAU proxy | Çatışma |
|---|---|---|---|---|
| Orta / telafiye kötümser | FrustrationGated | +0.000 ±0.001 | -0.002 ±0.002 | - |
| Orta / telafiye kötümser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | -0.005 ±0.003 | -0.025 ±0.006 | - |
| Orta / orta | FrustrationGated | +0.000 ±0.001 | -0.001 ±0.003 | - |
| Orta / orta | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | -0.003 ±0.002 | -0.014 ±0.005 | - |
| Orta / telafiye iyimser | FrustrationGated | +0.000 ±0.001 | +0.000 ±0.002 | - |
| Orta / telafiye iyimser | FixedExtraMoves: naif cömertlik tabanı (ürün adayı değil) | -0.001 ±0.003 | -0.004 ±0.005 | - |

### 7.2 Reklam telafisi x hayal kırıklığı sıklığı

*Simüle; gerçek oyuncu verisi değildir.*

| hücre | politika | fark: hayal kırıklığı sıklığı (100 denemede) | reklam telafisi kabulü | Çatışma |
|---|---|---|---|---|
| Orta / telafiye kötümser | RewardedAd | -0.125 ±0.057 | 0.300 ±0.011 | - |
| Orta / orta | RewardedAd | -0.095 ±0.062 | 0.300 ±0.009 | - |
| Orta / telafiye iyimser | RewardedAd | -0.074 ±0.099 | 0.302 ±0.008 | - |

### 7.3 2 kayıp sonrası booster teklifi x hayal kırıklığı ve ödeme baskısı algısı

*Simüle; gerçek oyuncu verisi değildir.*

Modellenmedi: booster dönüşümü genişletmedir (§1 MVP çizgisi). Bu gerilim bu koşuda ölçülmedi; sonuç yok, "sorun yok" anlamına da gelmez.

## 8. Sınırlar

- Bot gerçek oyuncu değildir (öğrenmez, sıkılmaz, bırakmaz); ayrılma, ücretli devam ve reklam kabulü parametrik varsayımdır.
- Parametre aralıkları kaynaksızdır: tahmin değil, tarama aralığıdır. Sonuçlar yalnız bu aralıklar için geçerlidir.
- %95 aralıkları 5 tekrardan Student t ile hesaplanır ve çoklu karşılaştırma için düzeltilmemiştir; çok sayıda hücre/karşılaştırma yan yana okunduğunda bazı "anlamlı" farklar şansla çıkabilir.
- Telafiden sonra oyuncunun botla aynı oynadığı varsayılır (§5). Ücretsiz telafi her zaman kabul edilir.
- Kayıtlar girdi CSV'sinden gelir; bu raporun sayıları kayıtlar ve CohortParams dışında kaynağa dayanmaz.
- Booster dönüşümü, D30, q0 x δ ısı haritası, tam parametre taraması ve çoklu beceri profili bu koşuda yoktur (genişletme).
- Herhangi bir mevcut oyunla sayısal kıyas yoktur.
