# Trailer: 44 seconds, 11 shots and a title

Real gameplay only, filmed in the shipped build with `tools/film.sh <name> <seconds> "<commands>"` -> `build/captures/<name>.mp4` (1920x1080, 60 fps). No HUD, no pointer, unless the row says so. Film each shot 1 s longer than its length: `make.sh` skips the first half second. Motion must already be running when the shot starts. Then run `trailer/make.sh`.

A tide gauge runs down the left edge for the whole film and drops to the depth of every shot, so keep the left 6% of the frame free of anything important. Captions sit low left, over the lower third.

| # | Clip | Length | Station, level | What happens | Caption |
| --- | --- | --- | --- | --- | --- |
| 1 | `t01-boat` | 4.0 s | 0, 0 m | Wide and still. One small boat, the weathervane, the chain up to the moon in late gold light. She looks at the bucket. | The sea is 1,000 metres deep. |
| 2 | `t02-scoop` | 3.0 s | 0, 0 m | Close: the tin pail goes in, fills, comes up heavy and slopping. | You have a bucket. |
| 3 | `t03-throw` | 3.5 s | 0, 3 m | From behind her: the dotted arc, the fling, the water hangs in the sun and goes over the wall. | |
| 4 | `t04-rooftops` | 3.5 s | 1, 18-24 m | The level drops fast (time-lapse), roofs and chimneys rise out of the water around the boat. | Throw it somewhere else. |
| 5 | `t05-clean` | 3.0 s | 2, 32 m | A long throw lands dead centre in the copper funnel. Splash crown, ring, coins. | |
| 6 | `t06-street` | 4.0 s | 3, 46 m | Drained tram street, wet cobbles reflecting washing and shopfronts, people carrying chairs back in. Slow push. | There was a city under there. |
| 7 | `t07-line` | 3.5 s | 5, 75 m | Machines working in a row: screw, siphon, the Duchess, the endless bucket chain. Side-on track. | Get help. |
| 8 | `t08-kelp` | 3.5 s | 6, 120 m | Low under the kelp looking up, light shafts, a seal goes by. | |
| 9 | `t09-fleet` | 4.0 s | 9, 330 m | The Admiral Gladys at dusk, lamps along her, the boat tiny in front. The swimming pool swings in and scoops. | Get a bigger bucket. |
| 10 | `t10-trench` | 4.0 s | 12, 780 m | Almost black. Her lamp, then the jellies light up one after another. | It gets dark. |
| 11 | `t11-chain` | 3.0 s | 12, 840 m | Tilt up the chain from the dark to a pinprick of moon. Do not show the plug. | |
| - | title | 5.0 s | | Made by `make.sh`: title over the last second of shot 1, gone soft, "Free in your browser" and the address. | |

Missing clips are skipped, so a first cut can be made with five of them. Shots 1, 3, 6, 9 and 10 matter most.

**Music:** `make.sh` mixes the game's own first tune (`Resources/Audio/Music/rooftops_a, _b, _c`, 51 s) with its stems coming in one after another. Another file: `MUSIC=<file> OFFSET=<seconds>`, or put it at `build/captures/music.wav`.

**Lettering:** `node trailer/captions.mjs` draws `trailer/art/*.png` in Chrome with the site's fonts. Only needed when a caption changes; the pictures are in the repository.

**A try-out that does not touch the site:** `DRAFT=1 CAPTURES=<folder> SITE_OUT=/tmp/x PRESS_OUT=/tmp/x trailer/make.sh`.
