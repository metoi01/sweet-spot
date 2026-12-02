# Sweet Spot

A small, tested match-3 game core in Unity 6000.3.29f1 and C#, plus a simulation layer that measures "honest difficulty": rescue policies (a limited, visible free or ad-backed extra-move offer that sits next to a paid continue, never replacing it) are evaluated with bots and with a simulated player cohort. The game adds one mechanic, Open Refill: the next tiles that will fall into each column are shown above it, and the refill sequence of a column depends only on the seed and the column, never on the player's moves. This repository is a portfolio project for Unity/C# software engineering roles; it is a product proposal and a simulation study, not a shipped game.

Everything quantitative in this README is quoted from a file in this repository (the source is named next to each number). The one exception is the test counts: they are reproducible with `tools\run-tests.ps1`, but the result XML is not committed. All results are from simulation and are not real player data.

<table align="center">
<tr>
<td valign="middle"><img src="docs/img/telefon-acik-ana-ekran.jpg" alt="Sweet Spot on a phone, light theme: home screen" width="180"></td>
<td valign="middle"><img src="docs/media/oyun-oynanis.gif" alt="Gameplay clip, phone, light theme: the player swaps two tiles, a match clears and the tiles from the Open Refill strip fall in; the moves chip counts down and the crate chip goes from 3 to Tamam" width="220"></td>
<td valign="middle"><img src="docs/img/telefon-acik-oyun.jpg" alt="Sweet Spot on a phone, light theme: game screen with the Open Refill strip above the board" width="180"></td>
</tr>
</table>

<p align="center">Home screen, a gameplay clip and the game screen on a phone, light theme. More clips and views in <a href="#screenshots">Screenshots</a>.</p>

## Why

Players of match-3 games sometimes describe difficulty as arbitrary or "rigged" (Turkish: "ayarlı"); how common that perception is was not measured in this work. This project accuses no one. It asks how a rescue offer could be designed so that it is honest and measurable, and what it costs in revenue and retention (in simulation).

Whether the Open Refill mechanic exists in any other game could not be verified; no claim is made about any existing game.

**Name.** In a public web search on 2026-11-30 (the results are not saved in this repository), no match-3 or puzzle game called "Sweet Spot" was found in the App Store. The search did find apps with the same or a similar name in other fields (for example golf-booking software, a coffee-brewing tool, a spot-the-difference puzzle) and US trademark registrations. An official trademark search (TÜRKPATENT, EUIPO, TMview) could not be made, so whether the name is free to use is not verified. This is a portfolio project, not a commercial release; releasing it would need an official trademark search first.

## What is inside

| Assembly (folder under `Assets/SweetSpot/`) | Role | Engine references |
|---|---|---|
| `SweetSpot.Core` (`Core/`) | Deterministic game rules: board, matching, gravity, boosters, goals, level parser, `GameSession`, events, rescue policies, counter-based RNG | none (`noEngineReferences: true`) |
| `SweetSpot.Sim` (`Sim/`) | Headless runner, `RandomBot`, `GreedyBot`, `MaskedOracle` (information boundary), metrics with Wilson intervals, CSV and Markdown reports | none |
| `SweetSpot.Cohort` (`Cohort/`) | Parametric player-cohort model, `PolicyReplay`, sensitivity sweeps, breakpoints, satisfaction proxies | none |
| `SweetSpot.View` (`View/`) | UI Toolkit view: board presenter, spring-based motion, sprite tile skin (`SpriteTileSkin`), 9-slice UI plates, rescue sheet, keyboard and pointer input | yes |
| Levels (`Levels/*.level.txt`) | 10 plain-text levels | data |
| Editor (`Editor/Sim/`, `View/Editor/`) | `SimCli` batch entry point, scene builder, art slicer (`ArtSlicer`) | editor only |
| Tests (`Tests/Core`, `Sim`, `Cohort`, `Levels`, `View`) | EditMode tests, one assembly per layer | editor only |
| Art sources (`art-source/`, outside `Assets/`) | Source images of the sweet-shop art and the notes on how they are sliced | data |

Dependency direction: `View -> Core`, `Sim -> Core`, `Cohort -> Core`, `Core -> nothing`. Details: [docs/architecture.md](docs/architecture.md).

**Data-driven extension.** A new tile that reuses an existing behaviour is data: a `PieceDefinition` (id, glyph, behaviour key, colour id, hit points, flags) added to the `PieceRegistry`, then its glyph in a level file. A new behaviour is a new `IPieceBehavior` plus a registration; a new booster is a new `IBoosterRecipe` plus a behaviour plus a registration. Evidence is a test, `Tests/Core/Extension/ExtensionProofTests.cs`, that registers a two-hit `Crate` (glyph `C`) and an L/T-five bomb recipe from the test assembly only and checks that a level using `C` parses, the crate breaks on the second hit, and the bomb spawns. The `MatchGroup` shape set is fixed (`Line`, `LOrT`); a booster that needs a new shape would change `MatchFinder`. Level format: [docs/level-format.md](docs/level-format.md).

## Screenshots

Captured from the Unity view by the `[Explicit]` test `Assets/SweetSpot/Tests/View/ScreenshotTests.cs` (phone: 390x844 logical at 2x; desktop: 1280x800 at 1x). In-game text is Turkish; translations are given under each image. All 34 files (`ls screenshots | wc -l`) are in [screenshots/](screenshots/): the same eight screens on a phone (16 files) and on a desktop window (16 files), each in light and dark theme, plus two more window sizes of the light game screen (949x730 and 1920x1080). File names are `<device>-<theme>-<screen>.png` with device `telefon` (phone) or `masaustu` (desktop), theme `acik` (light) or `koyu` (dark), and screen `ana-ekran` (home), `ayarlar` (settings), `oyun` (game), `hareket` (a single frame during a move), `telafi` (rescue sheet), `ogretici`, `ogretici-hedef` and `ogretici-serit` (the three tutorial steps). The images below are scaled JPEG copies in [docs/img/](docs/img/) (34 files, one per screenshot; phone 480 px wide, desktop 1000 px wide; about 3.5 MB in total); the full-size PNG originals are in `screenshots/`.

The view uses a bright, glossy cartoon sweet-shop theme: five sweets as the colour tiles (cherry gumball, rock-candy crystal, lemon wedge, grape jelly cube, mint honeycomb; each colour also has its own silhouette: round, diamond, triangle, square, hexagon), a wrapped gift box as the crate obstacle (with a cracked version for a damaged one), two striped candy rockets as boosters (a horizontal rocket is visible on the board in the tutorial screenshots after the first move), a waffle-and-caramel board frame, a candy-sky background and a logo. The sources and how they were made are in the Art section below.

### Gameplay clips

The clips are scripted moves played through the real game logic and view, recorded frame by frame with a fixed time step (`tools/make-videos.ps1`, `CaptureTests`); they are not a screen recording of a person playing.

