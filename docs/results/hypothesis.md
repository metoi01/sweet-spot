# Hipotez ve başarı ölçütleri: bot düzeyi zorluk ölçümü (paket b)

Simüle edilmiştir; gerçek oyuncu verisi değildir.

Durum: **koşudan önce yazıldı ve commit edildi.** Bu dosyanın commit'i, `records.csv` ya da `summary.md` üreten ilk gerçek koşunun commit'inden önce gelir; özgün geliştirme geçmişinde `git log` bunu gösterir (bu depo tek bir ilk commit ile başlar; bkz. README, "Process note"). Sonuç görüldükten sonra bu dosyadaki hipotez ya da ölçüt **değiştirilmez**. Bir değişiklik gerekirse dosyanın sonundaki "Değişiklik kaydı"na tarihiyle ve "koşudan sonra" ibaresiyle eklenir; eski metin silinmez.

Kaynak: projenin ilk tasarım notu (bu depoda yer almaz; bkz. README) §5 (zorluk ölçümü), §6 (test planı), §11.1 (tatmin proxy'leri).

## 1. Temel ilke: sonuç ne olursa raporlanır

- Aşağıdaki sorular **yön söylemez**. "Önizleme kazanma oranını artırır" ya da "Greedy Random'dan iyidir" biçiminde bir beklenti yazılmamıştır; beklenen sonuç yoktur, ölçülen sonuç vardır.
- Her ölçüt iki yönü de karşılar: sonuç hangi yönde çıkarsa çıksın tabloya girer ve aynı ciddiyetle yorumlanır. Beklenmedik ya da istenmeyen bir sonuç (ör. Greedy'nin Random'dan **kötü** çıkması) silinmez, saklanmaz; olası nedeni (bot hatası mı, seviye mi) ayrıca incelenir ve raporlanır.
- Sonuca bakarak geriye dönük hipotez kurulmaz. Koşudan sonra yapılan her ek analiz raporda **"keşifsel, planlanmamış"** diye etiketlenir ve bu dosyadaki planlı karşılaştırmalarla aynı tabloya karıştırılmaz.
- Seviyeler (paket c) koşudan önce sabittir. Sonuca göre bir seviye değiştirilirse bu **yeni bir deneydir**: yeni yapılandırma, yeni koşu, yeni commit; ilk koşunun çıktısı da raporda kalır.

## 2. Ölçülen şey ve ölçülmeyen şey

Ölçülen: botların, deney yapılandırmasındaki her seviyeyi her tohumla **telafisiz** oynamasından çıkan ham kayıt (§5): kazanma, kullanılan ve kalan hamle, kalan hedef birimi, kazanmak için gereken en az ek hamle (`minExtraMovesToWin`), her `e = 0..E_max` için kalan birim (`remainingByExtra`), zincirleme derinliği ve etkinleşen booster sayısı. `E_max = RescueLimits.MaxExtraMoves + N` (N = seviyenin `continue` değeri).

Ölçülmeyen: gerçek oyuncu davranışı, tutma, gelir, tatmin duygusu. Hiçbir sonuç bu kavramlar hakkında iddia olarak sunulmaz. Politika karşılaştırması (None, FixedExtraMoves, FrustrationGated, RewardedAd, Adaptive) bu paketin konusu değildir; o, ham kaydı `PolicyReplay` ile okuyan paket (f)'nin işidir ve kendi hipotez dosyasına (`docs/results/hypothesis-cohort.md`) sahiptir.

**`AdaptiveRescuePolicy` için ayrı başarısızlık ölçütü** `docs/owner-failure-criterion.md` dosyasındadır (henüz yazılmadı; `AdaptiveRescuePolicy` değerlendirmesi için). Bu dosya o politikayı değerlendirmez; ölçüt yazıldığında paket (f) ona atıf yapar. Bu koşunun kanıtı, politika kararında yalnız **girdi** olarak (zorluk ve kıl payı dağılımı) kullanılabilir.

## 3. Planlı sorular ve başarı ölçütleri

Her soru için "ne gözlenirse ne denir" iki yönlü yazılmıştır. Aralıklar %95 Wilson aralığıdır; çoklu karşılaştırma için **düzeltilmemiştir** (bkz. §6). "Aralıklar örtüşmüyor" ifadesi resmi bir anlamlılık testi değil, kaba bir ayırt edilebilirlik ölçütüdür.

**S1. Açık Dolum önizlemesi, botun kazanma oranını değiştirir mi?** (Greedy, önizleme 2 ve 0, aynı seviye, aynı tohumlar.)
- Ölçü: `WinRate(Greedy, P=2) − WinRate(Greedy, P=0)`, seviye başına.
- Aralıklar örtüşmüyorsa: "bu çözünürlükte ayırt edilebilir fark var"; işareti (artış ya da azalış) olduğu gibi raporlanır.
- Aralıklar örtüşüyorsa: "bu çözünürlükte ayırt edilemedi" (etkinin yokluğu iddia edilmez; N = 1000'de aralık yarı genişliği ≈ 0,031 (yaklaşık 3,1 yüzde puanı)).
- Kontrol (beklenen eşitlik, hata denetimi): Random bot dolumu görmez, bu yüzden Random'ın kayıtları önizlemeden bağımsız **birebir aynı** olmalıdır. Farklıysa koşu hatalıdır, S1 yorumlanmaz.

**S2. Seviye başına beceri duyarlılığı nedir?** (`WinRate(Greedy) − WinRate(Random)`, önizleme başına.)
- Fark sıfıra yakınsa (mutlak değer < 0,05, VARSAYIM) "o seviyede sonuç bu bot çiftiyle beceriden çok şansa bağlı".
- Fark belirgin pozitifse "bu bot çiftiyle beceri sonucu ayırıyor"; belirgin **negatifse** (Greedy Random'dan kötü) bu bir bulgudur ve bot ya da seviye hatası olasılığı ayrıca incelenir; sonuç gizlenmez.
- Ölçü botlara özgüdür; "oyuncu becerisi" iddiası değildir.

**S3. Seviye başına kazanma oranı, seviyenin `tier` niyetiyle uyumlu mu?** (Greedy, her önizleme.)
- Ölçü: `easy`, `normal`, `hard` gruplarının Greedy kazanma oranı aralıkları. Niyet (easy, normal, hard sırası) ile ölçülen sıra uyuşuyorsa "uyumlu"; uyuşmuyorsa "uyumsuz" ve uyumsuz seviyeler listelenir. Her iki durum da raporlanır; uyumsuzluk paket (c)'ye geri bildirimdir, bu koşunun düzeltmesi değildir.

**S4. Ritim: ardışık iki seviyenin Greedy kazanma oranı da 0,4'ten küçük müdür?** (§7 teslim ölçütü, §11.1 ritim proxy'si; eşik VARSAYIM.)
- Ritim raporu çiftleri listeler. Liste boşsa "çift yok" yazılır; doluysa çiftler (c)'ye geri bildirim olarak verilir. İki sonuç da olduğu gibi raporlanır. Eşik tam 0,4 ise çift sayılmaz (karşılaştırma tamsayıyla `kazanma × 10 < N × 4`).

**S5. Kıl payı kayıp oranı seviyelere nasıl dağılıyor?** (`k = 3` birim, VARSAYIM.)
- Kıl payı oranı (N'e göre) ve kayıplar içindeki payı seviye başına raporlanır. Bu bir **tanı** metriğidir: artırılacak ya da azaltılacak hedef değildir (§1 anti-hedefler). Kayıp uzaklık histogramı yanında verilir. Bir yön beklentisi yoktur.

**S6. Telafi sondası: kıl payı kayıplar +3 ek hamleyle ne kadar kurtarılabiliyor?** (referans politikaların +3 değeri, VARSAYIM.)
- Ölçü: kıl payı kayıplar içinde `1 <= minExtraMovesToWin <= 3` olanların payı. Bu bir politika değerlendirmesi değil, ham kayıttan türeyen bir **sonda**dır; yorum yalnız "bu botla bu seviyede +3 hamlenin eriştiği pay" biçimindedir. Kıl payı kayıp yoksa tanımsızdır (rapor "—" yazar).

## 4. Altyapı ölçütleri (başarısızlık = koşu geçersiz)

Bunlar hipotez değil, koşunun kabul şartıdır; biri sağlanmazsa o koşunun sayıları kullanılmaz.
- **Belirlenimlilik:** aynı yapılandırma iki kez koşulur; `records.csv` ve `summary.md` bayt düzeyinde aynı olmalıdır (tr-TR kültüründe de; testlerde kanıtlanmıştır).
- **Geçerli hamle:** botlar yalnız geçerli hamle oynar; geçersiz hamle koşuyu durdurur.
- **Maskeleme:** Greedy yalnız oyuncunun da gördüğü dolum önizlemesini bilir (`MaskedOracle`); bunu bozan bir hata bulunursa Greedy sonuçları geçersizdir.
- **Şema:** CSV başlığı §5'teki sütun adları ve sırasıyla birebir aynıdır; `remainingByExtra` ve ...`ByExtra` sütunları `E_max + 1` değer taşır.

## 5. Deney düzeni

- Seviyeler: `Assets/SweetSpot/Levels/*.level.txt` (paket c), dosya adına göre ordinal sıra = seviye sırası. Bu dosyanın yazıldığı sırada gerçek seviyeler bu dalda yoktur; koşu, seviye paketi (c) birleştirildikten sonra yapılır.
- Botlar: `random`, `greedy` (MVP; `LookaheadBot` genişletme listesinde, bu koşuda yok).
- Önizleme derinlikleri: 0 (mekanik kapalı, kontrol) ve 2 (varsayılan, VARSAYIM). Aynı seviye dosyası her iki derinlikte oynanır; yalnız botun gördüğü değişir.
- Tohumlar: `0 .. N-1`, N = 1000 (VARSAYIM). Tüm hücreler (seviye × bot × önizleme) aynı tohumları kullanır (eşli tasarım). Hesap: p = 0,5'te %95 aralığın yarı genişliği ≈ 1,96·√(0,25/1000) ≈ 0,031 (yaklaşık 3,1 yüzde puanı).
- Yük: 10 seviye × 2 bot × 2 önizleme × 1000 = 40 000 oyun; her kayıpta en çok `E_max` (5 + N) ek hamle. Süre koşuda ölçülür ve rapora yazılır; ölçülmeden N artırılmaz.
- Yapılandırma: `tools/run-sim.ps1 -Config <yapılandırma>`; çıktı `records.csv` (ham kayıt) ve `summary.md` (özet). Koşu parametreleri çıktıdan bağımsız olarak yapılandırma dosyasında tutulur ve koşu commit'ine eklenir.
- Tekrar: aynı yapılandırma iki kez koşulur, çıktılar bayt düzeyinde karşılaştırılır (§4).
- Sıra: (1) bu dosya commit edilir, (2) koşu, (3) çıktı ve yorum commit edilir. Bu sıranın tersi geçersizdir.

## 6. Geçerlilik tehditleri (sonuç ne olursa geçerli)

- **Bot gerçek oyuncu değildir:** öğrenmez, sıkılmaz, bırakmaz; Greedy tek hamle ileriye bakar. Sonuçlar "bu botlarla" cümlesiyle okunur.
- **Beceri basamakları keyfidir:** Random ve Greedy iki nokta; arada ve ötede oyuncu vardır.
- **`k`, akış eşiği, ritim eşiği, +3 sonda tutarı ve hedef birimleri keyfidir (VARSAYIM);** hedef türleri (renk toplama, engel temizleme) aynı ölçekte değildir, seviyeler arası kıyas ihtiyatla yapılır.
- **Az seviye, aşırı uyum:** 10 seviye küçük bir örnektir; seviyeleri bota göre ayarlamak sonucu kendi içine kapatır (§1: koşudan sonra seviye ayarı yeni deneydir).
- **Çoklu karşılaştırma:** planlı karşılaştırma sayısı büyüktür (S1 ve S2 seviye başına, ≈ 10 × 3 aralık çifti); aralıklar düzeltilmemiştir, bu yüzden tek tek "ayırt edilebilir" çıkan sonuçlardan bazıları şans eseri olabilir.
- **Ölçüm hatası riski:** maskeleme hatası botu hile yapan bota çevirir (ayrı testle korunur); zincirleme derinliği ve booster sayımı olay listesinden sayılır, kaçırılan olay türü kutlama metriğini eksik gösterir.
- **Bilinmeyen taş modeli:** Greedy önizleme ötesindeki dolumu "bilinmeyen" (hiçbir şeyle eşleşmeyen) taşla görür; bu, görünmeyen dolumdan gelebilecek zincirlemeyi yok sayar ve botu önizleme ötesinde kötümser yapar. Ayrıca maskeli klonda hamle kalmazsa karıştırma gerçek tohumu kullanır. İkisinin sonuca etkisi ölçülmedi; yönü ve büyüklüğü önceden söylenmez, sonuçlar bu modelle okunur.
- **Mevcut herhangi bir oyunla kıyas imkânsızdır;** bu çalışma hiçbir mevcut oyun hakkında iddia taşımaz.

## 7. Raporlama taahhüdü

`summary.md` her seviye × bot × önizleme hücresini (N, kazanma + Wilson, kalan hamle, akış, kıl payı, telafi sondası), beceri duyarlılığı tablosunu, ritim raporunu ve kayıp histogramını **koşunun tamamı için** verir; seçerek rapor edilmez. Planlı sorular (S1-S6) sonuç olumlu, olumsuz ya da belirsiz olsun cevaplanır.

## Değişiklik kaydı

(Boş: bu dosya ilk koşudan önce yazılmıştır.)
