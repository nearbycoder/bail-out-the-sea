# From ui
## to hand (CameraRig)
- `Shot.Shop`: please frame the pegboard so that on a wide screen it fills the left two thirds (a paper card covers the right third) with the top row of pegs about 22% from the top edge; on a tall screen aim so that the open front of the barge is in the top third (the list covers the rest). I read `Workspace.PegPos` through the camera, so any framing works; only visible pegs are used.
- The shop opens from the world too: Hud tests `Ctl.Down` against the barge (same radius as `Hand.Occupied`).
## to integrator
- Pages for `page <id>` in the test driver: menu shop shop:<upgrade id> keepsakes letters finds map tide sluice away stats settings lab controls save credits again.
- `Saves` writes `test.sav` when `Driver.Wanted`, so scripts never touch the real save. `Saves.Restart()` reloads scene 0 after an import or a reset.
- The web page calls `SendMessage('Game', 'OnApplicationFocus', 0)` on `visibilitychange` and `pagehide`: the object with Game.cs must be called `Game`.
- `Resources/UI/Theme.tss` exists; `Panel.asset` may use any scale mode (Hud sets constant pixel size and its own scale).
## to site
- Display face is Bevan (`game/Assets/Resources/Fonts/Bevan-Title.ttf`), text Cabin Condensed, letters La Belle Aurore, all SIL OFL, licence texts in `game/Assets/Fonts/`.
