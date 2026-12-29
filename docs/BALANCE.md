# Balance

Three pretend people play the whole game without pictures (`bot/Player.cs`), using only what the view uses. Numbers below are from the run that wrote this page.

| Player | How they play | Ends after | Target |
| --- | --- | --- | --- |
| Careful | aims well, buys what the shop suggests, four high tides (46, 142, 335, 590 m) | 3.07 h | 3 to 5 h |
| Careful, never a high tide | the same, refuses the moon | 3.46 h | under 7 h, no dead end |
| Sloppy | a third of the throws miss, buys at random, slow | 4.27 h | under 6 h |
| Idle | one minute every twenty, a night of eight hours every twelfth time | 23.7 h on the clock | about a day |

Careful player: never more than 92 s without something new or useful (any purchase counts). Counting only things never seen before (upgrade, vessel, machine stage, station, find, letter, lamp, high tide), 252 of them in 184 minutes: 62 % of the game is in stretches of 90 s or less, the longest is 192 s (at 101 min, Fleet to Admiral). The thin part is minutes 65 to 120.

## Rerun
- `bot/run.sh` (about 10 s): all players, all rule tests, the timeline. Ends with PASS or the number that failed.
- `bot/run.sh who careful new` (or `sloppy`, `idle`): one player, every new thing with its minute, all waits over 90 s.
- `bot/run.sh doc <file>`: the same as the first, and writes the timeline to a file.
- `bot/run.sh tune 60 costs`, then `python3 bot/apply.py build/rules/tuned.txt < build/rules/tuned.txt.lpm`: searches for litres per metre and prices that hit the minutes in `Target` and `Wish` (`bot/Program.cs`), keeps the best round. `BOT_SEED=n` tries another path. The search is jumpy: a small price change reorders purchases, so always run `bot/run.sh` afterwards.

## The rules that hold it together
- **Litres per metre** (`Sim.Lpm`): the difficulty curve, tuned.
- **The ebb** (`Sim.Flow.cs`, `Ebb*`): after 45 s without getting one step deeper (2 %, at most 7 m) the water gets lighter, more every second. Each step pays back 78 s of it, so whoever stays slow keeps the help and nobody takes much longer than 78 s a step. It grows at 12 % speed when nobody throws or nobody is there.
- **The way back** after a high tide takes about a minute with The Sea Remembers, two and a half without, however weak you are.
- **Quiet moments** (`State.Still`): letters wait for 55 s of quiet, finds come up for sure after 80 s with the spyglass (113 s without), and the three finds of a station lie one below the other. Lamps of the deep hang 24 m apart from 400 m down.
- **Endless** is a race: a long scale of clean catches and good use of the odd rule make the sea go faster (3 to 5 minutes played well, 7 to 10 played carelessly).

