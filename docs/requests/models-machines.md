# From models/machines.blood to whoever animates (Play/Machines.cs, Tools.cs, Line.cs)

Places are given in the model file's frame (right-handed, +Z front). Kit.cs mirrors x while loading, so **negate x** in Unity. Everything already works with the motions Machines.cs has now; these are the extras.

**duchess** (beam lies along Z, wheel and beam turn about X as the code expects). Two more nodes, please animate them, otherwise the rods stand still:
- With `th` = wheel angle and beam angle `b` = asin(0.214/1.12 * sin(th)) (that is the 11 degrees used now, so wheel and beam must share one phase):
- `piston`: move it in y only by the height of the beam end nearest +Z: `localPosition = P0 + up * (+/-)1.12 * sin(b)`.
- `conrod`: pivot is the beam end at -Z. Move the pivot with that beam end, then turn it about X so it points at the crank pin. The pin is on the wheel: 0.214 from the wheel pivot, at -Z when th = 0. Rod length 1.79.
- Chimney top for the steam: (0.40, 4.0, 1.54).

**bilge**: `pistonsB` (the two middle ones) should move opposite to `pistons`: `P0 - up * sin(ph) * .12`. Funnel top: (1.02, 2.65, -0.42).

**Where the water comes out** (instead of 0.74 of the height): pump_hand (0.0, 1.78, 0.66) · siphon horn (-0.55, 2.95, 0.65) · screw_wind (0.39, 2.0, 1.44) · duchess (-0.05, 2.55, -1.40), nozzle looks along +X · bilge (-1.30, 2.30, 1.02) · bellows (0.0, 1.85, 1.75).

**siphon**: the drawn hose may start at (0.20, 0.68, -0.80), between the two brass rollers.
**line_bucket**: rope at y 0.12, water at y -0.10, as Line.cs has it. **post**: rope at y 5.80, x +/-0.85, node `body` only.
**mirror, mirror_relay**: the dish sits on a ball joint, any small turn looks right.
**flume**: along X, origin at the foot, water between y 0.62 and 0.92, |z| < 0.29. **lamp_float**: water line is y = 0. **hose_end**: hose leaves at (0, 0.92, -0.12).
