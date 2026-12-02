# Sweet Spot: görsel prompt'ları v2 (tatlı, çizgi film)

v1 (docs/image-prompts.md) bilerek soğuk ve mat yazılmıştı; sonuç istenen tatlılıkta değildi. Bu sürüm: parlak, dolgun, 3D çizgi film şekerci/pastane teması.

**Tema:** Şekerci. Taşlar şekerleme. Beş taşın SİLUETİ farklı (yuvarlak, elmas, üçgen, kare, altıgen), böylece renk körlüğü için ikinci ipucu şeklin kendisidir; ayrıca içine glyph çizilmez.

**IP güvenliği (tüm prompt'larda yazılı):** Mevcut hiçbir oyunun taç, kale, kral, karakter ya da maskot öğesi yok; yalnız tür olarak parlak ve dolgun çizgi film stili.

**Dürüstlük kuralı (görünüm değil, ilke; estetikten bağımsız kalır):** Telafi ekranında üç seçenek EŞİT boyda ve eşit okunur; geri sayım, konfeti, baskı dili, gizli fiyat yok.

**Üretim sırası:** 3 (taş seti) → 4 (arka plan ve tahta çerçevesi) → 1 (oyun ekranı) → 2 (telafi ekranı). Her biri ayrı üretilsin. Yalnız 3 ve 4 oyunda doğrudan kullanılır.

---

## 3. Taş seti (2400×1600, yatay)

```
A game asset sheet for a casual match-3 puzzle game, 2400x1600, flat soft-lavender background (#E9E1F5), each asset centered in an equal-size cell with generous space, front view, NO labels, NO text, NO borders between cells.

Style: bright, glossy, chunky 3D cartoon, like a premium mobile puzzle game: rounded plump forms, soft inner glow, crisp white specular highlights, subtle thick soft outline, vivid saturated colors, a gentle drop shadow under each piece. Theme: a sweet shop; every tile is a sweet treat. Warm, cheerful, delicious, never scary.

Row 1 (five tile types, each with a clearly DIFFERENT SILHOUETTE and a different color, readable at tiny size):
1) red: a round glossy cherry gumball (circle silhouette) with a tiny green stem
2) blue: a faceted blue rock-candy crystal (diamond silhouette)
3) yellow: a lemon cake slice or lemon wedge (triangle silhouette)
4) purple: a grape jelly cube with a shiny wobble highlight (square silhouette)
5) green: a mint honeycomb candy (hexagon silhouette)

Row 2 (special pieces, same style):
6) a wrapped pastry gift box obstacle with a pink ribbon, intact
7) the same gift box, ribbon snapped and corner cracked, still holding together
8) a horizontal striped candy rocket (red and white stripes, a bold arrow on it pointing left and right)
9) a vertical striped candy rocket (same, arrow pointing up and down)
10) an empty hole cell: a cute round-cornered dent in a sugar board, empty

All ten assets share the same lighting from top-left, the same level of gloss and the same plump proportions. Colors vivid but each clearly distinguishable from the others. NO crowns, NO castles, NO kings, NO characters or mascots, NO faces, NO text. It must not copy any existing game; only the general bright glossy cartoon genre.
```

---

## 4. Arka plan ve tahta çerçevesi (1170×2532, dikey, arayüz yok)

```
A vertical mobile game background, 1170x2532, NO UI, NO text, NO characters, NO crowns or castles. A sweet-shop candy land seen in soft focus: a pastel sky gradient from peach-pink at the top to cream-lavender at the bottom, soft fluffy cotton-candy clouds, a few distant gentle hills made of frosting and sprinkles, tiny floating sugar sparkles kept very subtle. Bright, cheerful, glossy cartoon style, low contrast and calm in the center so a game board can sit on top and stay readable.

Produce only the scenery as one clean image. Keep the central 70 percent of the image quiet (soft gradient, a few faint clouds), with the decoration concentrated near the top and bottom edges.
```

**Tahta çerçevesi için ayrı üretim** (yalnız çerçeve, orta boş):

```
A decorative game-board frame asset for a mobile match-3 game, 1170x1170, transparent-looking flat soft-lavender background (#E9E1F5), front view. A square board tray made of warm chocolate and waffle with a thick glossy caramel rim and a soft frosting edge, rounded corners, plump chunky 3D cartoon style with crisp white highlights, a subtle thick soft outline. The center of the tray is a flat empty inset in a slightly darker cream color, completely empty, ready for a 9 by 9 grid of tiles. NO tiles, NO text, NO characters, NO crowns, NO castles. Must not copy any existing game.
```

---

## 1. Oyun ekranı referansı (1170×2532, dikey)

```
A mobile match-3 puzzle game screen, portrait 1170x2532, no phone frame, bright glossy chunky 3D cartoon style like a premium mobile puzzle game, sweet-shop candy theme. Game name: Sweet Spot.

Background: soft pastel peach-to-lavender candy sky with faint cotton-candy clouds, calm and low contrast in the middle.

Layout from top to bottom:
- A cute chunky title banner "Sweet Spot" in a rounded bubbly display font (cream-pink icing letters with a soft thick outline), not too large.
- Two glossy rounded pill chips under it: "Moves 14" and a goal chip showing one red cherry gumball icon and "x 12". Chips look like glossy candy plates with big readable numbers.
- Directly above the board a clearly visible but quiet "next" strip: for each of the 9 columns, the next 2 tiles that will fall, drawn smaller and semi-transparent on a soft frosted bar, with a tiny label "next" at the left. This is the signature feature.
- A 9 by 9 board inside a warm chocolate-waffle tray with a glossy caramel rim. The tiles are sweets with five different silhouettes and colors: red cherry gumball (round), blue rock-candy crystal (diamond), yellow lemon wedge (triangle), purple grape jelly cube (square), green mint honeycomb (hexagon). Three wrapped pastry gift-box obstacles with pink ribbons (one with a cracked corner). One tile pair mid-swap in the center with a soft shadow shift.
- Bottom: a short hint line on a small cream plaque: "What you see is what falls."

Colors vivid and cheerful, rich but not muddy; big readable text, generous spacing, glossy highlights everywhere but controlled. NO crowns, NO castles, NO kings, NO characters or mascots, NO faces. It must not copy any existing game; only the general bright glossy cartoon genre.
```

---

## 2. Telafi teklifi ekranı (1170×2532, dikey)

```
Same visual system as the Sweet Spot game screen: portrait 1170x2532, no phone frame, bright glossy chunky 3D cartoon, sweet-shop candy theme, pastel peach-lavender candy sky.

Show the 9x9 candy board slightly dimmed behind a bottom sheet that rises from the bottom (large rounded top corners, cream frosting-like surface with a glossy edge, soft shadow). Sheet content with big readable type in a rounded friendly display font:
- Title: "Out of moves"
- One honest reason line: "You were 2 away. 3 losses in a row, so here is a free +3."
- THREE buttons of EXACTLY the same size and the same text weight, stacked with equal spacing: (a) "Take +3 free moves" (b) "Continue with +5 moves . 900 coins" with a small coin icon, the price clearly visible (c) "Leave level". All three have the same glossy plate shape and the same text contrast. Visual distinction only by a small accent: the free option has a subtle mint-green fill, the other two a white fill with a visible colored border. None is faded, none is smaller, none is red.

Strict rules: no countdown timer, no pulsing glow, no confetti, no sparkle bursts around the buttons, no shaming copy, no hidden prices, no fake urgency, no characters or faces. No crowns, no castles. It must not copy any existing game.
```

---

---

## 5. Arayüz kiti: çip, düğme, panel plakaları (2400×1600, yatay)  [FAZ 2]

Oyunda yazılar kodla basılır; plakalar BOŞ olmalı (yazı yok). 9-dilim (9-slice) ile esnetileceği için köşeler yuvarlak, orta kısım düz ve tekdüze olmalı.

```
A UI kit asset sheet for a casual mobile match-3 game, 2400x1600, flat soft-lavender background (#E9E1F5), each asset centered in its own cell with generous space, front view, NO text, NO labels, NO icons on the plates, NO characters. Same style as an approved sweet-shop game: bright, glossy, chunky 3D cartoon, crisp white specular highlights, a subtle thick soft outline, a gentle drop shadow under each piece. Plates are EMPTY with a perfectly flat, uniform center area so they can be stretched (9-slice friendly) and rounded corners.

Row 1 (wide pill plates, each about 4:1):
1) HUD chip plate: glossy cream pill with a soft pink rim, empty
2) button plate A, normal state: glossy mint-green filled pill with a soft purple rim, empty
3) button plate A, pressed state: same but slightly darker and flatter, as if pushed in
Row 2 (same size pill plates):
4) button plate B, normal state: glossy white-cream pill with a visible purple-pink rim, empty
5) button plate B, pressed state: same but slightly darker and flatter
Row 3:
6) a big bottom-sheet panel: wide cream panel with large rounded top corners and a scalloped white icing edge along the top, flat uniform cream body, empty (about 3:2)
7) a frosted translucent preview bar: a wide rounded glassy bar with a soft white rim, empty (about 6:1)
8) a small cream hint plaque: a wide rounded plaque with a thin pink rim, empty (about 5:1)
9) a gold coin icon: glossy round gold coin with a simple embossed star, plump 3D cartoon

All assets share the same lighting from top-left, the same gloss level and the same warm palette: cream, pink, mint, lavender, deep plum accents. Text will be added later in deep plum (#5A1038). NO crowns, NO castles, NO characters, NO faces, NO text. It must not copy any existing game; only the general bright glossy cartoon genre.
```

---

## 6. Başlık logosu (1600×640, yatay)  [FAZ 2]

```
A game title logo for "Sweet Spot", 1600x640, flat soft-lavender background (#E9E1F5), the logo centered with generous margin. Chunky bubbly rounded display lettering that looks like cream icing piped onto a glossy strawberry-pink syrup banner, with a few colorful sprinkles and a soft thick outline and crisp white highlights; the strawberry-pink syrup drips slightly along the bottom edge. Bright, glossy, cheerful 3D cartoon style. Text exactly: Sweet Spot (two words, correct spelling). No other text, no tagline, no characters, no mascots, no crowns, no castles. It must not copy any existing game's logo.
```

---

## Notlar
- Taş setinde silüetler farklı olduğu için oyunda glyph çizilmez; sprite'lar kullanıldığında yer tutucu şekil çizimi kalkar.
- Üretici şeffaf arka plan veremezse düz lavanta zemin yeterlidir; kesim için `ArtSlicer` kullanılır.
- Görsel üzerindeki yazılar bozuk çıkabilir; yazılar görselden değil, oyunda kodla basılır.

---

## 7. Masaüstü yatay arka plan (2560×1440, yatay)  [İSTEĞE BAĞLI]

Dikey arka plan (4) masaüstünde ortadan kesilip düz pembe kalıyor. Bu görsel yalnız geniş pencereler için; telefon dikey olanı kullanmaya devam eder.

```
A wide landscape mobile-game background for desktop, 2560x1440, NO UI, NO text, NO characters, NO crowns or castles. The same sweet-shop candy land as the approved portrait background: a soft pastel sky from peach-pink at the top to cream-lavender at the bottom, fluffy cotton-candy clouds and a few gentle frosting hills with colorful sprinkles. Bright, cheerful, glossy cartoon style, low contrast and calm in the CENTER 50 percent of the image (a square game board will sit there), with the decoration (clouds, hills, a few sugar sparkles) concentrated at the left and right thirds and along the very top and bottom edges. Seamless left-right balance. Must not copy any existing game; only the general bright glossy cartoon genre.
```