## Timeline of the careful player
Income is coin a second, flow is litres a second. Vessels and machine stages are listed the first time only.
```
  time      level      what
  0:00:11       0.3 m   A Bigger Bucket  60   (income 4.8, flow 4.8)
  0:00:25       0.7 m   Rubber Gloves  130   (income 7.2, flow 6.7)
  0:01:00       1.9 m   bucket is now a Coal Scuttle
  0:01:13       2.5 m   Boots with Opinions  320   (income 21, flow 17)
  0:01:39       3.7 m   Hand Pump  700   (income 24, flow 18)
  0:02:00       4.6 m   Follow-Through  800   (income 36, flow 27)
  0:03:02       7.5 m   The Copper Funnel  1,800   (income 83, flow 55)
  0:03:12       7.9 m   Milkmaid's Yoke  4,500   (income 403, flow 61)
  0:03:34       9.0 m   bucket is now a Milk Churn
  0:04:15      11.1 m   The Singing Bucket  14.0 k   (income 558, flow 202)
  0:04:54      12.9 m   Hand Pump level 10
  0:06:16      15.6 m   bucket is now a Tin Bath
  0:07:42      17.7 m   Second-Hand Spyglass  250 k   (income 12.5 k, flow 952)
  0:07:53      17.9 m   Hand Pump level 25
  0:07:56      18.0 m   -- Chimney Row --
  0:10:16      21.6 m   The Flat Throw  570 k   (income 27.1 k, flow 1,951)
  0:13:02      28.0 m   -- Cathedral Square --
  0:13:02      28.0 m   Another Pontoon  900 k   (income 11.5 k, flow 2,569)
  0:14:10      30.5 m   Shrimping Net  1.10 m   (income 11.8 k, flow 2,712)
  0:15:51      33.3 m   bucket is now a Half a Beer Barrel
  0:16:24      34.5 m   One Packet of Seeds  1.60 m   (income 89.4 k, flow 3,915)
  0:17:56      37.0 m   The Long Arm  2.40 m   (income 21.1 k, flow 3,829)
  0:18:40      38.0 m   -- Tram Street --
  0:18:43      38.1 m   Siphon  2.70 m   (income 118 k, flow 3,899)
  0:20:01      39.8 m   The Heavy Hand  3.40 m   (income 51.5 k, flow 5,000)
  0:20:19      40.1 m   Hand Pump level 50
  0:21:24      41.5 m   The Tea Urn  3.80 m   (income 236 k, flow 8,040)
  0:23:17      43.3 m   The Brigade Line  5.50 m   (income 72.9 k, flow 9,874)
  0:24:47      45.0 m   On the Meniscus  11.0 m   (income 271 k, flow 18.4 k)
  0:25:46      46.0 m   HIGH TIDE 1, flotsam 5
  0:25:46       0.0 m   The Sea Remembers  2   (income 0, flow 7,757)
  0:25:46       0.0 m   A Raft Kept Dry  3   (income 0, flow 7,757)
  0:26:47      46.0 m   back at the old best after 1 min 01 s
  0:29:24      48.0 m   -- The Quay --
  0:30:22      48.9 m   A Drawer Full of Door Keys  12.0 m   (income 1.12 m, flow 31.6 k)
  0:32:05      50.4 m   Siphon level 10
  0:32:39      51.1 m   The Common Shaft  16.0 m   (income 465 k, flow 65.0 k)
  0:33:23      52.1 m   Permit for Weather  19.0 m   (income 432 k, flow 71.3 k)
  0:33:29      52.7 m   Wind Screw  22.0 m   (income 1.63 m, flow 68.2 k)
  0:36:17      57.4 m   Best Lamp Oil  64.0 m   (income 3.62 m, flow 131 k)
  0:37:26      60.0 m   -- The Harbour Floor --
  0:38:59      64.0 m   Wind Screw level 10
  0:39:25      66.6 m   Storm Drains  430 m   (income 10.7 m, flow 645 k)
  0:40:50      69.7 m   bucket is now a Church Bell
  0:43:34      74.8 m   The Duchess  980 m   (income 39.1 m, flow 1.08 m)
  0:45:30      79.5 m   The Bucket Union  1.60 bn   (income 35.4 m, flow 1.43 m)
  0:45:49      79.9 m   Siphon level 25
  0:46:52      81.3 m   Hand Pump level 100
  0:51:05      87.2 m   The Frost Pail  2.60 bn   (income 91.1 m, flow 2.21 m)
  0:51:12      87.8 m   Storm Kite  2.60 bn   (income 191 m, flow 2.21 m)
  0:53:08      89.9 m   Wind Screw level 25
  0:53:11      90.0 m   -- The Kelp Forest --
  0:56:35      96.8 m   The Magnet Pail  13.0 bn   (income 328 m, flow 8.82 m)
  0:57:23      98.9 m   Siphon level 50
  0:59:56     107.6 m   Hymns for Bailing  17.0 bn   (income 254 m, flow 12.0 m)
  1:00:29     109.0 m   The Duchess level 10
  1:02:13     114.6 m   bucket is now a Rowing Boat
  1:03:52     122.6 m   Rudder for a Waterspout  43.0 bn   (income 2.62 bn, flow 18.8 m)
  1:08:27     140.0 m   -- The Shelf --
  1:08:37     140.5 m   Wind Screw level 50
  1:08:59     142.0 m   HIGH TIDE 2, flotsam 20
  1:08:59       0.0 m   The Night Shift  3   (income 0, flow 31.4 m)
  1:08:59       0.0 m   Force of Habit  5   (income 0, flow 31.4 m)
  1:08:59       0.0 m   The Pump Left Running  6   (income 0, flow 31.4 m)
  1:09:56     142.1 m   back at the old best after 56 s
  1:15:27     153.2 m   The Whale's Telephone  28.0 bn   (income 482 m, flow 13.7 m)
  1:15:28     158.8 m   Seven Mirrors  41.0 bn   (income 4.89 bn, flow 13.7 m)
  1:17:59     166.7 m   Market Day  160 bn   (income 11.0 bn, flow 28.9 m)
  1:20:07     172.2 m   Stokers  290 bn   (income 20.2 bn, flow 40.9 m)
  1:20:30     178.2 m   Seven Mirrors level 10
  1:21:43     185.2 m   The Duchess level 25
  1:22:15     190.5 m   A Song She Likes  210 bn   (income 163 bn, flow 506 m)
  1:22:18     192.4 m   Hand Pump level 150
  1:22:24     195.9 m   Seven Mirrors level 25
  1:22:58     200.0 m   -- The Fleet --
  1:23:15     207.2 m   bucket is now a Swimming Pool
  1:24:24     217.6 m   Mirror Relay  33.0 tn   (income 1.70 tn, flow 1.03 bn)
  1:26:11     224.9 m   Siphon level 100
  1:26:12     225.2 m   The Duchess level 50
  1:28:53     238.0 m   Wind Screw level 100
  1:30:31     243.6 m   Her Grace's Good Slippers  81.0 tn   (income 5.06 tn, flow 3.16 bn)
  1:34:16     257.9 m   Hand Pump level 200
  1:37:18     268.5 m   Seven Mirrors level 50
  1:40:30     280.2 m   -- The Admiral --
  1:40:36     280.3 m   The Admiral's Bilge  350 tn   (income 15.7 tn, flow 9.10 bn)
  1:41:21     285.0 m   The Whale's Second Spout  530 tn   (income 25.9 tn, flow 10.6 bn)
  1:49:16     334.8 m   The Admiral's Barometer  250 tn   (income 98.0 tn, flow 24.8 bn)
  1:49:18     335.0 m   HIGH TIDE 3, flotsam 57
  1:49:18       0.0 m   The Steward  8   (income 0, flow 36.3 bn)
  1:49:18       0.0 m   A Thoughtful Sluice  8   (income 0, flow 36.3 bn)
  1:49:18       0.0 m   Return to Sender  10   (income 0, flow 36.3 bn)
  1:49:18       0.0 m   The Cooper's Apprentice  12   (income 0, flow 36.3 bn)
  1:49:18       0.0 m   Moonlight in a Jar  14   (income 0, flow 36.3 bn)
  1:50:02     335.1 m   back at the old best after 43 s
  1:51:53     354.4 m   The Duchess level 100
  1:56:43     395.1 m   The Admiral's Bilge level 25
  1:57:19     405.0 m   -- The Lip --
  1:58:13     413.2 m   The Burning Glass  100 qd   (income 17.4 qd, flow 348 bn)
  2:00:25     430.3 m   A Sunday Arm  0   (income 6.96 qd, flow 492 bn)
  2:01:02     432.7 m   Seven Mirrors level 100
  2:02:22     439.3 m   The Bellows  200 qd   (income 11.8 qd, flow 682 bn)
  2:05:25     462.2 m   The Bellows level 10
  2:06:44     473.6 m   The Admiral's Bilge level 50
  2:08:39     489.9 m   The Bellows level 25
  2:09:52     503.0 m   The Lighthouse Lens  33.0 qn   (income 6.63 qn, flow 98.0 tn)
  2:13:59     530.4 m   Seven Mirrors level 150
  2:17:32     546.8 m   Siphon level 250
  2:18:17     551.5 m   -- The Smokers --
  2:19:39     558.3 m   The Bellows level 50
  2:22:00     573.2 m   The Admiral's Bilge level 100
  2:22:03     573.6 m   The Duchess level 200
  2:25:01     590.2 m   HIGH TIDE 4, flotsam 170
  2:25:01       0.0 m   The Moon Leaves a Ladder  16   (income 0, flow 1.00 qd)
  2:25:01       0.0 m   The Lower Pell Museum  18   (income 0, flow 1.00 qd)
  2:25:01       0.0 m   Tea on the Roofs  22   (income 0, flow 1.00 qd)
  2:25:01       0.0 m   Second Wind  26   (income 0, flow 1.00 qd)
  2:25:01       0.0 m   A Link of Her Chain  34   (income 0, flow 1.00 qd)
  2:25:01       0.0 m   Her Other Hand  50   (income 0, flow 1.00 qd)
  2:25:08     127.2 m   Siphon level 150
  2:25:09     140.3 m   Siphon level 200
  2:25:12     179.7 m   Wind Screw level 150
  2:25:13     192.8 m   Wind Screw level 200
  2:25:14     205.9 m   The Duchess level 150
  2:25:47     590.2 m   back at the old best after 45 s
  2:26:27     613.0 m   The Number Seven, Extended  11.0 aa   (income 3.61 aa, flow 31.9 qd)
  2:26:49     619.5 m   Wind Screw level 250
  2:33:50     695.1 m   Seven Mirrors level 200
  2:34:56     702.5 m   -- The Lamp Garden --
  2:34:57     702.5 m   The Echo  270 qn   (income 6.46 aa, flow 48.8 qd)
  2:37:25     717.2 m   Siphon level 300
  2:50:12     800.0 m   A Hook for Her Chain  20.0 tn   (income 3.76 aa, flow 66.0 qd)
  2:53:10     850.0 m   -- The Plug --
  2:55:55     892.1 m   The Bellows level 100
  2:56:29     895.5 m   The Duchess level 250
  2:58:28     938.2 m   The Admiral's Bilge level 150
  3:04:02    1000.0 m   plug out after 7 heaves
```

