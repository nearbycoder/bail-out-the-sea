# Pictures and clips the site needs

Everything exists already as a drawing (`press/placeholder.mjs`), so the page is never broken. Replace each one with the real thing:

```sh
tools/play.sh "hud off; at 24; wait 4; shot roofs"          # -> build/play/roofs.png      (SIZE=2560x1440 for the hero)
node press/put.mjs act-1 build/play/roofs.png --at 60,45     # cut, sized and compressed into place; --at is the middle of the cut in per cent
node press/put.mjs                                           # what is still a drawing
```

No HUD and no pointer in any of them, except where it says so. Pictures are cut to the middle on phones, so keep what matters near it.

| Slot | Size | Shows |
| --- | --- | --- |
| `hero` | 2560x1440 | Station 0, 0 m, late gold light. The boat right of the middle, the weathervane, the chain up to the moon. **Calm sky on the left half** (the title sits there in dark ink), horizon at about 56% from the top, chain foot at about 86% from the left. If yours differ, change `data-horizon` and `data-chain` on `#hero-pic` in `index.html`: the page's own sea starts from them |
| `act-1` | 1920x1080 | Station 1, about 24 m: chimneys and spire out of a teal sea |
| `act-2` | 1920x1080 | Station 3, about 47 m: tram, wet cobbles, washing, people |
| `act-3` | 1920x1080 | Station 6, about 110 m: kelp in green light |
| `act-4` | 1920x1080 | Station 9, about 340 m: the Admiral Gladys at dusk, lamps lit |
| `act-5` | 1920x1080 | Station 12, about 760 m: jellies and the lamp garden. Never the plug |
| `verb-1` `verb-2` `verb-3` | 960x720, up to 4 s, loops | The bucket dips and fills; it lifts, with the dotted arc; the water lands in the copper funnel. The poster is taken 1 s in |
| `pail-1` to `pail-8` | 600x600, transparent | The eight vessels from the same side, each filling its picture; the page scales them |
| `graphics/01-on` to `graphics/12-off` | 1600x900 | Pairs from the graphics lab, see `docs/GRAPHICS.md`. Also written to `docs/graphics/`. The page calls them pictures from the game only when all 24 are real |
| `share` | 1200x630 | The hero with the title on it. Until there is one: the key art |
| `card`, `shot-1` to `shot-4` | 1600x900, 1920x1080 | Press kit: key art, and four different acts |

The words of the acts sit low on the left over a dark wash.

**Trailer:** film the shots in `trailer/SHOTS.md`, then `trailer/make.sh`. It writes `trailer.mp4`, its poster and `press/loop.mp4`. The trailer section and its link stay hidden until `assets/media.json` says there is one.

**Downloads:** after `tools/release.sh`, run `node press/release.mjs`. It puts the true sizes into `assets/downloads.json`, `press/game.json` and the copy of the page in `dist/pages`. Until then the page links to the releases page. `--strict` fails while anything is missing. Then `tools/pages.sh`.