<table>
<tr>
<td align="center" valign="top"><img src="docs/media/oyun-oynanis.gif" alt="Gameplay clip, phone, light theme: two moves on the game screen" width="220"></td>
<td align="center" valign="top"><img src="docs/media/kurtarma-sayfasi.gif" alt="Gameplay clip, phone, light theme: the last move, then the Hamlen bitti rescue sheet opens with three buttons" width="220"></td>
<td align="center" valign="top"><img src="docs/media/ogretici.gif" alt="Gameplay clip, phone, light theme: tutorial step 1 with two ringed tiles, the swap, then the goal card and the strip card" width="220"></td>
<td align="center" valign="top"><img src="docs/media/oyun-oynanis-koyu.gif" alt="Gameplay clip, phone, dark theme: two moves on the game screen" width="220"></td>
</tr>
<tr>
<td align="center" valign="top"><code>oyun-oynanis</code> (= gameplay)<br>Two moves: a swap, a match, falling tiles; the tiles that fall in are the ones the "Sıradaki taşlar" strip showed beforehand (checked in <code>CaptureTests</code> before the move is played). The crate chip goes from 3 to "Tamam".<br><a href="docs/media/oyun-oynanis.mp4">MP4</a></td>
<td align="center" valign="top"><code>kurtarma-sayfasi</code> (= rescue sheet)<br>The last move, then the "Hamlen bitti" sheet opens with three equal buttons; the source comments state there is no countdown, confetti or pulsing.<br><a href="docs/media/kurtarma-sayfasi.mp4">MP4</a></td>
<td align="center" valign="top"><code>ogretici</code> (= tutorial)<br>Tutorial step 1 (two ringed tiles) and the swap, then the card on the goal chip (step 2) and the card on the strip (step 3).<br><a href="docs/media/ogretici.mp4">MP4</a></td>
<td align="center" valign="top"><code>oyun-oynanis-koyu</code> (= gameplay, dark theme)<br>The same two moves as <code>oyun-oynanis</code>, in the dark theme.<br><a href="docs/media/oyun-oynanis-koyu.mp4">MP4</a></td>
</tr>
</table>

