# Sweet Spot: görsel prompt'ları

Bu dosya, görsellerin bir görsel üretim aracında üretilmesi için yazılan ilk (v1) prompt'ları içerir. Üretilen görsellere göre oyunun görünüm katmanı kodlanır.

**Üretim sırası:** 3 (taş seti) → 1 (oyun ekranı referansı) → 2 (telafi teklifi ekranı).
Yalnız 3 numaralı görsel oyunda doğrudan kullanılır; 1 ve 2 referanstır (arayüzün nasıl görüneceği). Hiçbiri gelmezse oyun düz renkli yer tutucularla çalışır ("görsel bekleniyor").

**Ortak kurallar (üç prompt'ta da yazılı):**
- Sade, mat, yüksek kontrast; süs yok, parlak mücevher, kıvılcım, gradient, kayan ışık yok.
- Palet: sıcak kırık beyaz zemin, koyu antrasit metin, beş yumuşak ama canlı taş rengi. **Adaçayı yeşili yalnızca küçük bir vurgu** (ekranın en çok %6'sı).
- Renk körlüğü için her taş türünün **hem rengi hem şekli** ayrı olsun (daire, baklava, üçgen, kare, altıgen).
- Hiçbir mevcut oyuna (taç, kale, kral, kahraman) benzeyen öğe yok.
- Görsel üzerindeki yazı çok kısa ve okunaklı.

---

## 1. Oyun ekranı referansı (telefon, dikey)

Boyut: 1170×2532 (dikey, 9:19,5). Telefon çerçevesi olmasın, ekranın kendisi.

```
A premium mobile match-3 puzzle game screen, portrait 1170x2532, calm editorial style, no phone frame. Game name: Sweet Spot.

Layout from top to bottom:
- Safe-area top, then a clean top bar with two rounded pill chips: "Moves 14" and a goal chip showing one round coral tile icon and "x 12". The goal chip has a small sage-green accent (#8FA68E).
- A 9 by 9 game board of rounded-square tiles sitting on a soft matte warm-grey tray. Five tile types, each with a different color AND a different simple glyph shape inside: coral-red circle, deep-teal diamond, mustard-yellow triangle, plum square, leaf-green hexagon. Tiles are matte, slightly raised, soft shadow, no gloss, no sparkles.
- Above each of the 9 columns, a small faded preview strip showing the next 2 tiles that will fall into that column (smaller, about 50 percent opacity), with a tiny label "next" only at the left edge. This preview strip is the signature feature, it must be clearly visible but quiet.
- Three wooden crate obstacles on the board (simple, flat, one of them with a single crack).
- One tile pair mid-swap near the center, shown with a very subtle soft shadow shift, no motion blur.
- Bottom area: a short calm hint line: "What you see is what falls." and generous empty space.

Style: warm off-white background (#F4F1EA), charcoal text (#1F2328), rounded humanist sans, large readable type, generous spacing, very subtle paper grain on the background only. Sage green appears only as a small accent, under 6 percent of the screen. No crowns, no castles, no kings, no characters, no gradients, no ornaments, no glossy gems, no sparkle effects, no fake chart widgets. It must not resemble any existing match-3 game.
```

---

## 2. Telafi teklifi ekranı (alt sayfa)

Boyut: 1170×2532 (dikey). Aynı stil; oyun tahtası soluk olarak arkada.

```
Same visual system as the game screen: Sweet Spot match-3, portrait 1170x2532, no phone frame, warm off-white and charcoal, matte, calm, editorial.

Show the 9x9 board slightly dimmed behind a bottom sheet that rises from the bottom (rounded top corners, soft shadow). Sheet content, large readable type:
- Title: "Out of moves"
- One honest reason line: "You were 2 away. 3 losses in a row, so here is a free +3."
- Primary button (sage green #8FA68E, charcoal text): "Take +3 free moves"
- Secondary button (outlined, same size as primary): "Continue with +5 moves . 900 coins" with a small coin icon; the price is clearly visible.
- Tertiary neutral text button of EQUAL visual weight: "Leave level" (plain, not shaming, no red).

Strict rules: no countdown timer, no pulsing glow, no confetti, no shaming copy, no hidden prices, no fake urgency. The two offers are visually distinct and equally honest. Sage green stays under 6 percent of the screen. No crowns, castles or characters. Rounded humanist sans, generous spacing, nothing tiny.
```

---

## 3. Taş seti (oyunda doğrudan kullanılacak)

Boyut: 2400×1600 (yatay, 3:2). Düz, nötr zemin; ben sonra tek tek keserim.

```
A clean game asset sheet for a match-3 puzzle game, 2400x1600, flat neutral light-grey background (#E9E6DF), each asset centered in an equal-size cell with generous empty space between cells, front view, soft top-left light, matte finish, soft contact shadow, NO labels, NO text, NO borders between cells.

Row 1 (five tile types, rounded-square tiles, each a different color AND a different simple glyph shape inside):
1) coral-red tile with a circle glyph
2) deep-teal tile with a diamond glyph
3) mustard-yellow tile with a triangle glyph
4) plum tile with a square glyph
5) leaf-green tile with a hexagon glyph

Row 2 (special pieces):
6) wooden crate obstacle, intact (flat, simple planks)
7) the same crate, cracked once
8) horizontal line rocket booster (a rounded-square tile with a bold horizontal double arrow)
9) vertical line rocket booster (same style, vertical double arrow)
10) empty hole cell (a flat inset recess, board-tray color)

Style: calm, tactile, editorial, matte, consistent lighting and corner radius across all ten assets. Colors muted but clearly distinguishable from each other, readable at small size. Sage green (#8FA68E) only as a tiny accent on the rocket arrows. No gloss, no sparkles, no gradients, no ornaments, no crowns, no castles, no characters, no gems. Must not resemble any existing match-3 game.
```

---

## Notlar
- Renk körlüğü için hem renk hem şekil kullandık. Tasarım belgesindeki "harf mi şekil mi" sorusunun (§9, soru 5) bu prompt'lardaki cevabı **şekil**; sen farklı seçersen prompt'taki glyph'leri değiştir.
- Görselin kenarındaki yazıların bozuk çıkması olası; yalnız birkaç kısa yazı istedim. Bozuk çıkarsa görseli yine gönder, yazıyı kodla biz basacağız.
- Üretim aracı gerçek şeffaf arka plan vermiyorsa sorun değil: taş setinde düz nötr zemin bu yüzden istendi.
