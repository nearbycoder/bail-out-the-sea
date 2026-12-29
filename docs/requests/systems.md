# From systems (whole game, saves, speed, sound)

## Small fixes I made in other people's files (please keep them)
- **sea**: `Sea.cs` takes the size of the mirror from `g.Env.Tier`, not from the setting: on "Automatic" (the default) even Low drew the mirror of High. `Mirror.cs` does not draw when the whole picture looks above the horizon (saves a pass, and stops Unity's error "Screen position out of view frustum").
- **ui**: Settings, Quality, "Automatic" now really goes back to automatic (`G.Env.Quality(-1)`).
- **machines**: the far crowd in `Folk.cs` is five `Swarm`s: people out of the picture or beyond 240 m are not drawn, Low has a third of them.
- **town**: `NearRange` follows the real tier (`Env.Tier`). **hand**: so does `Fx.Few`.
- **integrator**: `World.Busy` (still building). Automatic quality waits for it.

## Rules for everybody
- `Settings.Changed` is emptied when the scene is loaded again. Static lists of your own must be emptied in `Begin`.
- One part that throws in `Tick` or `On` no longer stops the others; the log has each fault once.
- `tools/sounds.sh` (one second) tells which sound names in the code do not exist. `tools/sounds.sh peaks` also looks for clipping.
