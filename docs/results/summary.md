Simüle edilmiştir; gerçek oyuncu verisi değildir.

# Sweet Spot: bot düzeyi zorluk ölçümü

## Kapsam

- Oyun sayısı: 40000
- Seviyeler (sıra): 01, 02, 03, 04, 05, 06, 07, 08, 09, 10
- Botlar: random, greedy
- Önizleme derinlikleri: 0, 2
- Hücre başına tohum N: 1000 (tohumlar 0 .. 999, tüm hücrelerde aynı)
- Kıl payı eşiği k: 3 birim
- Kayıtlar politikasızdır: bot telafisiz oynar; kayıp sonrası ek hamleler ham kayıtta (CSV) tutulur.

## Seviye x bot x önizleme

| Seviye | Bot | Önizleme | N | Kazanma | %95 Wilson | Kalan hamle (kazanılan) | Akış | Kıl payı kayıp | Kıl payı / kayıp | Telafi sonrası kazanma |
|---|---|---|---|---|---|---|---|---|---|---|
| 01 | random | 0 | 1000 | 1.000 | [0.996, 1.000] | 20.091 | 0.000 | 0.000 | — | — |
| 01 | random | 2 | 1000 | 1.000 | [0.996, 1.000] | 20.091 | 0.000 | 0.000 | — | — |
| 01 | greedy | 0 | 1000 | 1.000 | [0.996, 1.000] | 23.255 | 0.000 | 0.000 | — | — |
| 01 | greedy | 2 | 1000 | 1.000 | [0.996, 1.000] | 23.392 | 0.000 | 0.000 | — | — |
| 02 | random | 0 | 1000 | 0.876 | [0.854, 0.895] | 12.973 | 0.047 | 0.123 | 0.992 | 0.293 |
| 02 | random | 2 | 1000 | 0.876 | [0.854, 0.895] | 12.973 | 0.047 | 0.123 | 0.992 | 0.293 |
| 02 | greedy | 0 | 1000 | 1.000 | [0.996, 1.000] | 22.152 | 0.000 | 0.000 | — | — |
| 02 | greedy | 2 | 1000 | 1.000 | [0.996, 1.000] | 22.217 | 0.000 | 0.000 | — | — |
| 03 | random | 0 | 1000 | 0.999 | [0.994, 1.000] | 11.706 | 0.022 | 0.001 | 1.000 | 1.000 |
| 03 | random | 2 | 1000 | 0.999 | [0.994, 1.000] | 11.706 | 0.022 | 0.001 | 1.000 | 1.000 |
| 03 | greedy | 0 | 1000 | 1.000 | [0.996, 1.000] | 17.840 | 0.000 | 0.000 | — | — |
| 03 | greedy | 2 | 1000 | 1.000 | [0.996, 1.000] | 18.210 | 0.000 | 0.000 | — | — |
| 04 | random | 0 | 1000 | 0.272 | [0.245, 0.300] | 5.026 | 0.084 | 0.501 | 0.688 | 0.130 |
| 04 | random | 2 | 1000 | 0.272 | [0.245, 0.300] | 5.026 | 0.084 | 0.501 | 0.688 | 0.130 |
| 04 | greedy | 0 | 1000 | 0.981 | [0.971, 0.988] | 12.991 | 0.014 | 0.018 | 0.947 | 0.500 |
| 04 | greedy | 2 | 1000 | 0.992 | [0.984, 0.996] | 13.330 | 0.012 | 0.008 | 1.000 | 0.500 |
| 05 | random | 0 | 1000 | 1.000 | [0.996, 1.000] | 19.084 | 0.000 | 0.000 | — | — |
| 05 | random | 2 | 1000 | 1.000 | [0.996, 1.000] | 19.084 | 0.000 | 0.000 | — | — |
| 05 | greedy | 0 | 1000 | 1.000 | [0.996, 1.000] | 22.179 | 0.000 | 0.000 | — | — |
| 05 | greedy | 2 | 1000 | 1.000 | [0.996, 1.000] | 22.307 | 0.000 | 0.000 | — | — |
| 06 | random | 0 | 1000 | 0.242 | [0.216, 0.270] | 5.893 | 0.064 | 0.553 | 0.730 | 0.125 |
| 06 | random | 2 | 1000 | 0.242 | [0.216, 0.270] | 5.893 | 0.064 | 0.553 | 0.730 | 0.125 |
| 06 | greedy | 0 | 1000 | 0.992 | [0.984, 0.996] | 14.869 | 0.009 | 0.008 | 1.000 | 0.250 |
| 06 | greedy | 2 | 1000 | 0.989 | [0.980, 0.994] | 15.238 | 0.009 | 0.011 | 1.000 | 0.545 |
| 07 | random | 0 | 1000 | 0.106 | [0.088, 0.127] | 4.877 | 0.032 | 0.380 | 0.425 | 0.100 |
| 07 | random | 2 | 1000 | 0.106 | [0.088, 0.127] | 4.877 | 0.032 | 0.380 | 0.425 | 0.100 |
| 07 | greedy | 0 | 1000 | 0.964 | [0.951, 0.974] | 11.185 | 0.038 | 0.033 | 0.917 | 0.394 |
| 07 | greedy | 2 | 1000 | 0.969 | [0.956, 0.978] | 11.478 | 0.041 | 0.029 | 0.935 | 0.517 |
| 08 | random | 0 | 1000 | 0.137 | [0.117, 0.160] | 5.766 | 0.041 | 0.635 | 0.736 | 0.068 |
| 08 | random | 2 | 1000 | 0.137 | [0.117, 0.160] | 5.766 | 0.041 | 0.635 | 0.736 | 0.068 |
| 08 | greedy | 0 | 1000 | 0.877 | [0.855, 0.896] | 12.177 | 0.043 | 0.121 | 0.984 | 0.240 |
| 08 | greedy | 2 | 1000 | 0.896 | [0.876, 0.913] | 12.289 | 0.047 | 0.102 | 0.981 | 0.294 |
| 09 | random | 0 | 1000 | 1.000 | [0.996, 1.000] | 20.152 | 0.000 | 0.000 | — | — |
| 09 | random | 2 | 1000 | 1.000 | [0.996, 1.000] | 20.152 | 0.000 | 0.000 | — | — |
| 09 | greedy | 0 | 1000 | 1.000 | [0.996, 1.000] | 23.801 | 0.000 | 0.000 | — | — |
| 09 | greedy | 2 | 1000 | 1.000 | [0.996, 1.000] | 24.006 | 0.000 | 0.000 | — | — |
| 10 | random | 0 | 1000 | 0.075 | [0.060, 0.093] | 4.173 | 0.026 | 0.262 | 0.283 | 0.111 |
| 10 | random | 2 | 1000 | 0.075 | [0.060, 0.093] | 4.173 | 0.026 | 0.262 | 0.283 | 0.111 |
| 10 | greedy | 0 | 1000 | 0.940 | [0.924, 0.953] | 10.664 | 0.050 | 0.053 | 0.883 | 0.358 |
| 10 | greedy | 2 | 1000 | 0.929 | [0.911, 0.943] | 10.986 | 0.046 | 0.068 | 0.958 | 0.368 |

