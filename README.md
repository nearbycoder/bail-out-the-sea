<p align="center"><img src="site/assets/share.jpg" alt="A small person in a yellow raincoat in a rowing boat with a bucket, beside a weathervane sticking out of the sea" width="860"></p>

# Bail Out the Sea

**The sea is 1,000 metres deep. You have a bucket.**

A finished incremental game about emptying the sea by hand. You sit in a rowing boat next to a weathervane, which is all that is left of the city of Lower Pell. You dip the bucket, throw it over the harbour wall, and the sea is one bucket lower. Do that for long enough and there is a spire, then chimneys, a tram, whole streets, and people who would like them back. They bring buckets of their own.

**[Play it in your browser](https://nearbycoder.github.io/bail-out-the-sea/play/)** · [Website](https://nearbycoder.github.io/bail-out-the-sea/) · [Downloads](https://github.com/nearbycoder/bail-out-the-sea/releases/latest)

Free, MIT licensed, no accounts, no ads, nothing to buy.

## What is in it

- **One verb.** Press on water and the bucket fills. Drag to lift and aim. Let go to throw. Hold still and she repeats your last good throw for as long as you like; clicking fast is never the best way to play.
- **The water level is the progress bar.** One continuous world on its true vertical scale, from a weathervane at 0 m to the bottom at 1,000 m, in fourteen places and five acts. You can go back to any drained place and walk about in it.
- **Water has to go somewhere.** The Harbour Board pays coin for it, the gardens turn the drained town green and bring people home, and a very large kettle makes clouds, which make wind, which turns your machines. Change your mind as often as you like.
- **47 named upgrades**, 34 of which change how you play, with five either/or pairs you can swap for a full refund. Eight vessels, from a tin pail to a swimming pool. Seven machines you place yourself. 16 keepsakes that survive the tide.
- **High tide.** When the moon has had enough she brings the sea back. You keep everyone and everything with a name, and the way down is many times faster.
- **49 letters and 42 lost things**, and a real ending. After it there is an endless mode with seven odd rules.
- **About 3 to 5 hours** to the ending. The test bot needs a little over three when it plays carefully and a little over four when it plays badly. It does not stop to look at the whale.

## Controls

| | Throw | Aim | Shop | Other |
| --- | --- | --- | --- | --- |
| **Mouse** | Press on water, drag, let go. Flick to throw harder | Drag along the dotted line | Click the red barge | Click a machine to give it a kick |
| **Touch** | The same, with one finger | Drag | Tap the red barge | Tap the depth gauge for places to visit |
| **Keyboard** | Hold Space, let go | Arrows or WASD | B or Tab | 1 to 4 tools, Q and E shelves, Esc menu |
| **Gamepad** | Hold A, let go | Left stick | Y | LB and RB shelves, B back, Start menu |

Settings has volumes, four quality levels and an automatic one, text size, camera shake, calm motion, no flashes, captions, extra shape cues, and a **graphics lab** with twelve switches. The game saves by itself; "Your save" copies it out as text and brings it back in, also from browser to desktop.

## Downloads, and why your computer will ask

[Latest release](https://github.com/nearbycoder/bail-out-the-sea/releases/latest): Windows (64-bit), Mac (Apple silicon), Linux (x86-64) and Android (8 or newer, 64-bit), with `SHA256SUMS.txt`.

None of them is signed with a paid certificate, so every system warns you the first time:

- **Windows:** unpack the whole zip, start the game, choose *More info*, then *Run anyway*.
- **Mac:** open the app once and click *Done*. Then *System Settings, Privacy & Security, Open Anyway*. On macOS 14 or older, hold Control, click the app and choose *Open*.
- **Linux:** start the file ending in `.x86_64`; `chmod +x` it if your unpacker lost the permission.
- **Android:** open the `.apk` and let your browser or file manager install unknown apps.

## How the art is made

There is no asset-store content and no image generator in this repository. Every model is a program.

1. **Models** are written in Blood (`models/*.blood`; the list is `models/LIST.md`) and built with [bloodshot](https://github.com/anomalyco/bloodshot): bevels, layers, wear, weed and barnacles are all code.
2. `tools/pack.c` traces ambient occlusion into every corner and packs it at 18 bytes a vertex.
3. **Surfaces:** twenty tileable materials with colour, height, roughness, normals and occlusion are baked in bloodshot too (`models/surfaces.blood`). One shader draws everything solid with them.
4. **Water, foam and caustics** are computed: some of it in Python beforehand, most of it in the shaders.
5. **Music and sound** are synthesised in Python (`audio/`), from plucked strings to the concertina. See [docs/AUDIO.md](docs/AUDIO.md).

[docs/GRAPHICS.md](docs/GRAPHICS.md) goes through the twelve graphics techniques with on and off pictures of each.

## Build it

You need Unity **7000.0.0b2** (a beta) with the modules for the platforms you want. The scripts are written for Linux.

```sh
tools/build.sh dev                 # Linux development player
tools/build.sh all                 # web, Windows, Mac, Linux, Android -> build/out/
tools/release.sh 1.0.0             # zips, apk, checksums and the website -> dist/
```

Everything the game loads is committed, so you do not need bloodshot to build it. To change a model: put a bloodshot checkout at `build/bloodshot`, then `models/build.sh <file> [model]`, `models/look.sh <model>` to see it path-traced, and `tools/pack.sh <model>`.

The rules are plain C# without Unity (`game/Assets/Scripts/Rules`). `bot/run.sh` plays the whole game without pictures as a careful, a sloppy and an idle player and runs the rule tests in a few seconds.

| Folder | What |
| --- | --- |
| `game/` | The Unity project |
| `bot/` | The balance bot and rule tests |
| `models/`, `audio/` | Sources of every model, texture and sound |
| `site/`, `press/`, `trailer/` | The website, press kit and trailer cutter |
| `docs/` | [Design](docs/DESIGN.md) (spoilers), [decisions](docs/DECISIONS.md), [graphics](docs/GRAPHICS.md), [sound](docs/AUDIO.md) |

## Credits and licence

The code, models and sound were made with Claude and bloodshot, in Unity 7. Fonts and the details are in [CREDITS.md](CREDITS.md). MIT, see [LICENSE](LICENSE).

One of eight games made the same morning: [Numbers Go Up](https://nearbycoder.github.io/numbers-go-up/).
