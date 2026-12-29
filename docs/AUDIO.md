# Sound

Everything is synthesised by `audio/*.py` (numpy, scipy): plucked strings are delay lines (Karplus-Strong), bells and bars are sums of dying modes, the concertina is two detuned reeds through a wooden box, voices are formants, rooms are convolution with made-up impulse responses. No samples.

Build: `cd audio && ../build/venv/bin/python effects.py [name...]`, `score.py [piece...]`, then `check.py [filter]` (peaks, DC, loudness, loop seams, spectrogram pictures in `build/audio/look`). `synth.py` holds the instruments.

## Playing a sound
`Game.I.Sound.Play(name)` (flat), `.At(name, pos)` (3D), `Bus.Sfx?.Invoke(name, pos)`, `Bus.Ui?.Invoke("click")`. Unknown names are ignored. A variation is picked at random: ask for `gull`, not `gull_2`. Common other words work too (`splash`, `step`, `steam`, `crowd`, `find`...): see `Alias` in Sound.cs.
Already wired, do not play these yourself: everything on `Bus` and every `Rules.Event`; music, sea, wind and machine loops.
`Sound.Music("rooftops")` forces a piece, `Music("silence")` stops it, `Music(null)` goes back to choosing by place. `Sound.Duck(level, seconds)`. `Sound.Mood(station)` picks music and air for a place.

## Resources/Audio/Fx (mono, variations in brackets)
| Group | Names |
| --- | --- |
| Water | dip(5) dip_big(4) dip_huge(3) by vessel size, glug(4) glug_big(3), lift(5), whoosh(5) whoosh_big(4), splash_small(6) _medium(5) _large(4) _huge(3), skip(5), plop(4), drip(5), wade(5), oar(4), surge, spout(2) |
| Landing | on_wood(4) on_stone(4) mouth_copper(5) mouth_tile(5) mouth_kettle(5) |
| Reward | bell_0..7 (clean catch, D pentatonic, climbs with the streak), coin(5) tally(4) buy(3, till) stamp(3) chime(2) letter milestone |
| Buttons | click(4) hover(3) open(2) close(2) page(5) deny(3) |
| Machines | pump(5) siphon(4) creak(6) squeak(4) clank(5) chain(4) hiss(4) mirror(4) duchess(3) |
| World | gull(6) wood(4) ice(5) whale(4) bellbuoy(2) trambell(2) cheer(3) mutter(5, somebody talking) purr meow(3) wake step_cobble(5) step_sand(5) step_wood(5) |
| Ending | moonbeat(2) heave(3) heave_creak(3) plug drain (stereo, 21 s, timed to the picture) |

## Resources/Audio/Loops
wind sea deep rumble engine murmur squall beam tide. The first and last second carry fades; `Ambience.cs` overlaps two sources by one second, so codec padding does not matter.

## Resources/Audio/Music
`<piece>_a` bed, `_b` tune, `_c` extra, equal length; `pieces.json` holds the exact loop length. Each file is one pass plus 4 s of ring-out; `Score.cs` starts the next pass on the audio clock.
| Piece | Where | Key, tempo (dotted crotchet) | Loop | Stems |
| --- | --- | --- | --- | --- |
| rooftops | act 1 | D, 84 | 51.4 s | tuba and strummed guitar; concertina; brushes, glockenspiel, mandolin |
| streets | act 2 | G, 100 | 48.0 s | pizzicato; mandolin, concertina, glockenspiel; wood blocks, shaker, fiddle |
| harbour | act 3 | F (the hand pump squeaks in F), 72 | 53.3 s | cello, tuba, marimba; mandolin tremolo, concertina; drums, bowed chords |
| fleet | act 4 | B minor, 58 | 49.7 s | cello, low choir, heartbeat; lone concertina; plucked arpeggio, ship's bell |
| trench | act 5 | D minor, 46 | 52.2 s | sub, humming choir; wine glass; kalimba, whales |
| tide | high tide | D minor to major, 116 | 49.7 s | strings, tuba, drums; concertina, choir |
| heave | the plug | D minor, 60 | 24.0 s | great drum; toms and strings (rise with each good heave); choir and brass |
| credits | the climb home | D, 80 | 87 s once | begins with a kalimba, everybody in by 50 s, when the camera reaches the weathervane |
| title | first touch | D, 84 | 5.7 s once | concertina and glockenspiel |

Levels: pieces are mastered to -18 LUFS with all stems in (tide, heave, credits -16.5), effects by their loudest tenth of a second, peaks under -1.5 dB.
Import settings are set by `Scripts/Audio/Editor/AudioImport.cs`; on the web clips are decoded to memory because compressed ones start late there. `SoundWeb.jslib` wakes the audio context on the first touch and suspends it while the tab is hidden.