## Beceri duyarlılığı

Fark = WinRate(Greedy) − WinRate(Random). Sıfıra yakınsa sonuç beceriden çok şansa bağlıdır.

| Seviye | Önizleme | Greedy | Random | Fark |
|---|---|---|---|---|
| 01 | 0 | 1.000 | 1.000 | 0.000 |
| 01 | 2 | 1.000 | 1.000 | 0.000 |
| 02 | 0 | 1.000 | 0.876 | 0.124 |
| 02 | 2 | 1.000 | 0.876 | 0.124 |
| 03 | 0 | 1.000 | 0.999 | 0.001 |
| 03 | 2 | 1.000 | 0.999 | 0.001 |
| 04 | 0 | 0.981 | 0.272 | 0.709 |
| 04 | 2 | 0.992 | 0.272 | 0.720 |
| 05 | 0 | 1.000 | 1.000 | 0.000 |
| 05 | 2 | 1.000 | 1.000 | 0.000 |
| 06 | 0 | 0.992 | 0.242 | 0.750 |
| 06 | 2 | 0.989 | 0.242 | 0.747 |
| 07 | 0 | 0.964 | 0.106 | 0.858 |
| 07 | 2 | 0.969 | 0.106 | 0.863 |
| 08 | 0 | 0.877 | 0.137 | 0.740 |
| 08 | 2 | 0.896 | 0.137 | 0.759 |
| 09 | 0 | 1.000 | 1.000 | 0.000 |
| 09 | 2 | 1.000 | 1.000 | 0.000 |
| 10 | 0 | 0.940 | 0.075 | 0.865 |
| 10 | 2 | 0.929 | 0.075 | 0.854 |