## Checks
```
Careful player
  ok    nothing broke 
  ok    reached the end
  ok    first pail lowers the sea by 4.5 cm (3 to 5)
  ok    first upgrade at 12 s (20)
  ok    first machine at 99 s (90)
  ok    Chimney Row at 7.9 min (7 to 9)
  ok    act 2 at 13.0 min (13)
  ok    high tide 1 at 25.8 min (25)
  ok    high tide 2 at 69.0 min (68)
  ok    high tide 3 at 109.3 min (110)
  ok    high tide 4 at 145.0 min (146)
  ok    from 46 m: back in 61 s, 32 m after 30 s
  ok    from 142 m: back in 57 s, 98 m after 30 s
  ok    from 335 m: back in 43 s, 237 m after 30 s
  ok    from 590 m: back in 45 s, 430 m after 30 s
  ok    plug at 3.06 h (3 to 3.75)
  ok    end 43 s after that, 7 heaves
  ok    longest time without anything new or useful: 92 s at 18 min (90)
  ok    longest time without something never seen before: 192 s at 101 min; 62 % of the game is in stretches of 90 s or less, 35 are longer, 252 new things in all
  ok    47 named upgrades, 34 change how you play, 16 keepsakes, 7 machines, 42 finds, 49 letters
  ok    everything was bought by the end 
  ok    42 of 42 finds
  ok    49 of 49 letters

Sloppy player
  ok    nothing broke 
  ok    end after 4.27 h (under 6), 7 tides, level 1000
  ok    no dead end: somebody careful who never lets the tide in ends after 3.46 h (under 7), level 1000 

Idle player
  ok    nothing broke 
  ok    end (15 to 36) after 23.7 h on the clock, 8 tides, level 1000

Rules
  ok    save round trip (1803 characters)
  ok    a loaded game goes on exactly like the original
  ok    damaged saves: 1978 of 1978 reported, none thrown
  ok    a save from a newer version loads and says so
  ok    unknown ids dropped, wild numbers tamed
  ok    clock going backwards changes nothing
  ok    and time counts again from there
  ok    time away is never paid twice
  ok    thirty years away pays 12 h
  ok    three different things wash up, one can be taken
  ok    nonsense clocks are ignored
  ok    time already played is not paid again
  ok    an hour away equals an hour watching (268.1 m, 268.1 m)
  ok    5 either/or pairs, refunds give back exactly what was paid, no more
  ok    every upgrade changes something
  ok    every upgrade has its own words 
  ok    letters under 60 words (longest end, 52)
  ok    three finds at each of 14 stations
  ok    twenty throws a second give 1.36 times the water of a steady rhythm
  ok    nonsense from the view does no harm
  ok    endless, neat: The Moon Sits Close 4.1 min, Boiler Holiday 3.4 min, Wash Day 3.3 min, Gale Warning 3.5 min, Thick Water 5.3 min, Everyone's Birthday 3.3 min, Bells Only 3.3 min
  ok    endless, careless: The Moon Sits Close 7.9 min, Boiler Holiday 6.6 min, Wash Day 8.0 min, Gale Warning 6.9 min, Thick Water 10.3 min, Everyone's Birthday 6.5 min, Bells Only 9.7 min
  ok    playing well wins the race: 3.7 against 8.0 min on average
  ok    numbers read well: 1,234, 12.3 k, 4.56 m, 7.80 ae, 40 baths, 400 swimming pools, 166 lakes, 4.2 cm

PASS in 9.2 s
```
