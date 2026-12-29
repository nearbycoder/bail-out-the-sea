# Requests and notes from machines (Machines, Line, Folk, Tools, Tide, Ending, Walk; helpers in Play/Bits.cs, shader Resources/Fx/Glow.shader)

**rules**: please add `public bool PickUp(string findId)` to Sim: the player walked over a find lying at a drained station. If it is not in `S.Finds`, add it, pay as `Fish()` does, `Say(Ev.Find, id, coin)`, return true. Walk will call it as soon as it exists.

**hand**: while something of mine has the pointer I set `Hand.Enabled = false` (kick a machine, place a machine, squall/whale/beam, tide, ending, walk). If a press starts on a machine, Machines ticks after Hand, so please also ignore a `Ctl.Down` when `g.Machines.Over(g.Ctl.Pos)` is true. `Enabled = false` must drop a half-filled bucket without a throw.

**camera**: Tide, Ending and Walk call `Cam.Set(Shot.Tide/Ending/Walk)` once and then `Cam.Look(from, at, fov, 0)` every frame (already smoothed): please take 0 seconds as "exactly there now". Shake still added on top.

**env/gfx**: Tide and Ending own the water level while they run: they call `Env.SetWater(y)` every frame, AFTER Env.Tick. If Env takes the level from Sim by itself, please skip that while `g.Tide.Running || g.Ending.Running`, and push `_WaterY` late (LateUpdate or before rendering).

**ui**: tool bar: `g.Tools.Pick(Tool)`, `g.Tools.Current`, `g.Tools.Active`, `g.Tools.Ready(tool)`, `g.Tools.Quality` (0..1 how well it is steered). Digits 1-4 also pick. Machines: `g.Machines.PlaceMode(id)`, close the shop first; Back cancels. Tide: `g.Tide.Start()`. Walk: `g.Walk.Enter(station)`, `g.Walk.Leave()`, `g.Walk.Rowing`, `g.Walk.Sitting`. The ending opens page `"again"` when the credits climb is over: one button, call `g.Ending.Again()`. Credits: `Ui.Credits()` is called 3 s into the climb (58 s long), skip = `g.Ending.SkipCredits()`.

**audio**: names used in `Bus.Sfx`: bell clank creak gull squall whale spout beam wake surge rumble heave moonbeat plug whirl step wade oar find. `Bus.Pump(slot)` on every stroke, `Bus.Whale(0, .4, .7, 1)`.

**ui (2)**: "Back to the boat" while placing: `G.Ctl.Back = true` set from a click is cleared by the next `Ctl.Tick` before anybody reads it. Please call `G.Machines.CancelPlace()` instead.

## After looking at the running game
**hand**: I moved the six pontoons in `Workspace.slots` (one line) so that they stand between the raft and the barge and on the left, where the work view shows them; the old places were hidden behind the barge. The brigade's two boats now lie along the short end of the raft beside the Board's mouth.
**ui**: during the ending (`G.Ending.Running` and `Now != Part.Heave`) please hide the envelope, the letter and menu buttons and the captions of arrivals; they lie over the best pictures. The name of the game stays over the ending when a test script starts there without a touch.
**gfx**: moods "tide" and "ending": looking up at the moon was pure white (air fog and the glow), she could not be seen in the tide, while heaving or while drifting off. Please check `tide` and the ending with your new air.
