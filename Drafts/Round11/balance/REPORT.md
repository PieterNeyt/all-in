# How many nights, and is every choice worth it?

Whole games from the first night to the front door, simulated 24-12 over the real classes of `Merged` (Goods, LootSpawn, BagRules, NightRules, NightRing, HunterRules, HunterSight, NpcGround) in the room plans of the hunter agent. Nights of 300 s. 300 groups a line, 200 for tools, 400 nights for rooms.

**The plan does not say how long the game should be.** MASTERPLAN only asks for 3 nights without getting stuck. I took 8 to 10 nights, 35 to 55 minutes: four things to earn, and about two nights for each. The team has to say whether that is right.

## 1. Length, before and after
"Opens all" buys Spell, Welder, Crowbar, Dynamite and nothing else. Three numbers: quick tenth / middle / slow tenth of the groups. Minutes count each night as played, plus 1.5 minutes of selling and buying (my guess).

| players | END before | minutes | over 10 nights | END after | minutes | over 10 nights |
|---|---|---|---|---|---|---|
| 1 | 12 / **14** / 17 | 64 | 97% | 6 / **8** / 10 | 36 | 8% |
| 2 | 7 / **8** / 10 | 40 | 2% | 7 / **8** / 10 | 41 | 4% |
| 3 | 6 / **6** / 7 | 30 | 0% | 8 / **9** / 10 | 47 | 2% |
| 4 | 5 / **6** / 6 | 29 | 0% | 9 / **9** / 11 | 49 | 12% |

| players | Library, Bath, Dining before (middle night) | after |
|---|---|---|
| 1 | 4, 7, 11 | 3, 4, 5 |
| 2 | 3, 4, 7 | 3, 4, 5 |
| 3 | 2, 4, 5 | 3, 4, 6 |
| 4 | 2, 3, 5 | 3, 4, 6 |

No group stays stuck for good: nothing in the rules can make you lose, so everybody gets there in the end. Whether real people give up earlier the simulation cannot say.

## 2. Coins and catches (before; after differs little)

| players | coins a night with 0 / 1 / 2 / 3 rooms opened | nights with somebody caught | catches a player a night | everybody caught | loot dropped a catch |
|---|---|---|---|---|---|
| 1 | 18 / 26 / 31 / 31 | 36% | 0.36 | 36% | 10.5 coins |
| 2 | 35 / 51 / 58 / 60 | 59% | 0.38 | 7% | 9.8 |
| 3 | 49 / 74 / 84 / 77 | 68% | 0.36 | 1% | 9.4 |
| 4 | 61 / 91 / 103 / 96 | 75% | 0.33 | 0% | 9.7 |

One player brings home 1.5 to 1.8 loads a night. The open rooms hold about 98 coins; four players already take 61 of them.

## 3. What is wrong with the numbers of the plan
1. **Rooms do not pay.** Straight to the dynamite, without opening one room, is always faster: 7 nights against 14 alone, 5 against 8, 4 against 6, 3 against 6 with four. After the change: 7 against 8, 8 against 8, 8 against 9, 9 against 9. So opening everything costs about one night at most.
2. **Group size.** Four people earn 3.4 times as much as one, for the same prices.
3. **The crowbar** (120) buys the room that is richest on paper, but whoever goes there alone brings home less than from the free gallery, with three times the chance to be caught.

Everybody to one room, all rooms open:

| room | price before, after | coins in it | one player brings home | caught | four players bring home |
|---|---|---|---|---|---|
| Arched corridor | free | 19 | 14 | 0.14 | 19 |
| Portrait gallery | free | 46 | **25** | 0.18 | 39 |
| Chair room | free | 34 | 16 | 0.19 | 22 |
| Library | 30, 15 | 48 | 19 | 0.28 | 36 |
| BathHouse | 70, 25 | 28 | 16 | 0.21 | 27 |
| Dining hall, 10 pieces | 120 | 52 | 22 | 0.51 | 41 |
| Dining hall, 14 pieces | 35 | 76 | **29** | 0.54 | 61 |

Least worth the walk: the corridor and the chair room (free, so harmless), then the bath house. The bath does make nights safer: solo groups with Library and Bath open are caught in 33% of nights, with Library alone 47%. Probably because the ring is less cut up; not proven.