The GIFs are 320x693 (261 to 724 KB each), the MP4 links are the higher-quality 390x844 versions (116 to 185 KB each). The eight files in [docs/media/](docs/media/) are about 2.2 MB together (2204932 bytes, `ls -l docs/media`). To record and encode them again (Unity with graphics, not `-nographics`, and ffmpeg):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tools\make-videos.ps1
```

### Tour: home, game, rescue sheet

<table>
<tr>
<td valign="top"><img src="docs/img/telefon-acik-ana-ekran.jpg" alt="Phone, light theme: home screen" width="240"></td>
<td valign="top"><img src="docs/img/telefon-acik-oyun.jpg" alt="Phone, light theme: game screen" width="240"></td>
<td valign="top"><img src="docs/img/telefon-acik-telafi.jpg" alt="Phone, light theme: rescue sheet" width="240"></td>
</tr>
<tr>
<td valign="top"><b>Home screen.</b> Three buttons: "Oyna" (= play), "Nasıl oynanır" (= how to play), "Ayarlar" (= settings).</td>
<td valign="top"><b>Game screen.</b> The strip "Sıradaki taşlar" (= upcoming tiles) above the 9x9 board shows the next two refill tiles per column (Open Refill).</td>
<td valign="top"><b>Rescue sheet.</b> "Hamlen bitti" (= you are out of moves): three buttons of the same height and type weight; no countdown, confetti or pulsing.</td>
</tr>
</table>

### Tour: tutorial

The tutorial is shown once and teaches by playing: the player makes the first move on the real board, and the next two steps explain what that move did.

<table>
<tr>
<td valign="top"><img src="docs/img/telefon-acik-ogretici.jpg" alt="Phone, light theme: tutorial step 1, two ringed tiles to swap" width="240"></td>
<td valign="top"><img src="docs/img/telefon-acik-ogretici-hedef.jpg" alt="Phone, light theme: tutorial step 2, the goal chip is ringed" width="240"></td>
<td valign="top"><img src="docs/img/telefon-acik-ogretici-serit.jpg" alt="Phone, light theme: tutorial step 3, four columns of the refill strip are ringed" width="240"></td>
</tr>
<tr>
<td valign="top"><b>Step 1.</b> Two tiles are ringed: "Halkalı iki taşın yerini değiştir: birini ötekinin üstüne sürükle ya da ikisine sırayla dokun" (= swap the two ringed tiles: drag one onto the other, or tap both in turn). The player makes the move.</td>
<td valign="top"><b>Step 2.</b> The goal chip is ringed: "Hedefin bu çipte. Hamlen 1 kutu açtı; kalan 2." (= your goal is on this chip; your move opened 1 crate, 2 remain). The chips now read moves 17, crates 2.</td>
<td valign="top"><b>Step 3.</b> Four columns of the strip are ringed: "her sütuna düşecek sonraki 2 taş burada önceden görünür" (= the next 2 tiles to fall into each column are shown here in advance).</td>
</tr>
</table>

### Tour: dark theme

<table>
<tr>
<td valign="top"><img src="docs/img/telefon-koyu-ana-ekran.jpg" alt="Phone, dark theme: home screen" width="240"></td>
<td valign="top"><img src="docs/img/telefon-koyu-oyun.jpg" alt="Phone, dark theme: game screen" width="240"></td>
<td valign="top"><img src="docs/img/telefon-koyu-telafi.jpg" alt="Phone, dark theme: rescue sheet" width="240"></td>
</tr>
<tr>
<td valign="top"><b>Home screen, dark.</b> A flat deep-plum background replaces the candy-sky image; the logo and buttons are the same art.</td>
<td valign="top"><b>Game screen, dark.</b> The chips, the strip and the frame use the same art as in the light theme.</td>
<td valign="top"><b>Rescue sheet, dark.</b> The same cream plates and the same three buttons as in the light theme.</td>
</tr>
</table>

### Tour: desktop

<table>
<tr>
<td valign="top"><img src="docs/img/masaustu-acik-oyun.jpg" alt="Desktop, light theme: game screen" width="480"></td>
<td valign="top"><img src="docs/img/masaustu-koyu-telafi.jpg" alt="Desktop, dark theme: rescue sheet" width="480"></td>
</tr>
<tr>
<td valign="top"><b>Game screen, 1280x800, light.</b> The logo and chips sit in a column left of the board, and the board fills the window height.</td>
<td valign="top"><b>Rescue sheet, 1280x800, dark.</b> A centred sheet with a maximum width of 440 px (<code>Theme.uss</code>), over the dimmed board.</td>
</tr>
</table>

### What the screens show

- **Game screen.** Under the logo are three HUD chips: moves left ("Hamle" = moves, 18), a goal chip with a cherry ("x 14", the collect-red goal) and one with a gift box ("x 3", the clear-crates goal). Below is the Open Refill strip: the caption "Sıradaki taşlar" over a frosted bar that shows two small tiles per column, for all nine columns. The 9x9 board sits in the waffle-and-caramel frame. There is no slogan or hint plaque. While playing, a light veil calms the background so the board is the focus.
- **Rescue sheet.** The sheet "Hamlen bitti" sits over the dimmed board. The reason line is the core's `Reason` text, "2 kayıp üst üste; hedefe 3 kaldı: ücretsiz +3 hamle" (= 2 losses in a row; 3 left to the goal: free +3 moves). The three buttons have the same height and the same bold type size: "+3 ücretsiz hamle al" (= take +3 free moves), "+5 hamle ile devam et" with a coin icon and "900 jeton" (= continue with +5 moves, 900 coins; placeholder price), and "Seviyeden çık" (= leave the level). The free button is filled mint green; the paid continue and "Seviyeden çık" use the very same cream plate, and all three have the same rim. The source comments of `SheetView.cs` and `SheetContent.cs` state that the sheet has no countdown, confetti or pressure wording; a still image cannot show animation, so that part is quoted from the code, not from the capture.
- **Settings.** The round button at the top right of the game screen opens the settings sheet ("Ayarlar", `*-ayarlar.png`) with two switches, "Hareketi azalt" (= reduce motion) and "Koyu tema" (= dark theme), and three buttons: "Geri" (= back), "Nasıl oynanır" (= how to play) and "Ana ekran" (= home screen).
- **Tutorial.** The tutorial card has "İleri" (= next) and "Geç" (= skip) buttons. Screenshots: `*-ogretici.png`, `*-ogretici-hedef.png`, `*-ogretici-serit.png`.
- **A single frame during a move** (`*-hareket.png`). Three crystals in one column and one gift box are drawn smaller than their cells (mid-shrink); the moves chip reads 17 and the crate chip 2 (18 and 3 on the game screen). One frame cannot show how the motion feels.
- **Other window sizes.** `masaustu-949x730-acik-oyun.png` and `masaustu-1920x1080-acik-oyun.png` show the light game screen at two more window sizes. The portrait background is cropped to its top part (the clouds at the sides).

**Still a placeholder in these screenshots:** the price on the continue button ("900 jeton"). The coin icon is art, the amount is not a real price; the button only simulates and no payment code exists. Other open points are under Limitations.

### All screens

Every captured screen, light and dark, as small scaled copies; the full-size PNG originals are in [screenshots/](screenshots/).

#### Phone, light

<table>
<tr>
<td align="center" valign="top"><img src="docs/img/telefon-acik-ana-ekran.jpg" alt="Phone, light theme: home screen" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-ayarlar.jpg" alt="Phone, light theme: settings sheet over the game screen, both switches off" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-oyun.jpg" alt="Phone, light theme: game screen" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-hareket.jpg" alt="Phone, light theme: one frame during a move, a few tiles drawn smaller than their cells" width="180"></td>
</tr>
<tr>
<td align="center" valign="top">Home</td>
<td align="center" valign="top">Settings</td>
<td align="center" valign="top">Game</td>
<td align="center" valign="top">Single frame during a move</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/telefon-acik-telafi.jpg" alt="Phone, light theme: rescue sheet" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-ogretici.jpg" alt="Phone, light theme: tutorial step 1, two ringed tiles" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-ogretici-hedef.jpg" alt="Phone, light theme: tutorial step 2, the goal chip is ringed" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-acik-ogretici-serit.jpg" alt="Phone, light theme: tutorial step 3, columns of the refill strip are ringed" width="180"></td>
</tr>
<tr>
<td align="center" valign="top">Rescue sheet</td>
<td align="center" valign="top">Tutorial step 1</td>
<td align="center" valign="top">Tutorial step 2</td>
<td align="center" valign="top">Tutorial step 3</td>
</tr>
</table>

#### Phone, dark

<table>
<tr>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-ana-ekran.jpg" alt="Phone, dark theme: home screen" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-ayarlar.jpg" alt="Phone, dark theme: settings sheet over the game screen, the dark-theme switch is on" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-oyun.jpg" alt="Phone, dark theme: game screen" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-hareket.jpg" alt="Phone, dark theme: one frame during a move, a few tiles drawn smaller than their cells" width="180"></td>
</tr>
<tr>
<td align="center" valign="top">Home</td>
<td align="center" valign="top">Settings</td>
<td align="center" valign="top">Game</td>
<td align="center" valign="top">Single frame during a move</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-telafi.jpg" alt="Phone, dark theme: rescue sheet" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-ogretici.jpg" alt="Phone, dark theme: tutorial step 1, two ringed tiles" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-ogretici-hedef.jpg" alt="Phone, dark theme: tutorial step 2, the goal chip is ringed" width="180"></td>
<td align="center" valign="top"><img src="docs/img/telefon-koyu-ogretici-serit.jpg" alt="Phone, dark theme: tutorial step 3, columns of the refill strip are ringed" width="180"></td>
</tr>
<tr>
<td align="center" valign="top">Rescue sheet</td>
<td align="center" valign="top">Tutorial step 1</td>
<td align="center" valign="top">Tutorial step 2</td>
<td align="center" valign="top">Tutorial step 3</td>
</tr>
</table>

#### Desktop, light (1280x800)

<table>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-ana-ekran.jpg" alt="Desktop, light theme: home screen" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-ayarlar.jpg" alt="Desktop, light theme: settings sheet over the game screen, both switches off" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Home</td>
<td align="center" valign="top">Settings</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-oyun.jpg" alt="Desktop, light theme: game screen" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-hareket.jpg" alt="Desktop, light theme: one frame during a move, a few tiles drawn smaller than their cells" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Game</td>
<td align="center" valign="top">Single frame during a move</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-telafi.jpg" alt="Desktop, light theme: rescue sheet" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-ogretici.jpg" alt="Desktop, light theme: tutorial step 1, two ringed tiles" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Rescue sheet</td>
<td align="center" valign="top">Tutorial step 1</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-ogretici-hedef.jpg" alt="Desktop, light theme: tutorial step 2, the goal chip is ringed" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-acik-ogretici-serit.jpg" alt="Desktop, light theme: tutorial step 3, columns of the refill strip are ringed" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Tutorial step 2</td>
<td align="center" valign="top">Tutorial step 3</td>
</tr>
</table>

#### Desktop, dark (1280x800)

<table>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-ana-ekran.jpg" alt="Desktop, dark theme: home screen" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-ayarlar.jpg" alt="Desktop, dark theme: settings sheet over the game screen, the dark-theme switch is on" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Home</td>
<td align="center" valign="top">Settings</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-oyun.jpg" alt="Desktop, dark theme: game screen" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-hareket.jpg" alt="Desktop, dark theme: one frame during a move, a few tiles drawn smaller than their cells" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Game</td>
<td align="center" valign="top">Single frame during a move</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-telafi.jpg" alt="Desktop, dark theme: rescue sheet" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-ogretici.jpg" alt="Desktop, dark theme: tutorial step 1, two ringed tiles" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Rescue sheet</td>
<td align="center" valign="top">Tutorial step 1</td>
</tr>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-ogretici-hedef.jpg" alt="Desktop, dark theme: tutorial step 2, the goal chip is ringed" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-koyu-ogretici-serit.jpg" alt="Desktop, dark theme: tutorial step 3, columns of the refill strip are ringed" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">Tutorial step 2</td>
<td align="center" valign="top">Tutorial step 3</td>
</tr>
</table>

#### Other window sizes

<table>
<tr>
<td align="center" valign="top"><img src="docs/img/masaustu-949x730-acik-oyun.jpg" alt="Desktop window 949x730, light theme: game screen" width="480"></td>
<td align="center" valign="top"><img src="docs/img/masaustu-1920x1080-acik-oyun.jpg" alt="Desktop window 1920x1080, light theme: game screen" width="480"></td>
</tr>
<tr>
<td align="center" valign="top">949x730, game screen, light</td>
<td align="center" valign="top">1920x1080, game screen, light</td>
</tr>
</table>

## Art

The tile, board-frame, background, UI-plate and logo images are raster art generated outside this repository by the repository author with an image generator (source: `art-source/README.md`; the prompts are in [docs/image-prompts-v2.md](docs/image-prompts-v2.md)). The prompts asked for a bright, glossy cartoon sweet-shop style and forbade crowns, castles, characters and mascots. No claim is made about whether the result resembles any existing game; that was not checked.

- **Sources.** The unedited source images are in [art-source/](art-source/): a sheet with the ten tile assets, the board frame, the background, a UI-kit sheet, the logo, two reference screens (not used in the game) and `archive-v1/`, the first, rejected flat/matte versions.
- **Slicer.** `SweetSpot.ViewEditor.ArtSlicer` (`Assets/SweetSpot/View/Editor/ArtSlicer.cs`) cuts the sources into the sprites the game loads from `Assets/SweetSpot/View/Resources/Art/` (`Tiles`, `Frame`, `Background`, `Ui`) and writes the 9-slice metrics used by `Theme.uss` (`ui-metrics.json`). It removes the flat lavender background by colour-to-alpha, recolours soft shadows to a neutral dark cocoa, and darkens the ring of the three rescue buttons (see Limitations). It is deterministic: two runs on the same inputs give byte-identical PNGs (`art-source/README.md`). The source images are never modified.
- **Sprite mapping.** `SpriteTileSkin` maps the eight `DefaultPieces` ids (red, green, blue, yellow, purple, box, rocket-h, rocket-v) and the view-only `hole` id to sprites; a box whose hit points are below its maximum shows the cracked sprite; an unknown id or a missing sprite falls back to the older `PlaceholderTileSkin`. Tests: `Assets/SweetSpot/Tests/View/BoardView/SpriteTileSkinTests.cs`.

## Fonts

All in-game text uses **Fredoka** (Copyright 2016 The Fredoka Project Authors, SIL Open Font License 1.1; source: the Google Fonts repository, `ofl/fredoka/`). The font file and its licence are in `Assets/SweetSpot/View/Fonts/` (`OFL.txt`); details, including how the five Turkish letters missing from Fredoka (ğ Ğ ş Ş İ) are composed in the atlas from the font's own glyphs, are in [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Body text uses the Medium instance and bold text the SemiBold instance of the variable font (`FontAssetBuilder`). The logo is an image, not set in this font.

## Results

All results below: **Simulated; not real player data.** They are quoted, not recomputed; the source file and section are given. No interpretation is added to the reports' own statements.

### Bot-level measurement

Source: [docs/results/summary.md](docs/results/summary.md) (generated by `tools/run-sim.ps1` from [docs/results/records.csv](docs/results/records.csv); pre-registered in [docs/results/hypothesis.md](docs/results/hypothesis.md)).

Simulated; not real player data.

Setup (summary.md, "Kapsam"): 10 levels, bots `random` and `greedy`, preview depths 0 and 2, 1000 seeds per cell (seeds 0 to 999, identical in every cell), 40000 games, near-miss threshold k = 3 units. Records are policy-free: the bot plays without any rescue. "Win" means the goal was completed within the regular moves, without rescue or paid continue (summary.md, "Tanımlar ve sınırlar"). The simulation took 137 s, about 3.45 ms per game (summary.md, "Koşu bilgisi"; measured in that run, not re-measured by the independent review).

Win rates per level. "Tier" is the level designer's intent, not measured difficulty. Random does not see the preview, so its records are identical for preview 0 and 2 (summary.md, S1: 10000 games compared, 0 differing). Excerpt from summary.md, "Seviye x bot x önizleme" and S3:

| Level | Tier (intent) | Random win | Greedy win, preview 0 | Greedy win, preview 2 |
|---|---|---|---|---|
| 01 | easy | 1.000 | 1.000 | 1.000 |
| 02 | easy | 0.876 | 1.000 | 1.000 |
| 03 | normal | 0.999 | 1.000 | 1.000 |
| 04 | hard | 0.272 | 0.981 | 0.992 |
| 05 | easy | 1.000 | 1.000 | 1.000 |
| 06 | normal | 0.242 | 0.992 | 0.989 |
| 07 | hard | 0.106 | 0.964 | 0.969 |
| 08 | normal | 0.137 | 0.877 | 0.896 |
| 09 | easy | 1.000 | 1.000 | 1.000 |
| 10 | hard | 0.075 | 0.940 | 0.929 |

The full table (95% Wilson intervals, remaining moves, flow, near-miss losses, rescue probe) and the loss-distance histogram are in summary.md.

Planned questions (hypothesis.md section 3; answers in summary.md, "Planlı sorular"). Intervals are 95% Wilson intervals, not corrected for multiple comparisons; "overlap" is not a formal significance test.

- **S1, Open Refill (Greedy, preview 2 minus preview 0):** per-level differences range from -0.011 (level 10) to 0.019 (level 08); the intervals overlap at all 10 levels (minimum and maximum read from the table; not recomputed).
- **S2, skill sensitivity (Greedy minus Random), threshold |difference| < 0.050 (an assumption):** below the threshold at levels 01, 03, 05, 09 (both previews); at or above it at levels 02, 04, 06, 07, 08, 10. Differences at those levels range from 0.124 (level 02) to 0.865 (level 10, preview 0) (minimum and maximum read from the table; not recomputed).
- **S3, tier intent versus measured Greedy win rate:** group means of per-level rates, preview 0: easy 1.000, normal 0.956, hard 0.962; preview 2: easy 1.000, normal 0.962, hard 0.963. Does the group-mean order keep easy >= normal >= hard: no (both previews). Pairs where the intended-easier level has the lower measured rate: 3 of 33 at preview 0 (level 08 against 04, 07, 10), 4 of 33 at preview 2 (level 06 against 04; level 08 against 04, 07, 10).
- **S4, rhythm (two consecutive levels both under 0.4 Greedy win rate):** no such pair at either preview.
- **S5 and S6 (near-miss losses, +3-move probe):** tabulated per cell in summary.md; not excerpted here.

### Cohort simulation

Source: [docs/results/cohort/cohort-report.md](docs/results/cohort/cohort-report.md), with CSV outputs and [SHA256SUMS.txt](docs/results/cohort/SHA256SUMS.txt) in the same folder; pre-registered in [docs/results/hypothesis-cohort.md](docs/results/hypothesis-cohort.md).

Simulated; not real player data.

The cohort model replays the bot records from `docs/results/records.csv` through the real `IRescuePolicy` implementations and applies assumed player-behaviour parameters. **Every parameter is an assumption: a sweep range, not an estimate** (cohort-report.md, sections 2.1 and 2.2):

| Symbol | Meaning | Sweep range | Base value (range midpoint) |
|---|---|---|---|
| q0 | base leave probability after a loss | 0.01 - 0.15 | 0.08 |
| delta | added leave probability per consecutive loss | 0 - 0.1 | 0.05 |
| b_near | paid continue taken after a near-miss loss | 0 - 0.2 | 0.1 |
| b_far | paid continue taken after a far loss | 0 - 0.05 | 0.025 |
| p_ad | rewarded-ad rescue accepted | 0 - 0.6 | 0.3 |
| r_ad | ad value (paid continue = 1) | 0 - 0.2 | 0.1 |
| g | relative reduction of leaving after a rescue | 0 - 0.5 | 0.25 |
| lambda | daily natural leave | 0.02 - 0.2 | 0.11 |
| A | attempts per day | 3 - 15 | 9 |

Revenue is a relative unit (paid continue = 1 unit, ad view = r_ad units); no real price or income is claimed. Scale (section 2.2): 1000 players per run, 30 days, 5 repeats, a 7-point grid, one "Orta" skill profile (Random 0.5, Greedy 0.5), 1825 runs in total. Policies: `None` (comparison base), `FrustrationGated`, `RewardedAd`, `Adaptive` (the project's proposed rule, described next), and `FixedExtraMoves` (a naive-generosity baseline, explicitly not a product candidate).

**What `Adaptive` does** (`Assets/SweetSpot/Core/Rescue/AdaptiveRescuePolicy.cs`; rule and rationale in [docs/adaptive-policy.md](docs/adaptive-policy.md)). It acts only on a near-miss loss: at most 3 goal units left, and not more than half of the goal left (with a goal of 4 units, 3 left does not count as a near miss), otherwise no rescue is offered. If the player's frustration score is at or above the threshold, still has a free rescue left in the recent window, and has made no paid continue on this level, the offer is free: +2 moves with 1 or 2 units left, +3 moves with 3 left. If the player is below the threshold, has used the free allowance, or has already paid on this level, the same extra moves are offered in exchange for a rewarded ad. The paid continue is never removed. The rule is deterministic and has no hidden setting. The threshold, window and move counts are assumptions (`RescueLimits`).

Terms used by the report (translated): ahead (önde) or behind (geride) is reported only when the 95% interval of the difference to `None` (5 repeats, Student t, not corrected for multiple comparisons) excludes zero; otherwise uncertain (belirsiz); mixed (karışık) when two axes disagree. A **Conflict** (Çatışma) is a (cell, policy) pair where the retention/ARPDAU-proxy verdict and the satisfaction verdict point in opposite directions. Satisfaction here is only the "frustration frequency" proxy (the 3rd-consecutive-loss event, counted per 100 attempts), not a measure of emotion.

**Conflicts** (cohort-report.md, section 1.1): "Toplam: ısı haritasında 2, matriste 0 Çatışma hücresi" (2 in the b_near x g heat map, 0 in the matrix). Both are `FrustrationGated`: b_near = 0.1667, g = 0 and b_near = 0.2, g = 0.0833. In both, the retention/ARPDAU-proxy verdict is behind (ARPDAU proxy; D7 uncertain) and satisfaction is ahead. The report marks both as fragile: no neighbouring cell has a Conflict. Example values as printed, for the first of the two cells (b_near = 0.1667, g = 0): D7 difference +0.001 ±0.003~, ARPDAU difference -0.002 ±0.002, frustration difference -0.162 ±0.033 (the `~` marks an interval that includes zero).

**Regions where "this assumption range does not provide protection"** (the pre-registered wording, hypothesis-cohort.md section 5; cohort-report.md, section 1.2). Behind `None` by that rule:
- `FrustrationGated`, ARPDAU proxy, heat map: b_near 0.1667 at g 0, and b_near 0.2 at g 0 to 0.25; single-axis sweep of b_near: 0.2.
- `FixedExtraMoves` (baseline): ARPDAU proxy in the matrix cells "Orta / telafiye kötümser" (-0.025 ±0.006) and "Orta / orta" (-0.014 ±0.005); in the heat map and in the single-axis sweeps over b_near (0.0333 - 0.2), g (0 - 0.5) and q0 (0.01 - 0.15), as listed in the report.
- `RewardedAd` and `Adaptive`: the report lists no region measured behind `None`.

**Regions measured ahead of `None`** (cohort-report.md, section 1.2, "Önde ölçülen bölgeler"), reported with the same rigor:
- `RewardedAd`, ARPDAU proxy, matrix: +0.030 ±0.003, +0.033 ±0.002, +0.035 ±0.002 (kötümser, orta, iyimser scenario); D7 ahead in the "orta" (+0.005 ±0.004) and "iyimser" (+0.007 ±0.003) cells, uncertain in the pessimistic cell.
- `FrustrationGated`: D7 ahead in the matrix cell "Orta / telafiye iyimser" (+0.005 ±0.004); frustration frequency ahead (lower) in all three matrix cells (-0.156 ±0.032, -0.143 ±0.044, -0.150 ±0.061).
- `Adaptive`: ARPDAU proxy ahead in all three matrix cells (+0.027 ±0.002, +0.030 ±0.002, +0.032 ±0.002); D7 ahead in the "orta" (+0.007 ±0.005) and "iyimser" (+0.012 ±0.005) cells, uncertain in the pessimistic cell; frustration frequency ahead (lower) in all three (-0.167 ±0.071, -0.139 ±0.075, -0.124 ±0.109).
- Per-region lists over the heat map and sweeps (for example `RewardedAd` and `Adaptive` ahead on ARPDAU proxy at every heat-map cell) are in the report. Breakpoints of the single-axis sweeps are in section 6 and `cohort-breakpoints.csv`.

Verdict table for the matrix cells against `None` (cohort-report.md, section 1.3; verdict words translated: ahead = önde, behind = geride, uncertain = belirsiz, mixed = karışık). The "Çatışma" column is "-" (none) in all 12 rows:

| Cell (profile / scenario) | Policy | Retention / ARPDAU proxy | Satisfaction |
|---|---|---|---|
| Orta / telafiye kötümser | FrustrationGated | uncertain | ahead |
| Orta / telafiye kötümser | RewardedAd | ahead (ARPDAU proxy; D7 uncertain) | ahead |
| Orta / telafiye kötümser | Adaptive | ahead (ARPDAU proxy; D7 uncertain) | ahead |
| Orta / telafiye kötümser | FixedExtraMoves (baseline) | mixed | ahead |
| Orta / orta | FrustrationGated | uncertain | ahead |
| Orta / orta | RewardedAd | ahead | ahead |
| Orta / orta | Adaptive | ahead | ahead |
| Orta / orta | FixedExtraMoves (baseline) | mixed | ahead |
| Orta / telafiye iyimser | FrustrationGated | ahead (D7; ARPDAU proxy uncertain) | ahead |
| Orta / telafiye iyimser | RewardedAd | ahead | uncertain |
| Orta / telafiye iyimser | Adaptive | ahead | ahead |
| Orta / telafiye iyimser | FixedExtraMoves (baseline) | ahead (D7; ARPDAU proxy uncertain) | ahead |

The pre-registered conflict-watch item "power-up offer after 2 losses" was not modelled in this run (report section 7.3: no result; this does not mean "no problem").

**Failure-criterion check for `Adaptive`** (cohort-report.md, section 1.6). The criterion was written in [docs/owner-failure-criterion.md](docs/owner-failure-criterion.md) before the `Adaptive` body existed and before it was run (commit `64e60fd`; the body is `db8ccb5`, the official run `3f509b7`; these are commits of the original development history, which this public repository does not include, so the order cannot be re-checked here; see Process note). Section 1.6 is generated by code (`OwnerCriterion`) from the report's own values; it is not written by hand. A direction counts only when the 95% interval excludes zero; "middle scenario" is the matrix cell "Orta / orta". Differences are `Adaptive` minus `None` unless stated:

| Criterion | What triggers it | Status in the report | Basis as printed |
|---|---|---|---|
| (a) | ARPDAU proxy or D7 behind `None` anywhere (matrix, heat map, single-axis sweeps) | not triggered | no basis cells |
| (b) | middle scenario: none of ARPDAU proxy, D7, D1 ahead of `None` | not triggered | ahead on all three: +0.030 ±0.002, +0.007 ±0.005, +0.015 ±0.003 |
| (c) | at least one Conflict cell (heat map or matrix) | not triggered | no basis cells |
| (d) | middle scenario: behind `RewardedAd` on both ARPDAU proxy and D7 | not triggered | `Adaptive` minus `RewardedAd`: -0.003 ±0.004 and +0.002 ±0.003 (both intervals include zero) |
| Success condition | middle scenario: frustration frequency below `None` | met | -0.139 ±0.075 |

The overall result the report prints, by the pre-registered precedence rule, is **BAŞARILI** ("successful"). Read it with these limits:

1. The criterion was written before the run, but when it was written the results of the other policies (`None`, `FrustrationGated`, `RewardedAd`, `FixedExtraMoves`) were already known; only the `Adaptive` result was not (docs/owner-failure-criterion.md, header note).
2. The ad branch of `Adaptive` is almost the same as `RewardedAd`, so "BAŞARILI" does not mean that `Adaptive` separates from `RewardedAd`. In the middle scenario it cannot be told apart from `RewardedAd` on the revenue proxy and on retention (row (d) above; hypothesis-cohort.md, note 6; docs/adaptive-policy.md, section 3.1). Because of that overlap, criteria (b) and (d) were structurally easy to pass, and the success condition compares against `None`, not against `RewardedAd`.
3. This is a parametric simulation with no real player data. The result is the mechanical application of the criteria inside the simulation; it is not a claim that revenue, retention or player happiness goes up.

This is a simulation. A decision needs an A/B test with real players; this repository contains the hypothesis and decision rules written before the runs, not that test.

## Reproduce

Requires Windows, PowerShell, and Unity 6000.3.29f1 installed at the default Hub path (both scripts take `-Unity <path>` to override). The project must not be open in the editor. The commands below were checked against the parameters of the scripts but were not executed while this document was written. Run from the repository root.

**Tests** (`tools\run-tests.ps1`: runs Unity EditMode tests in batch mode and applies a per-assembly gate, failed = 0 and every `MIN_TESTS.txt` threshold met):

```powershell
.\tools\run-tests.ps1
# optional: .\tools\run-tests.ps1 -TestFilter "SweetSpot.Core.Tests.Rescue" (partial run, no MIN_TESTS gate)
```

Last full run (2026-12-02, before publication; the result XML is not committed): total 1047, passed 1043, failed 0, 4 `[Explicit]` tests not run. The per-assembly numbers below are read from that run's result XML; the "Passed" column equals the `MIN_TESTS.txt` thresholds (`Assets/SweetSpot/Tests/<X>/MIN_TESTS.txt`), and the numbers add up to the totals above (459 + 183 + 16 + 166 + 219 = 1043; 1043 + 4 = 1047).

| Assembly | Total | Passed (MIN_TESTS threshold) |
|---|---|---|
| `SweetSpot.Core.Tests` | 459 | 459 |
| `SweetSpot.Levels.Tests` | 16 | 16 |
| `SweetSpot.Sim.Tests` | 166 | 166 |
| `SweetSpot.Cohort.Tests` | 185 | 183 |
| `SweetSpot.View.Tests` | 221 | 219 |

The differences between total and passed are `[Explicit]` tests, which the gate does not count: in Cohort, 2 hand-run full-scale tests (`CohortMvpFixtureRunTests`, `CohortOfficialRunTests`); in View, 2 capture tests that need graphics (`ScreenshotTests` for the screenshots, `CaptureTests` for the gameplay clips). Core has no `[Explicit]` test any more: the `AdaptiveRescuePolicyTests` run in the normal gate since the policy body was written.

**Bot simulation** (`tools\run-sim.ps1`, official configuration [docs/results/sim-config.txt](docs/results/sim-config.txt)):

```powershell
# Re-run the 40000 games into a scratch folder, then compare records.csv
.\tools\run-sim.ps1 -Config docs\results\sim-config.txt -Out TestResults\sim-rerun
(Get-FileHash -Algorithm SHA256 TestResults\sim-rerun\records.csv).Hash.ToLowerInvariant()

