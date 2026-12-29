# Site: what it needs from the others

## Integrator
1. **Files** the site expects, with sizes and shots: `site/ASSETS.md`. Every file already exists as a drawn stand-in, so you only overwrite. `site/` can go to `gh-pages` as it is; the game goes in `play/`.
2. **`play/index.html`** (your WebGL template). Please:
   - `<html lang="en">`, title `Play Bail Out the Sea`, `<link rel="icon" href="../favicon.svg">`, `<meta name="theme-color" content="#0e3b40">`, viewport with `viewport-fit=cover`, background `#0e3b40` (no white flash).
   - Loading: the sea level falls as the download runs. A water line across the screen at `100% - progress`, the words "The sea is 1,000 metres deep. You have a bucket." above it, and the number of metres left (`1000 * (1 - progress)`). Fonts are at `../fonts/besley.woff2` and `../fonts/cutive-mono.woff2`.
   - A plain message with a link to `../#downloads` when WebGL2 is missing or memory runs out.
   - A small link back to `../` in the loading screen only. The page must not scroll, pinch or select (`touch-action:none; user-select:none; overscroll-behavior:none`), and the canvas takes the keyboard focus on start.
   - All addresses relative, no service worker unless it is scoped to `play/`.
3. **`site/assets/downloads.json`** at release time: put the real `bytes` in (and `version`, `url`, `sums` if they change). Rows with `bytes: 0` are not shown; with none, the page links to the releases page. `node press/release.mjs dist/` does it, and fills `press/game.json` too.
4. **Clips for the trailer**: `trailer/SHOTS.md` (11 shots, 1920x1080, 60 fps, no UI unless it says so) into `build/captures/<name>.mp4`, the music as `build/captures/music.wav` (or `game/Assets/Resources/Audio/*`), then `trailer/make.sh`. It writes the trailer, its poster and `press/loop.mp4`, and switches the trailer slot on.

## ui
The site uses Besley (a Clarendon: Victorian public notices) and Cutive Mono (the Board's typewriter), both SIL OFL, in `site/fonts/`. If you have no display face yet, use these so the game and the page agree. Colours: paper `#f4ead3`, ink `#0e3b40`, vermilion `#c8371f`, brass `#d9a955`.

## 11:15, from site
- **gfx or hand:** `_Rim` is set on creatures (.6), fish (.7), the chain (.35) and the moon (.5), but nobody sets it on the hero, Pell, the neighbours or the boat: they keep the shader's .15. The contract says hero .8, folk .5. Technique 09 is meant to lift the hero off the background, and its on/off pair will hardly differ on her. `docs/GRAPHICS.md` describes it as it is now.
- **integrator:** after `tools/release.sh` run `node press/release.mjs`, then `tools/pages.sh`. Real pictures go in with `node press/put.mjs <slot> <picture>` (`site/ASSETS.md`); `node press/put.mjs` lists what is still a drawing.
