# Clip: nothing goes through each other while carrying

Order: after everything in `parts2.txt`. Copy `Assets/`, then `FIXES.md` (37 blocks).
Build again: the models of `BedroomNight` ("Night ropes 0" to "3"). They are the only models that change.
Public names of Grips, DragPose, Gait and TiedPoses are the same. New: `Girth`, `TiedBody` (scripts), `BedRopes`, `BedRopePaths` (editor).
If a body or `TiedBody` changes: `bash Check/draw.sh <...>/clip/Assets/Editor/Models ropes` makes the paths of the ropes again.

## Measured
4 bodies x 27 things x 10 movements (stand, look up, look down, turn, walk, run, crouch, crouch walk, stairs up and down), seen by others and by himself, 4 x 27 x 10 x 2 = 2160 rows. Deepest point of one inside the other.

| | before | after |
|---|---|---|
| moments deeper than 1 cm (of 8640) | 2800 | 202 |
| moments deeper than 3 cm | 1018 | 10 |

The 202 includes 71 of a hand in his own body, which was not counted before.

Worst in cm, before > after, over all bodies, movements and both views:

| thing | head | torso | legs | arms | hands |
|---|---|---|---|---|---|
| Cutlery | 0.0 > 0.0 | 10.8 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Dentures | 0.0 > 0.0 | 11.4 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.4 > 0.4 |
| Receiver | 0.0 > 0.0 | 10.2 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| PocketWatch | 0.0 > 0.0 | 5.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| RoomKeys | 0.0 > 0.0 | 10.6 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Doll | 0.0 > 0.0 | 11.8 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Teapot | 0.0 > 0.0 | 14.1 > 0.0 | 0.3 > 0.0 | 1.9 > 0.0 | 0.0 > 0.0 |
| Crow | 0.6 > 0.0 | 12.7 > 0.0 | 0.0 > 0.0 | 0.3 > 1.0 | 1.4 > 0.9 |
| MusicBox | 0.0 > 0.0 | 12.8 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 1.0 > 0.4 |
| Suitcase | 0.0 > 0.0 | 8.1 > 0.0 | 8.4 > 1.1 | 0.0 > 0.0 | 0.0 > 0.0 |
| Candlestick | 0.8 > 0.0 | 11.8 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Helmet | 0.0 > 0.0 | 13.0 > 0.0 | 0.0 > 0.0 | 7.5 > 0.0 | 9.9 > 9.4 |
| Basin | 0.0 > 0.0 | 16.4 > 0.0 | 4.1 > 1.5 | 2.8 > 0.0 | 0.0 > 0.0 |
| EyeJar | 0.0 > 0.0 | 12.7 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 1.5 > 0.7 |
| GoldFrame | 0.0 > 0.0 | 13.0 > 1.9 | 2.2 > 0.0 | 4.0 > 0.0 | 0.0 > 0.0 |
| Skeleton | 1.5 > 0.0 | 0.0 > 0.0 | 0.8 > 0.0 | 0.5 > 0.0 | 2.2 > 1.2 |
| GoldChair | 4.3 > 0.0 | 0.0 > 0.0 | 2.7 > 0.0 | 0.6 > 0.0 | 2.1 > 1.7 |
| GoldClock | 2.4 > 0.0 | 0.0 > 0.0 | 6.6 > 0.0 | 1.6 > 0.5 | 10.3 > 2.4 |
| Bust | 1.7 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 8.0 > 2.4 |
| Torch | 0.0 > 0.0 | 12.7 > 0.0 | 0.0 > 0.0 | 0.0 > 0.1 | 0.0 > 0.0 |
| Dynamite | 0.0 > 0.0 | 12.4 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Goggles | 0.0 > 0.0 | 9.9 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Horn | 0.0 > 0.0 | 13.4 > 0.0 | 2.2 > 0.0 | 2.1 > 1.6 | 0.0 > 0.0 |
| Broom | 0.0 > 0.0 | 13.2 > 0.8 | 4.3 > 2.2 | 1.1 > 0.0 | 0.0 > 0.0 |
| Spell | 0.0 > 0.0 | 12.5 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 | 0.0 > 0.0 |
| Welder | 0.0 > 0.0 | 12.3 > 0.0 | 6.5 > 0.0 | 3.9 > 0.0 | 0.0 > 0.0 |
| Crowbar | 0.0 > 0.0 | 11.9 > 0.0 | 3.2 > 0.0 | 2.7 > 0.0 | 0.0 > 0.0 |

## What is still there
- Helmet 9 cm in the hands when a friend looks up or down: it is open below and the hand is under that opening. In `Pictures/after/helmet.png` (ahead and down) no hand comes through the metal; looking up is not drawn.
- The rest that is deeper than 2 cm is in `Pictures/after/all.txt`: single moments while turning, crouch walking and on the stairs.
- The nerd's free hand brushes his own hip when he runs (1.8 cm).
- Where an arm is too short to get around a clock or bust, the hand pushes against its front. At the round bust there are a few cm of air below that palm.

## Tied, dragged, untying
- Ropes lie on the body, a path per body. He lies on the mattress, not above it. Wriggling is smaller, or he goes through the ropes.
- Dragged: the back lay up to 10 cm in the floor (the big one), now on it. Hands not in the body.
- Untying: in the picture no hand goes into the one who is tied (not measured), but they pull in the air above the knot; from the side of the bed the ones in the middle are out of reach. Not solved: it needs a place on the bed for whoever helps.

## Not proven
- Measured and drawn outside Unity with the real Gait, Grips, Girth and TiedPoses, but Bags, Hunter and Tools are copied by hand in `Check`. Not run in the game, not with two computers.
- What it costs per frame is not measured: Grips.Put tries up to 20 times, each with at most 14 x 14 x 14 points for large things.
- Things against walls, doors and other players are not looked at.