# Regenerate summary.md from the committed records without playing games
.\tools\run-sim.ps1 -ReportFrom docs\results\records.csv -Levels Assets\SweetSpot\Levels -Out TestResults\report-check
```

Expected `records.csv` sha256: `6237eeabce6df70365c1b2dfde91ca261e065b161233783d31af9c4a0abe284e` (docs/results/summary.md, "Koşu bilgisi"). Without `-Out`, `-ReportFrom` writes `summary.md` next to the records file and would replace the committed one, which carries a hand-added "Koşu bilgisi" section; use `-Out`. The tool output equals the committed file before that section (summary.md says so).

**Slicing the art** (`ArtSlicer`; `Unity` stands for the Unity 6000.3.29f1 executable; the editor exits with code 0 on success and 1 on error; the same command is the editor menu item "SweetSpot/Slice Art"; the command is quoted from `art-source/README.md` and was not executed while this document was written):

```
Unity -batchmode -nographics -projectPath . -executeMethod SweetSpot.ViewEditor.ArtSlicer.RunBatch -logFile Logs/slice.log
```

**Verify the committed data** (no Unity needed):

```powershell
(Get-FileHash -Algorithm SHA256 docs\results\records.csv).Hash.ToLowerInvariant()
Get-Content docs\results\cohort\SHA256SUMS.txt | Where-Object { $_ -notmatch '^#' } | ForEach-Object {
    $p = $_ -split '\s+', 2
    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath ('docs\results\cohort\' + $p[1])).Hash.ToLowerInvariant()
    '{0}  {1}' -f $(if ($actual -eq $p[0]) { 'OK' } else { 'MISMATCH' }), $p[1]
}
```

**Official cohort run** (an `[Explicit]` test; it runs the same configuration under the invariant, `tr-TR` and `de-DE` cultures, asserts that all six outputs are byte-identical across the three, and then rewrites `docs/results/cohort/*` and `SHA256SUMS.txt`; if the working tree stays clean afterwards the outputs reproduced):

```powershell
.\tools\run-tests.ps1 -TestFilter "SweetSpot.Cohort.Tests.CohortOfficialRunTests.OfficialCohortRun_RealRecords_InvariantAndTurkish_ByteIdentical"
git status --short docs\results\cohort
```

**Line endings.** The checksums are over LF files. `.gitattributes` forces LF for `docs/results/*` and `*.csv` (and `docs/results/cohort/.gitattributes` for that folder), so an `autocrlf` clone does not break the sha256 evidence.

**Playing.** Open the project in Unity 6000.3.29f1, open `Assets/SweetSpot/Scenes/Main.unity`, press Play. To see the rescue flow immediately, set "Starting Loss Streak" to 2 on `GameBootstrap` (from `Assets/SweetSpot/Tests/View/MANUAL_CHECKLIST.txt`).

## Engineering notes

- **Determinism.** No `float` in game logic, no `System.Random`, `DateTime` or `Guid`; randomness is a counter-based SplitMix64 (`CounterRng`) with separate streams (refill, initial board, shuffle, bot). No logic depends on `Dictionary` or `HashSet` ordering and there is no mutable static state: registries are passed to `GameSession` through its constructor. A seed plus a move list yields the same final board in all golden-value and contract tests.
- **Culture safety.** All number formatting and parsing uses `CultureInfo.InvariantCulture`; string comparison is `Ordinal`; case changes use the invariant variants (in Turkish culture `i/I` conversion breaks identifiers). Tests run the level parser, rescue reasons, CSV output and cohort outputs under `tr-TR` (and `de-DE` for the cohort run) and require identical results.
- **Open Refill is testable.** `RefillQueue` gives column c's k-th piece as a pure function of (seed, c, k). Tests: `KthPieceOfColumn_DoesNotDependOnConsumptionOrder` (`Tests/Core/Rng/RngTests.cs`) and `ThePreview_IsHonest_TheNextSpawnsAreExactlyWhatWasShown` (`Tests/Core/Session/OpenFillTests.cs`).
- **Information boundary for bots.** Bots clone the session through `MaskedOracle`, so refill pieces beyond the visible preview are an "unknown" piece that matches nothing. `Tests/Sim/Bots/TwinQueueTests.cs` guards the boundary.
- **Mutation checking.** A green test is not treated as evidence. The project's rule is that each package applies at least 3 hand-made mutants (for example match minimum 3 to 4, removing the rescue-limit clamp, dropping the invariant culture in CSV writing), shows the tests turning red, and reverts them; a mutant that stays green means a missing test. Per-package outcomes were recorded in the merge commit bodies of the original development history (`git log --grep=mutant -i` there); that history is not part of this repository, so they cannot be re-checked here.
- **Independent review.** Every package went through a separate automated review step before merging; the verdicts were recorded in the merge commit messages of the original development history (not included here).
- **Measured UI rules.** Button text contrast (at least 4.5:1) and button edge contrast (at least 3:1) are tested by sampling pixels of the plate PNGs, not by reading colour values: `Assets/SweetSpot/Tests/View/Hud/ButtonEqualityTests.cs` (method under Limitations).
- **Pre-registered hypotheses and direction-free reporting.** [docs/results/hypothesis.md](docs/results/hypothesis.md) and [docs/results/hypothesis-cohort.md](docs/results/hypothesis-cohort.md) were committed before the runs. They state no expected direction; any result is reported, "ahead" and "behind" with equal rigor; later analyses must be labelled exploratory. Notes added after a run are appended, never edited in (see Limitations).
- **Paid continue is not removable by policy.** `IRescuePolicy` cannot remove or alter it; it is a fixed step of `GameSession`'s offer flow (one rescue and one continue per attempt at most).

## Limitations (what this is not)

- **No real player data.** Nothing here measures real behaviour, retention, income, or satisfaction.
- **Bots are not players.** They do not learn, get bored, or quit. Greedy looks one move ahead; Random plays valid moves at random.
- **Tier labels are design intent, not measured difficulty.** The measured order does not match the intent at some levels: summary.md, S3 (group means do not keep easy >= normal >= hard; 3 of 33 pairs at preview 0 and 4 of 33 at preview 2 where the intended-easier level has the lower measured Greedy win rate). No interpretation is added.
- **Levels were not tuned to the bot results.** Tuning levels to bot output would be over-fitting; this risk is recorded in hypothesis.md (a change after a run is a new experiment with a new commit). The original development history (not included in this repository, so not re-checkable here) supports the order: the last commit touching `Assets/SweetSpot/Levels` is 2f198eb (2026-11-29 02:07), the commit adding `docs/results/records.csv` is 3c35982 (2026-11-29 03:35); the levels were fixed before the official run.
- **Cohort parameters are assumptions** (sweep ranges, not estimates; table above). In particular q0 and delta are applied per loss, as the design text says; this is a modelling assumption, and a per-session variant was not run (no such run appears in the report). The report notes that retention can fall quickly in loss-heavy records.
- **Revenue is a relative unit**, not money; the paid-continue price in the UI is a placeholder, and no payment or ad SDK exists.
- **The art is real but not complete.** Tiles, board frame, background, UI plates and logo are generated art (see Art); what is still placeholder or limited:
  - The continue price ("900 jeton") is a placeholder and there is no payment flow; the coin icon is art, the amount is not.
  - The dark theme is an add-on theme, not separate art: the plates are the same cream in both themes, and only the background (flat plum instead of the candy sky), the board well, the text outside the plates and the switches change. No dark-theme art was generated.
  - Desktop layout: on a wide window the chips sit in a column left of the board and the board fills the window height; the portrait background is still cropped to its top part (under a light veil while playing).
  - Text fit is computed from the font, not from UI Toolkit's own layout. The tests run with `-nographics`, where UI Toolkit text measurement is not available, so `Assets/SweetSpot/Tests/View/Support/TextBudget.cs` sums the Fredoka glyph advances from the font assets (kerning ignored, 3% safety factor). The button labels, chips and the tutorial card's line count are tested this way.
  - Five Turkish letters (ğ Ğ ş Ş İ) are not in Fredoka; they are composed in the atlas from the font's own glyphs (see Fonts). They were checked in the screenshots, not by a type designer.
  - **Button edge contrast, and what the slicer changes.** The ring of the three rescue buttons in the source art was too pale for a 3:1 edge check on at least one side (`ButtonEqualityTests.cs` keeps a plate with a pale top ring as a negative case; the measured source values are not recorded in the repository). The slicer therefore darkens every coloured ring pixel, in its own hue, until it reaches 3.2:1 against the sheet surface (`art-source/README.md`), so the sliced buttons are not identical to the source art. The test measures each of the four sides separately (a band of ring pixels scanned from the outside in), takes the median contrast of each side against the sheet surface, and requires the weakest side to be at least 3:1; text must be at least 4.5:1 against the plate fill. Removing the slicer's floor turns this test red (reported in the merge message of `28c7ddc` in the original development history). This is a pixel measure on the PNGs, not a judgement of how the buttons look on a device.
  - Only one of the two striped rockets appears in the screenshots: a horizontal rocket (`rocket-h`) is on the board in the `*-ogretici-hedef.png` and `*-ogretici-serit.png` captures, after the tutorial's first move. The vertical rocket (`rocket-v`) is not visible in any of the 34 captures (checked by looking at each file; the lower part of the board is covered by the sheet in the rescue-sheet and settings captures).
- **The operating system's "reduce motion" setting is not read**; there is a switch on the settings page instead (the way to read it from Unity could not be verified).
- **No real-device input testing.** Keyboard and touch on real hardware were not tried (`Assets/SweetSpot/Tests/View/MANUAL_CHECKLIST.txt`, "DOGRULANAMADI").
- **Screenshots are single frames;** motion feel cannot be judged from a PNG.
- **Limits of `AdaptiveRescuePolicy`** (docs/adaptive-policy.md, section 3). There is no real "paying player" signal: `PaidContinuesOnLevel` sees only paid continues on the current level, so a player who has not paid on this level yet but would pay can still receive the free offer. In the cohort model the paid-continue probabilities (`b_near`, `b_far`) are the same for every player, so there is no payer type to separate. The threshold (frustration score 50), the window (10 attempts, 2 free rescues), the near-miss size (3 units), the extra moves (2 or 3) and the signal weights (25 and 10) are all assumptions, not estimates. The `Reason` text of a free offer always says "N losses in a row" even when the frustration score also comes from near-miss losses, so it can read oddly and does not always give the full reason. The reaction of a player to an ad offer is not modelled (ad acceptance is the fixed `p_ad`). The overlap with `RewardedAd` that limits what the "BAŞARILI" result means is described under Results; the multiple-comparison limit is the item below.
- **Notes were added to the hypothesis files after the runs** (transparent record; no rule, number or date of the original text was changed; before publication the wording of these files was cleaned: internal working terms were replaced with plain ones and references to the original design note and development history were marked as not included here). `hypothesis-cohort.md`: note 1 (after the first run: D1 and D3 added as information-only criteria because D7 was constant 0 in the full-scale synthetic run, and `FixedExtraMoves` added as a baseline), note 2 (before the official run: how "one axis significant, the other uncertain" is read), note 3 and note 4 (notes 1 to 4 are dated 2026-11-29; before re-running the official run: reporting gaps found by the independent reviewer, then a test-coverage extension and the "uncertain" label for fully uncertain breakpoint sides and the ahead-regions summary), note 5 (2026-11-30, before the re-run with the real `Adaptive` body: the criterion and the body were committed before the run, and the report now works out from the data, not from a fixed sentence, whether `Adaptive` matches `None`) and note 6 (2026-11-30, after the re-run: the structural overlap of `Adaptive` with `RewardedAd`, see Results). None changes a decision rule. `hypothesis.md` has an empty change log.
- **Multiple comparisons are not corrected**, so some single "distinguishable" results may be chance.
- Power-up purchase conversion, D30, the q0 x delta heat map, a full parameter sweep and several skill profiles are not in the runs (cohort-report.md, section 8).

## Process note

This project was built with AI-assisted development: the work was split into packages that AI agents implemented, and every package passed an independent automated review and a test gate before it was merged (per-layer unit tests with a minimum-count gate, hand-made mutants that must turn tests red, byte-identical re-runs of the simulations). The sweet-shop art images were generated by the repository author with an image generator and sliced by code (see Art). The code that uses them (slicer, `SpriteTileSkin`, plates and tests) went through the same review over two rounds; fixes after the first round are in commit `352ada6` and the final verdict is in the merge message of `28c7ddc`.

The rule, the body, the failure criterion and the documents of `AdaptiveRescuePolicy` were also designed and written by an AI model, because the original design note had left that part open. The rationale is in [docs/adaptive-policy.md](docs/adaptive-policy.md). The failure criterion ([docs/owner-failure-criterion.md](docs/owner-failure-criterion.md)) was committed before the cohort run.

**History.** The commit hashes named in this README, the commit order, the review verdicts and the mutation outcomes belong to the original development history. This public repository starts from a single commit and does not include that history, so those statements cannot be re-checked from here. What can be checked here: the test suite (`tools\run-tests.ps1`), the sha256 of `docs/results/records.csv`, and the checksums in `docs/results/cohort/SHA256SUMS.txt` (see Reproduce). Some Turkish documents and code comments cite sections (§) of the original design note, which is not part of this repository.

## License

The source code and the documents (text) are under the MIT licence ([LICENSE](LICENSE)). The images are not: `art-source/`, `Assets/SweetSpot/View/Resources/Art/`, `screenshots/`, `docs/img/` and `docs/media/` are generated images included only so that this repository can be viewed (see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)). The Fredoka typeface is under the SIL Open Font License 1.1, separately (see Fonts).

## Repository map

```
README.md
LICENSE                            MIT licence (code and documents; images excluded)
THIRD_PARTY_NOTICES.md             image notice, Fredoka (SIL OFL 1.1) notice
Assets/SweetSpot/
  Core/            game rules, rescue policies (SweetSpot.Core, no engine references)
  Sim/             bots, runner, metrics, reports (SweetSpot.Sim)
  Cohort/          cohort model and sweeps (SweetSpot.Cohort)
  View/            UI Toolkit view, springs, HUD, input, sprite skin (SweetSpot.View)
    Resources/Art/ sliced sprites (Tiles, Frame, Background, Ui)
    Editor/        scene builder, ArtSlicer
  Editor/Sim/      SimCli batch entry point
  Levels/          01.level.txt ... 10.level.txt
  Scenes/          Main.unity
  Tests/           Core, Sim, Cohort, Levels, View (EditMode) + MIN_TESTS.txt per assembly
docs/
  architecture.md                  architecture note
  adaptive-policy.md               AdaptiveRescuePolicy: rule, rationale, limits (Turkish)
  owner-failure-criterion.md       failure criterion, committed before the cohort run (Turkish)
  level-format.md                  level file format and the 10-level set
  image-prompts.md                 first (v1) art prompts; its flat/matte result was rejected
  image-prompts-v2.md              prompts for the sweet-shop art
  img/                             34 scaled JPEG copies of the screenshots shown in this README (about 3.5 MB)
  media/                           gameplay clips: 4 GIF (320x693) and 4 MP4 (390x844), about 2.2 MB (see Screenshots)
  results/
    hypothesis.md, hypothesis-cohort.md    pre-registered hypotheses (+ appended notes)
    sim-config.txt, records.csv, summary.md   official bot run
    cohort/                        cohort report, CSV outputs, SHA256SUMS.txt
screenshots/                       34 PNG files (phone and desktop, light and dark; two more desktop sizes)
art-source/                        source images of the art and slicing notes
tools/
  run-tests.ps1                    Unity EditMode test runner with per-assembly gate
  run-sim.ps1                      Unity batch simulation runner and report regeneration
  make-videos.ps1                  records the gameplay clips with CaptureTests and encodes GIF and MP4 with ffmpeg
```

The results reports, the hypothesis files, the level-format note, the `AdaptiveRescuePolicy` documents and the v1 image prompts are written in Turkish; the rest of the documentation is in English.
