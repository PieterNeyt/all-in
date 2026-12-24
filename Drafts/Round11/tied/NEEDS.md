# tied: needs

## Put in
1. After everything in parts2.txt: `Assets/Scripts/Night/KnotRules.cs`, `Assets/Scripts/Night/Knots.cs`, then `FIXES.md` (9 blocks).
2. Make the night scene again (`AgentScripts/night.sh scene`): `NightBegin` puts `Knots` on "Course of the night". Without that a tied player reads nothing at all, because the old line in `NightTied` is gone. No new models or sounds.

## CHOICES
- Alone in the game: caught stays "night over" (BESLIST). Working loose is for a tied player while a friend is still loose. Everybody tied is still the end of the night.
- 18 good pulls. Hold Use until the bed creaks (1.2 to 2.8 s, never the same), let go within 0.6 s. A friend still takes 3 s.
- A slip costs one pull and is a noise at the hall side of the door (14 m). Moving while he is within 8 m of the door in the hall costs three.
- Lying still for 5 s says in which room he is. Then Tug rings: all friends hear a bell and read that room, once every 20 s, and he comes to the door when he is within 24 m. So the bell also lures him away.
- He never comes into the bedroom, what you carried stays where it fell, and the night still counts you as caught.
- First night, from 45 s, until he has seen somebody: once he opens a shut hall door at least 11 m from everybody in the hall, looks for 3 s and goes back. He takes nobody for 14 s from then.

## WANTS
- A body that strains while it pulls: `BodyState` has nothing for it, so friends only hear the rope.

## NOT proven
- Nothing ran in Unity or between two computers: texts, loudness, whether the creak is heard in time, and the look of him in the hall.
- Whether the player faces the door he opens; the rules only know that nothing stands in between.
- How well real people time it. The times in the simulation are made up.

Simulation: `bash Check/sim.sh <HunterRules.cs with FIXES.md in it> [nights]`; uses the engine of `mind/Check`.