## Ritim raporu

Ardışık iki seviyenin Greedy kazanma oranı da 0,4'ten küçükse çift listelenir (seviye sırası = klasördeki ordinal dosya adı sırası).

Çift yok (Greedy koşulmadıysa bu da "çift yok" görünür; Kapsam bölümündeki botlara bakın).

## Kayıp uzaklık histogramı

Telafisiz kayıplarda asıl hamleler bittiğinde kalan hedef birimi (kayıp sayısı).

| Seviye | Bot | Önizleme | 1 | 2 | 3 | 4-5 | 6-10 | 11+ |
|---|---|---|---|---|---|---|---|---|
| 01 | random | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 01 | random | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 01 | greedy | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 01 | greedy | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 02 | random | 0 | 87 | 28 | 8 | 1 | 0 | 0 |
| 02 | random | 2 | 87 | 28 | 8 | 1 | 0 | 0 |
| 02 | greedy | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 02 | greedy | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 03 | random | 0 | 0 | 1 | 0 | 0 | 0 | 0 |
| 03 | random | 2 | 0 | 1 | 0 | 0 | 0 | 0 |
| 03 | greedy | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 03 | greedy | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 04 | random | 0 | 174 | 189 | 138 | 174 | 52 | 1 |
| 04 | random | 2 | 174 | 189 | 138 | 174 | 52 | 1 |
| 04 | greedy | 0 | 13 | 4 | 1 | 1 | 0 | 0 |
| 04 | greedy | 2 | 5 | 3 | 0 | 0 | 0 | 0 |
| 05 | random | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 05 | random | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 05 | greedy | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 05 | greedy | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 06 | random | 0 | 207 | 192 | 154 | 160 | 45 | 0 |
| 06 | random | 2 | 207 | 192 | 154 | 160 | 45 | 0 |
| 06 | greedy | 0 | 4 | 4 | 0 | 0 | 0 | 0 |
| 06 | greedy | 2 | 6 | 2 | 3 | 0 | 0 | 0 |
| 07 | random | 0 | 92 | 136 | 152 | 279 | 219 | 16 |
| 07 | random | 2 | 92 | 136 | 152 | 279 | 219 | 16 |
| 07 | greedy | 0 | 27 | 3 | 3 | 2 | 1 | 0 |
| 07 | greedy | 2 | 18 | 11 | 0 | 2 | 0 | 0 |
| 08 | random | 0 | 146 | 259 | 230 | 227 | 1 | 0 |
| 08 | random | 2 | 146 | 259 | 230 | 227 | 1 | 0 |
| 08 | greedy | 0 | 67 | 50 | 4 | 2 | 0 | 0 |
| 08 | greedy | 2 | 54 | 42 | 6 | 2 | 0 | 0 |
| 09 | random | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 09 | random | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 09 | greedy | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 09 | greedy | 2 | 0 | 0 | 0 | 0 | 0 | 0 |
| 10 | random | 0 | 63 | 82 | 117 | 308 | 355 | 0 |
| 10 | random | 2 | 63 | 82 | 117 | 308 | 355 | 0 |
| 10 | greedy | 0 | 31 | 14 | 8 | 6 | 1 | 0 |
| 10 | greedy | 2 | 37 | 22 | 9 | 2 | 1 | 0 |

## Planlı sorular (hypothesis.md S1-S6)

Bu bölüm `docs/results/hypothesis.md` §3'teki planlı soruların ölçülen değerlerini verir; yorum ve değer yargısı içermez. Aralıklar %95 Wilson aralığıdır ve çoklu karşılaştırma için düzeltilmemiştir; "örtüşüyor" resmi bir anlamlılık testi değildir.

### S1. Açık Dolum: Greedy, önizleme 2 ile önizleme 0

Simüle edilmiştir; gerçek oyuncu verisi değildir.

Fark = WinRate(Greedy, P=2) − WinRate(Greedy, P=0), seviye başına.

