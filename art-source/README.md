# art-source

Source images generated outside this repository by the repository author (image generator; prompts: docs/image-prompts-v2.md).
They are inputs, not runtime assets, and are never edited: the Unity slicer reads them and writes the processed sprites the
game loads under `Assets/SweetSpot/View/Resources/Art/` (Tiles, Frame, Background, Ui). This is the approved v2 art.

| File | What | Slicer output |
|---|---|---|
| tiles-sheet.png | 10 assets, 2 rows x 5 (5 sweets, gift box intact/cracked, 2 candy rockets, hole), flat lavender background | Resources/Art/Tiles/*.png (448x448, shared canvas) |
| board-frame.png | waffle and caramel board frame, flat lavender background | Resources/Art/Frame/board-frame.png + frame-inset.json |
| background.png | candy sky background (1170x2532), quiet centre | Resources/Art/Background/candy-sky.png (copied as is) |
| ui-kit-sheet.png | UI kit: HUD chip, free/plain buttons and their pressed plates, sheet panel, preview bar, hint plaque, coin | Resources/Art/Ui/*.png + ui-metrics.json (9-slice edges, synced into Theme.uss) |
| sweet-spot-logo.png | title logo | Resources/Art/Ui/logo.png |
| reference-game-screen.png | target look of the game screen (reference only, not sliced) | - |
| reference-out-of-moves.png | target look of the rescue sheet (reference only, not sliced) | - |
| archive-v1/ | first (rejected) flat/matte versions | - |

## Slicing (reproducible)

Run from the project root (Unity 6000.3.29f1); the editor exits with code 0 on success, 1 on error:

```
Unity -batchmode -nographics -projectPath . -executeMethod SweetSpot.ViewEditor.ArtSlicer.RunBatch -logFile Logs/slice.log
```

The same command is in the editor menu as SweetSpot/Slice Art. Two runs on the same inputs give byte-identical PNGs.
What the slicer does to each image (code: `Assets/SweetSpot/View/Editor/ArtSlicer.cs`):

- Background removal by colour-to-alpha against the flat lavender, so edges carry the object's own colour (no lavender halo).
- Soft shadows and glows outside the object's one-texel edge are recoloured to a neutral dark cocoa (alpha kept), so the
  dark theme shows no magenta glow around plates and sweets.
- In the UI kit, near-background shadow-toned pixels are treated as shadow, so no opaque lavender specks stay at plate edges.
  Exception: the preview bar is lavender glass on a lavender background and is cut with the classic mask.
- The ring of the three rescue-sheet buttons (normal and pressed plates) is darkened in its own hue until every coloured
  ring pixel reaches 3.2:1 against the sheet surface. The source art is unchanged; only the sliced PNGs carry this floor.
