# Third-party notices

## NOTICE: images are outside the MIT licence

The MIT licence in `LICENSE` covers the source code and the documents (text) of this repository. It does **not** cover the images:

- `art-source/` (source images of the art, including `archive-v1/`),
- `Assets/SweetSpot/View/Resources/Art/` (sprites sliced from those sources),
- `screenshots/`, `docs/img/` and `docs/media/` (captures and clips of the game).

These images were produced with an image generator. They are included only so that this repository can be viewed and the project evaluated. No licence to copy, redistribute, modify or reuse them is granted, and the author makes no claim about the legal status of generated images. The Fredoka typeface is licensed separately (next section).

## Fredoka (typeface)

- Files: `Assets/SweetSpot/View/Fonts/Fredoka-Variable.ttf` (downloaded as `Fredoka[wdth,wght].ttf`, unchanged; git blob `349b6ecef8a358ede29b7bf74a08196be5d71b25`) and the font assets built from it, `Fredoka-Medium.asset` and `Fredoka-SemiBold.asset` (Unity SDF atlases; see below).
- Source: https://github.com/google/fonts/tree/main/ofl/fredoka (Google Fonts repository, `ofl/fredoka/`), downloaded 2026-11-30.
- Copyright 2016 The Fredoka Project Authors (https://github.com/hafontia/Fredoka-One)
- Licence: SIL Open Font License, Version 1.1. The full licence text is in `Assets/SweetSpot/View/Fonts/OFL.txt`, next to the font.

Modification note: the font file itself is not modified. Fredoka has no glyphs for the Turkish letters ğ, Ğ, ş, Ş and İ. The two Unity font assets (rendered atlases, not font software in TTF form) contain these five letters, composed in the atlas from the font's own glyphs (g/G + breve U+02D8, s/S + cedilla U+00B8, I + dot above U+02D9) by `Assets/SweetSpot/View/Editor/FontAssetBuilder.cs`. The assets are not distributed as a font and are not named "Fredoka" as a font family of their own.