| Seviye | P=0 kazanma | P=0 %95 Wilson | P=2 kazanma | P=2 %95 Wilson | Fark | Aralıklar örtüşüyor mu |
|---|---|---|---|---|---|---|
| 01 | 1.000 | [0.996, 1.000] | 1.000 | [0.996, 1.000] | 0.000 | evet |
| 02 | 1.000 | [0.996, 1.000] | 1.000 | [0.996, 1.000] | 0.000 | evet |
| 03 | 1.000 | [0.996, 1.000] | 1.000 | [0.996, 1.000] | 0.000 | evet |
| 04 | 0.981 | [0.971, 0.988] | 0.992 | [0.984, 0.996] | 0.011 | evet |
| 05 | 1.000 | [0.996, 1.000] | 1.000 | [0.996, 1.000] | 0.000 | evet |
| 06 | 0.992 | [0.984, 0.996] | 0.989 | [0.980, 0.994] | -0.003 | evet |
| 07 | 0.964 | [0.951, 0.974] | 0.969 | [0.956, 0.978] | 0.005 | evet |
| 08 | 0.877 | [0.855, 0.896] | 0.896 | [0.876, 0.913] | 0.019 | evet |
| 09 | 1.000 | [0.996, 1.000] | 1.000 | [0.996, 1.000] | 0.000 | evet |
| 10 | 0.940 | [0.924, 0.953] | 0.929 | [0.911, 0.943] | -0.011 | evet |

Random kontrolü (Random dolumu görmez, P=0 ve P=2 kayıtları aynı olmalı): karşılaştırılan oyun 10000, kayıtları farklı olan oyun 0.

### S2. Beceri duyarlılığı: Greedy − Random

Simüle edilmiştir; gerçek oyuncu verisi değildir.

Fark = WinRate(Greedy) − WinRate(Random). Eşik: |fark| < 0.050 (VARSAYIM).

| Seviye | Önizleme | Greedy | Random | Fark | \|Fark\| < 0.050 | Aralıklar örtüşüyor mu |
|---|---|---|---|---|---|---|
| 01 | 0 | 1.000 | 1.000 | 0.000 | evet | evet |
| 01 | 2 | 1.000 | 1.000 | 0.000 | evet | evet |
| 02 | 0 | 1.000 | 0.876 | 0.124 | hayır | hayır |
| 02 | 2 | 1.000 | 0.876 | 0.124 | hayır | hayır |
| 03 | 0 | 1.000 | 0.999 | 0.001 | evet | evet |
| 03 | 2 | 1.000 | 0.999 | 0.001 | evet | evet |
| 04 | 0 | 0.981 | 0.272 | 0.709 | hayır | hayır |
| 04 | 2 | 0.992 | 0.272 | 0.720 | hayır | hayır |
| 05 | 0 | 1.000 | 1.000 | 0.000 | evet | evet |
| 05 | 2 | 1.000 | 1.000 | 0.000 | evet | evet |
| 06 | 0 | 0.992 | 0.242 | 0.750 | hayır | hayır |
| 06 | 2 | 0.989 | 0.242 | 0.747 | hayır | hayır |
| 07 | 0 | 0.964 | 0.106 | 0.858 | hayır | hayır |
| 07 | 2 | 0.969 | 0.106 | 0.863 | hayır | hayır |
| 08 | 0 | 0.877 | 0.137 | 0.740 | hayır | hayır |
| 08 | 2 | 0.896 | 0.137 | 0.759 | hayır | hayır |
| 09 | 0 | 1.000 | 1.000 | 0.000 | evet | evet |
| 09 | 2 | 1.000 | 1.000 | 0.000 | evet | evet |
| 10 | 0 | 0.940 | 0.075 | 0.865 | hayır | hayır |
| 10 | 2 | 0.929 | 0.075 | 0.854 | hayır | hayır |

### S3. Seviye niyeti (tier) ile ölçülen Greedy kazanma oranı

Simüle edilmiştir; gerçek oyuncu verisi değildir.

Niyet sırası: easy, normal, hard (tasarımcının niyeti). Ölçülen sıra, Greedy kazanma oranıdır. Karşılaştırmalar yalnız sayısaldır.
Hipotezdeki "listelenir" ifadesi, değer yargısı içeren bir sıfattan kaçınmak için bilinçli olarak aşağıdaki "ayrıştığı seviye çiftleri" tablosuna çevrilmiştir.

