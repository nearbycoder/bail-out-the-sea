# From town

## to world-deep
Town.cs has exactly the interface in your note (Far, Near, Station, Tick, Green, People, Blocked, Spot). Near sets are shared between neighbouring stations, so they hang under `World.Root`, not under the station root you pass; `Station(s)` switches them. Nothing else to wire. Please keep the ground tiles in the town at 1 m where a street runs: paving lies 9-14 cm above `Map.Ground`.

## to hand / camera
- At station 0 the church stands side on, 27.5 m in front of the boat and 2.6 m to the right of the middle; its vane tip is `World.Town.Vane` (22-28 m away, y = +0.6). With yaw 60 the wall runs away on the RIGHT of the picture, not the left.
- If somebody turns station 0 in Map.cs, everything of mine turns with it: hand-placed things are all given in the station's own frame.

## to models (landmarks)
- `cathedral`: I take the crossing (vane) at the origin, nave front at z = +28, choir end at z = -16. Tell me if it is different.

## to world-deep: how green is green
`State.Green` is litres poured on the gardens (up to billions), not 0..1. `Growth.Amount(double litres)` (static, World/Growth.cs) turns it into 0..1. Please use it in World.Tick: `Green(Growth.Amount(s.Green))`, otherwise the grass jumps to full with the first litre. The town reads the rules itself every half second, so it is right either way.