## 4. Tools
Nights to the end (mean) when a group buys that one thing extra, the horn, broom and goggles after the Library, the torch first.

| extra | 1 player before | after | 4 players before | after | what it does |
|---|---|---|---|---|---|
| nothing | 14.1 | 8.4 | 5.6 | 9.5 | |
| Torch 5 | 15.8 | 9.5 | 5.8 | 9.7 | |
| Horn 25, after 10 | **18.9** | 9.4 | 6.1 | 9.7 | caught 36% to 27% of nights alone, 74% to 64% with four |
| Broom 10 | 16.0 | 9.7 | 5.9 | 9.8 | caught 74% to 68% with four, alone almost nothing |
| Goggles 40 | 16.5 | 10.4 | 6.2 | 10.2 | nothing the torch does not do |
| Torch, horn and broom | **27.2** | 13.6 | 6.6 | 10.3 | |

- Bought too early: the horn for one player. At 25 it costs five nights. At 10 it costs one, and that is a fair price for safety.
- Never worth it by the numbers: the goggles at 40. I left them, because what they are worth lies in the dark, and that is my guess in this simulation (see 6).
- The real price of every tool is the pocket: one of three. For one player the torch costs a night although it is only 5 coins. "At the belt, takes no slot" would solve it, but that is a rule and not a number, so it is not in FIXES.

## 5. The change (FIXES.md, 6 blocks)

| number | plan | proposed | by |
|---|---|---|---|
| Dynamite | 100 | **100 for each player** | [TEAM] |
| Spell | 30 | **15 for each player** | plan |
| Welder | 70 | **25 for each player** | plan |
| Crowbar | 120 | **35 for each player** | plan |
| Horn | 25 | **10** | plan |
| Pieces in the dining hall | 10 | **14** | plan |

**The team has to agree on all six, and first of all on the dynamite: 100 is a decision of the team.** One player still pays 100. Loot values, torch, broom, goggles, night and demon stay.

Paid by the head is the one thing that is more than a number: two small functions in `Goods` and one in `Shop`. Without it no price fits one and four players. I also tried more or fewer pieces instead: 8 more in every room only brings one player from 14 to 11 nights, and 4 fewer only brings four players from 6 to 8, with half the loot to find.

To know:
- The tag on the plank is painted and shows the price for one player; the words at the cross hair show the whole price.
- The price follows who plays now. A friend who leaves makes it cheaper.
- The dynamite burns in the first 45 s of a night, when he does not hunt. The bang does not call him then: `HunterRules.Noise` returns as long as he is calm. The end is without danger. Not changed, no number.

## 6. How sure is this
Does not change the answer:

| test, opens all | 1 player before, after | 4 players before, after |
|---|---|---|
| players 30% quicker | 14, 8 | 6, 9 |
| players 50% slower | 15, 9 | 6, 10 |
| demon at 5.0 m/s after the hour (BESLIST) instead of 6.6 (Merged now) | 14, 8 | 6, 9 |

Guesses of mine, not measured on people:
- How people search: places from the plan that they notice (7 in 10), 1 to 4 s for each, 5 m of sight in the dark and 9 m near a lamp; 1.5 times slower in the first night.
- Torch and goggles: 10 m of sight and 20% quicker searching. Their rows say little more than what a lost pocket costs.
- Everybody can free a friend and shares what he has seen. Nobody does stupid things on purpose, and fear does not make anybody stop.

Not the real thing:
- The places for loot are those of MASTERPLAN in the rooms of the older Castle.unity, not the new Stashes of the rooms agents. Five places in the chair room (15, 16, 21, 22, 23) could not be reached there and were left out, so the chair room comes out a little low.
- Nothing ran in Unity. The game with FIXES in it compiles: 0 errors (`Check/compile.sh`).

First thing to check with people: coins after night 1. The simulation says 16 / 28 / 41 / 51 for 1 / 2 / 3 / 4 players. If it is far off, scale the prices by the same part.

## Do it again
`bash Check/sim.sh before merged game 300 1234 Spell+Welder+Crowbar+Dynamite,Dynamite`, with `after` for FIXES. Tries without touching a file: add `Horn=15 "Library=11" Slower=1.5`. Rooms: `bash Check/sim.sh after merged rooms 400 124`.