**Önizleme 0**

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Seviye | Niyet | Greedy kazanma | %95 Wilson |
|---|---|---|---|
| 01 | easy | 1.000 | [0.996, 1.000] |
| 02 | easy | 1.000 | [0.996, 1.000] |
| 03 | normal | 1.000 | [0.996, 1.000] |
| 04 | hard | 0.981 | [0.971, 0.988] |
| 05 | easy | 1.000 | [0.996, 1.000] |
| 06 | normal | 0.992 | [0.984, 0.996] |
| 07 | hard | 0.964 | [0.951, 0.974] |
| 08 | normal | 0.877 | [0.855, 0.896] |
| 09 | easy | 1.000 | [0.996, 1.000] |
| 10 | hard | 0.940 | [0.924, 0.953] |

Hipotezdeki "grup aralığı" yerine: her grup için seviye başına Wilson aralıkları yukarıdaki tabloda verilir; aşağıdaki tablo grubun seviye oranlarının ortalamasını, en düşük ve en yüksek seviye oranını (seviyeler arası aralık) verir.

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Niyet | Seviye sayısı | Seviye oranlarının ortalaması | En düşük seviye oranı | En yüksek seviye oranı |
|---|---|---|---|---|
| easy | 4 | 1.000 | 1.000 | 1.000 |
| normal | 3 | 0.956 | 0.877 | 1.000 |
| hard | 3 | 0.962 | 0.940 | 0.981 |

Grup ortalamaları niyet sırasını (easy ≥ normal ≥ hard) koruyor mu: hayır.

