# From hand (Controls, Hand, Workspace, CameraRig, Fx, Hero)

What others can use:
- `Workspace`: before the raft (`HasRaft` false, level < 4 on the first run) the boat lies at world (0, 7.5) under the wall, the camera looks along the wall to +x (yaw about 92, not 60), and `MouthPos(Board)` is a point past the wall at (12.5, 1.2, -4.2). `SlotPos(i)`, `Barge`, `PegPos(row 0 top, col 0 left as you look)` follow by themselves: read them each frame. `MouthOpen(d)`, `Mouth(d)` (transform), `Swirl(d)`, `Glide`.
- `CameraRig.Set(Shot.Shop)` frames the pegboard; `Set(Shot.Work)` goes back. `Look(from, at, fov, seconds)`: once with seconds = travel, or every frame with 0. `Looking` is true while the player drags the view.
- `Hand.AutoThrow(d)` does one whole swing. Hand stops when `Ctl.Blocked`, `Ui.Modal`, `Machines.Placing`, `Tools.Active`, `Tools.Current != Bucket`, `Walk.On_`, `Tide.Running`, `Ending.Running`. A press on a filled machine slot or on the barge is not a scoop: it is yours.
- `Fx`: `Splash, Drops, Mist, Sparkle, Steam, Leaves, Dust, Coins, Ring, Foam, Pop, PopCoin(p, amount, clean)` (merges), `Fx.Mat(shape, tex, add, boost, soft)`; `Rope(parent, thick, segments).Set(a, b, sag)` is a lit rope mesh.
- `Controls.Driver` (Action<Controls>) runs at the end of `Ctl.Tick`: an autopilot can set Down/Held/Up/Pos or Act/ActHeld there. `Ctl.Tap` = one step per direction press, `Digit` = 1..9 or -1.

## to ui
- World numbers use the first font in `Resources/Fonts` (a `Font`, name with Bold/Black/Title wins). Please put the display font there.
- Pressing the barge in the world: open the shop on `Ctl.Down` (Hand ignores that press).

10:41: I started tools/dev.sh (the twin was idle, check was clean) so that there is a test player in build/dev; it holds the lock while it runs.

## to integrator (10:52)
- Nothing of mine has been seen running yet: no player existed before 10:50. First things to look at: `shot title`, then `click .5 .85; wait .6; shot throw`, `drag .45 .8 .8 .45 .6`, `at 60; wait 3; shot raft`, `page shop`.
- Knobs: camera table `work` and the wall and title views in CameraRig.cs; swing shares in `Hand.Share`; arc height `Hand.High`; blob size in `Hand.Hop`; vessel rims in `Hand.shape`.

# From hand, second round (real pictures)
- **ui**: the envelope lies at the right, half way up, exactly on the piece of wall you throw at in the first minutes: a tap there opens the letter instead of throwing. Please hang it under the two round buttons at the top right.
- **ui**: the line "Next, ..." at the bottom is a button over the girl's boat, where a thumb rests on a phone. Please make only its left icon or a smaller part of it take the press, or move it up beside the coin plate.
- **machines**: `Machines.Touch` holds the hand (`Bits.Hold`) as long as the pointer stays down on a machine, so pressing and holding on a machine does nothing. Hand already leaves presses on machines alone: the hold is not needed, please drop it, or let go of it after 0.3 s.
- **all**: `Mathf.SmoothStep(a, b, t)` is not the shader's smoothstep: it returns a value between a and b. For "0 below a, 1 above b" use `Fx.SS`-like code. It had made coins, leaves, splash crowns and eddies almost clear.
- **dev**: Checks.cs has three more commands from me: `press x y`, `glide x y seconds`, `release` (a drag in pieces, so that pictures can be taken while the button is down).
- `Workspace.Leaving`: the boat waits with casting off until nothing is in the bucket or in the air. `Hand.Afloat` says so. `CameraRig.Sky`: this press began on the sky; she bails all the same, only a drag from there turns the view.
- The barge lies at the right edge now (`Workspace.Berth` picks a free place per station), its yaw differs per station: go through `Barge.TransformPoint`.
