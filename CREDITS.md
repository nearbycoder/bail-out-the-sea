# Credits

**A game by** [nearbycoder](https://github.com/nearbycoder).

**The code, the models and the sound were made with Claude and [bloodshot](https://github.com/anomalyco/bloodshot).** In more detail, and honestly:

| What | How it was made |
| --- | --- |
| Rules, game code, shaders, words, website | Written by Claude (Anthropic) in Claude Code, directed by nearbycoder |
| Every 3D model | Written as code in Blood by Claude (`models/*.blood`), built with bloodshot, then shaded and packed by `tools/pack.c` |
| The twenty surface textures | Baked in bloodshot (`models/surfaces.blood`), put on one sheet by `models/surfaces.py` |
| Water, foam, spray, caustic and noise textures | Computed in Python with NumPy and SciPy (`models/surfaces_water.py`) |
| Music and sound effects | Synthesised in Python with NumPy and SciPy (`audio/*.py`). No samples and no recordings |
| Key art and app icon | Path-traced in bloodshot (`models/keyart.blood`) |
| Engine | [Unity 7](https://unity.com) (7000.0.0b2, a beta) with the Universal Render Pipeline, Input System and UI Toolkit. Unity's own licence applies to the engine parts inside the builds |

No asset store content, no image generators, no stock pictures and no recorded voices were used.

## Lettering

All of it under the [SIL Open Font License 1.1](https://openfontlicense.org). The licence text lies next to each font.

| Font | By | Where | Licence file |
| --- | --- | --- | --- |
| Bevan | Vernon Adams and the Bevan Project Authors | Titles in the game, the site and the trailer | `game/Assets/Fonts/Bevan-OFL.txt`, `site/fonts/OFL-bevan.txt` |
| Cabin Condensed | Pablo Impallari and the Cabin Project Authors | Text in the game | `game/Assets/Fonts/CabinCondensed-OFL.txt` |
| La Belle Aurore | Kimberly Geswein | Handwriting in the game and on the site | `game/Assets/Fonts/LaBelleAurore-OFL.txt`, `site/fonts/OFL-la-belle-aurore.txt` |
| Besley | Owen Earl and the Besley Project Authors | Text on the site and in the trailer | `site/fonts/OFL-besley.txt` |
| Cutive Mono | Vernon Adams and the Cutive Project Authors | The Harbour Board's typewriter on the site | `site/fonts/OFL-cutive-mono.txt` |

## Licence

Code, models, sound, words and pictures in this repository: [MIT](LICENSE), except the fonts (above) and Unity itself.

Lower Pell, its Harbour Board and everyone in it are made up. No sea was harmed.