Niyet sırası ile ölçülen sıranın ayrıştığı seviye çiftleri (niyette A, B'den kolay; ölçülen kazanma oranı A < B): 3 / 33 çift.

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Seviye A | Niyet A | Greedy A | Seviye B | Niyet B | Greedy B |
|---|---|---|---|---|---|
| 08 | normal | 0.877 | 04 | hard | 0.981 |
| 08 | normal | 0.877 | 07 | hard | 0.964 |
| 08 | normal | 0.877 | 10 | hard | 0.940 |

**Önizleme 2**

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Seviye | Niyet | Greedy kazanma | %95 Wilson |
|---|---|---|---|
| 01 | easy | 1.000 | [0.996, 1.000] |
| 02 | easy | 1.000 | [0.996, 1.000] |
| 03 | normal | 1.000 | [0.996, 1.000] |
| 04 | hard | 0.992 | [0.984, 0.996] |
| 05 | easy | 1.000 | [0.996, 1.000] |
| 06 | normal | 0.989 | [0.980, 0.994] |
| 07 | hard | 0.969 | [0.956, 0.978] |
| 08 | normal | 0.896 | [0.876, 0.913] |
| 09 | easy | 1.000 | [0.996, 1.000] |
| 10 | hard | 0.929 | [0.911, 0.943] |

Hipotezdeki "grup aralığı" yerine: her grup için seviye başına Wilson aralıkları yukarıdaki tabloda verilir; aşağıdaki tablo grubun seviye oranlarının ortalamasını, en düşük ve en yüksek seviye oranını (seviyeler arası aralık) verir.

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Niyet | Seviye sayısı | Seviye oranlarının ortalaması | En düşük seviye oranı | En yüksek seviye oranı |
|---|---|---|---|---|
| easy | 4 | 1.000 | 1.000 | 1.000 |
| normal | 3 | 0.962 | 0.896 | 1.000 |
| hard | 3 | 0.963 | 0.929 | 0.992 |

Grup ortalamaları niyet sırasını (easy ≥ normal ≥ hard) koruyor mu: hayır.

Niyet sırası ile ölçülen sıranın ayrıştığı seviye çiftleri (niyette A, B'den kolay; ölçülen kazanma oranı A < B): 4 / 33 çift.

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Seviye A | Niyet A | Greedy A | Seviye B | Niyet B | Greedy B |
|---|---|---|---|---|---|
| 06 | normal | 0.989 | 04 | hard | 0.992 |
| 08 | normal | 0.896 | 04 | hard | 0.992 |
| 08 | normal | 0.896 | 07 | hard | 0.969 |
| 08 | normal | 0.896 | 10 | hard | 0.929 |

### S4. Ritim: ardışık seviyelerde Greedy kazanma oranı < 0,4

Simüle edilmiştir; gerçek oyuncu verisi değildir.

| Önizleme | Greedy kazanma oranı < 0.4 olan seviyeler | Ardışık çift sayısı |
|---|---|---|
| 0 | yok | 0 |
| 2 | yok | 0 |

Çiftlerin listesi yukarıdaki "Ritim raporu" bölümündedir; eşik tam 0,4 ise seviye sayılmaz (kazanma × 10 < N × 4).

### S5 ve S6. Kıl payı kayıp ve telafi sondası

Simüle edilmiştir; gerçek oyuncu verisi değildir.

k = 3 birim; sonda = kıl payı kayıpta 3 ek hamleyle kazanılan (aynı bot devam eder). Kıl payı kayıp oranı bir tanı metriğidir. Payda 0 ise "—".

| Seviye | Bot | Önizleme | Kayıp | Kıl payı kayıp | Kıl payı oranı (N'e göre) | Kıl payı / kayıp | Sondayla kazanılan | Sondayla kazanılan / kıl payı kayıp |
|---|---|---|---|---|---|---|---|---|
| 01 | random | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 01 | random | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 01 | greedy | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 01 | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 02 | random | 0 | 124 | 123 | 0.123 | 0.992 | 36 | 0.293 |
| 02 | random | 2 | 124 | 123 | 0.123 | 0.992 | 36 | 0.293 |
| 02 | greedy | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 02 | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 03 | random | 0 | 1 | 1 | 0.001 | 1.000 | 1 | 1.000 |
| 03 | random | 2 | 1 | 1 | 0.001 | 1.000 | 1 | 1.000 |
| 03 | greedy | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 03 | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 04 | random | 0 | 728 | 501 | 0.501 | 0.688 | 65 | 0.130 |
| 04 | random | 2 | 728 | 501 | 0.501 | 0.688 | 65 | 0.130 |
| 04 | greedy | 0 | 19 | 18 | 0.018 | 0.947 | 9 | 0.500 |
| 04 | greedy | 2 | 8 | 8 | 0.008 | 1.000 | 4 | 0.500 |
| 05 | random | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 05 | random | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 05 | greedy | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 05 | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 06 | random | 0 | 758 | 553 | 0.553 | 0.730 | 69 | 0.125 |
| 06 | random | 2 | 758 | 553 | 0.553 | 0.730 | 69 | 0.125 |
| 06 | greedy | 0 | 8 | 8 | 0.008 | 1.000 | 2 | 0.250 |
| 06 | greedy | 2 | 11 | 11 | 0.011 | 1.000 | 6 | 0.545 |
| 07 | random | 0 | 894 | 380 | 0.380 | 0.425 | 38 | 0.100 |
| 07 | random | 2 | 894 | 380 | 0.380 | 0.425 | 38 | 0.100 |
| 07 | greedy | 0 | 36 | 33 | 0.033 | 0.917 | 13 | 0.394 |
| 07 | greedy | 2 | 31 | 29 | 0.029 | 0.935 | 15 | 0.517 |
| 08 | random | 0 | 863 | 635 | 0.635 | 0.736 | 43 | 0.068 |
| 08 | random | 2 | 863 | 635 | 0.635 | 0.736 | 43 | 0.068 |
| 08 | greedy | 0 | 123 | 121 | 0.121 | 0.984 | 29 | 0.240 |
| 08 | greedy | 2 | 104 | 102 | 0.102 | 0.981 | 30 | 0.294 |
| 09 | random | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 09 | random | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 09 | greedy | 0 | 0 | 0 | 0.000 | — | 0 | — |
| 09 | greedy | 2 | 0 | 0 | 0.000 | — | 0 | — |
| 10 | random | 0 | 925 | 262 | 0.262 | 0.283 | 29 | 0.111 |
| 10 | random | 2 | 925 | 262 | 0.262 | 0.283 | 29 | 0.111 |
| 10 | greedy | 0 | 60 | 53 | 0.053 | 0.883 | 19 | 0.358 |
| 10 | greedy | 2 | 71 | 68 | 0.068 | 0.958 | 25 | 0.368 |

## Tanımlar ve sınırlar

- Kazanma: asıl hamlelerde (telafisiz, ücretli devamsız) hedefin tamamlanması. Aralık: %95 Wilson; aralıklar çoklu karşılaştırma için düzeltilmemiştir.
- Akış: kazanılıp 1..3 hamle kalan oyunların tüm oyunlara oranı (eşik VARSAYIM).
- Kıl payı kayıp: kazanılmayan ve asıl hamleler sonunda kalan birim <= k olan oyun; oran N'e ve kayıplara göre verilir. Bu bir tanı metriğidir, artırılacak hedef değildir.
- Telafi sonrası kazanma: kıl payı kayıplardan, 3 ek hamleyle (aynı bot devam eder) kazanılan pay; referans politikaların telafi tutarı VARSAYIM.
- Beceri duyarlılığı: WinRate(Greedy) − WinRate(Random). Random dolum önizlemesine bakmadığı için önizleme derinlikleri arasında aynı kaydı verir.
- Geçerlilik tehditleri: bot gerçek oyuncu değildir (öğrenmez, sıkılmaz, bırakmaz); k ve hedef birimleri keyfidir, hedef türleri karşılaştırılamaz; az seviye ve seviyeleri bota göre ayarlamak aşırı uyum yaratır.

## Koşu bilgisi

Bu bölüm araç çıktısının parçası değildir; elle eklenmiştir. Yukarıdaki bölümler `tools/run-sim.ps1` çıktısıdır.

- **Araç çıktısı kısmının sha256'sı** (bu bölüm eklenmeden önceki `summary.md`): `a00e0f0b9841a3fb80bd241d9355baacca805ecae14bb1c7f71d39574c2ab055`. Tam dosyanın (bu bölüm dahil) sha256'sı kendi içinde yazılamaz; özgün geliştirme geçmişindeki commit mesajında verilmiştir, bu depoda yoktur. Bu depoda doğrulama: dosyanın ilk 347 satırı (`## Koşu bilgisi` başlığından önceki boş satır dahil değil) yukarıdaki hash'i vermelidir. Bash: `head -n 347 docs/results/summary.md | sha256sum`. PowerShell: `$t = ((Get-Content -LiteralPath docs\results\summary.md -TotalCount 347 -Encoding UTF8) -join [char]10) + [char]10; $h = [Security.Cryptography.SHA256]::Create().ComputeHash((New-Object Text.UTF8Encoding($false)).GetBytes($t)); ($h | ForEach-Object { $_.ToString('x2') }) -join ''`.
- **Üretim yolu:** Bu özet YENİ OYUN KOŞULMADAN, mevcut `records.csv`'den `tools/run-sim.ps1 -ReportFrom docs/results/records.csv -Levels Assets/SweetSpot/Levels` (SimCli `-simReport`) ile yeniden üretilmiştir. İki ayrı üretimin `summary.md` çıktıları bayt düzeyinde aynıdır. Seviye klasörü yalnız seviye niyetlerini (tier, S3) okumak içindir; verilmezse özet bu bölümü içermez ve bu dosyadan farklı çıkar.
- **`records.csv`** değişmedi: 40 001 satır (başlık + 40 000 oyun), 4 003 173 bayt, sha256 `6237eeabce6df70365c1b2dfde91ca261e065b161233783d31af9c4a0abe284e` (LF satır sonlu; `.gitattributes` `docs/results/*` için LF zorlar).
- **Oyun koşusu** (önceki, resmi): `docs/results/sim-config.txt` ile 10 seviye × random, greedy × önizleme 0, 2 × N = 1000 (tohum 0..999) = 40 000 oyun. Hipotez dosyası (`hypothesis.md`, commit e7791d9) ve yapılandırma (commit ed916ad) o koşudan önce commit edilmiştir (bu iki commit özgün geliştirme geçmişindedir; bu depoda yok). Aynı yapılandırma iki kez koşuldu, `records.csv` ve (o günkü) `summary.md` sha256 değerleri iki koşuda aynıdır. İstisna yok (günlükte `SIM-HATA` yok).
- **Süre:** simülasyon 137 sn (oyun başına ≈ 3,45 ms), Unity süreci başlatma dahil 150 ve 146 sn. Bu süreler bu koşuda ölçüldü; bağımsız denetimde yeniden ölçülmedi.
- Bu dosya yalnız ölçülen değerleri raporlar; yorum içermez. Planlı soruların tanımı `hypothesis.md` §3'tedir (S1-S6); cevapları "Planlı sorular" bölümündedir.
