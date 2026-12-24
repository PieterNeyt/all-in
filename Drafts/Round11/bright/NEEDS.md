# bright: needs
## In this order
1. Add `bright` at the end of parts.txt and merge (FIXES.md and SHADERS.md; both fit on Merged, compiled with all parts: 0 errors).
2. `Demon.Build()` (Hotel/Night/The demon): the prefab gets his faint light. Without this step DemonLook fails, because Sheen is empty.
3. `NightSetup.Build()` (`bash AgentScripts/night.sh scene`). No room or hall has to be made or baked again.
4. `bash AgentScripts/night-look.sh`, everything.

## Cause
- The bake is there and covers the rooms, but gives almost nothing: median 0.007 to 0.04 in the ring grids, against 0.12 in the hall and 0.11 in the bedroom. The grids in Git from before round 11 have 0.03 to 0.3: 4 to 9 times as much.
- That came with the rooms-* parts: lamps two to three times weaker with shorter ranges, darker colours, and so less thrown back.
- Where a room has a bake it replaces the ambient light, so the ambient colours of HallScene do not reach the ring rooms.
- In the last minute NightClock puts out nearly every lamp and Midnight takes 62% (at 20 s) of what little is left.
- Not the cause: lamps in the bake, a missing binding (seen from the far door the bedroom has 4% black in Unity; drawn with the bake 5%, without it 16%), part light.

## What to look at
Drawn outside Unity with the real models, lamps and bake (`bright/Check`), view "door" of NightLook. The tool gives the old pictures within about 1 point of median and 15 points of black, except the library, where Unity shows more moon. Black in Unity can differ.

| Room | start: median, black% | 20 s left: median, black% |
|---|---|---|
| Arched corridor | 8.0, 19 | 3.7, 38 |
| Library | 6.0, 9 | 2.2, 43 |
| BathHouse | 6.7, 12 | 3.6, 34 |
| Chair room | 5.2, 6 | 2.9, 27 |
| Portrait gallery | 5.8, 8 | 3.2, 24 |
| Dining hall | 8.4, 3 | 4.8, 23 |

- Hall and bedroom must measure the same as before, also in the last minute.
- Too bright or too flat: only the table `Bounced` in NightSetup (room, gain, least light), then step 3 again. Last minute: `Milder` in NightClock.
- Demon: "HE IS TOO DARK" should be gone at 3 m on all levels. Look at 5 m as well, and that the floor and walls around him do not light up. Too strong or weak: `Shine` in DemonLook (3 at the start, 5 as the whole demon).

## CHOICES
- The lamps themselves stay as they are, so the pools of light stay and no lamp costs more.
- His light hangs beside and above whoever looks, throws no shadow and only reaches Light Layer 1, in which only he is.

## NOT proven
Nothing of this ran in Unity. The demon was not drawn, only reckoned from the colours of his clothes. Not measured: frame time (one line more per room in the shader, one small lamp without shadow).
