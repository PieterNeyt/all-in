# Tests of the new game loop
## To put in
1. `tests/Assets` goes along with the other parts (`node Drafts/Round11/merge.js castle net night ... tests`): `NightHands.cs` (walks, looks, clicks) and `NightTour.cs`. They have to be in Assets because an exe takes nothing from AgentScripts. Neither is in the exe of the players (`#if`, checked).
2. Copy `tests/AgentScripts/*` to `AgentScripts/`.
3. The scene Night has to exist and stand in the build settings (`NightSetup.Build` does both).

## Commands
| Command | What |
|---|---|
| `bash AgentScripts/night-loop.sh` | alone: locked door, six key places, key, stare, every open room and door (fps, falling), loot in sight, loot shut in, something large, home, door shut, sell, torch, next night, caught, menu, CONTINUE, night after |
| `bash AgentScripts/night-loop.sh rooms` | every room and door, with the three locks taken away |
| `bash AgentScripts/night-loop.sh hunter` | only with the real hunter: he takes the player, scare, drag, night over. With the stand-in it stops with WRONG at "he is there" |
| `bash AgentScripts/exe.sh build` then `bash AgentScripts/night-exe.sh` | host and guest as two exes: two nights, compared 12 times (phase, clock, money, rooms, doors, opened places, bodies, every loose thing), and each frees the other from the bed |
| `bash Drafts/Round11/tests/check.sh castle net night loot rooms-a demon gerald hunter` | compiles the tests outside Unity; works in %TEMP%/round11/tests |

Every step is a line `OK` or `WRONG` with what was seen. A console error during a step makes it WRONG. After a WRONG step the next one is tried; where he had to be elsewhere he is put there.
Everything ends by itself within ten minutes, so start it in the background. Exit code 0 only when all is right. `night-loop.sh` leaves its lines in `Temp/Shots/night_loop.txt`, also when Unity cuts it off.
Pictures: `Temp/Shots/night_*`, `night_all_*`, `night_hunter_*`, `nightexe_host_*`, `nightexe_guest_*`.

## What is real, and what is not
Real: he walks with `Player.Move` through the real doors, and clicks only what the game itself aims at (`Player.aimed`, private, only read), with the same `Use` as the key.
Not real:
- No keyboard. Choosing a slot asks the question of the keys 1 to 3 (`Post.Ask`, private). The ropes get one press that is not let go, which is what holding does.
- The hunter is switched off (`Hunter.Now.enabled = false`), except in `hunter`. "Caught" then calls `Bags.DropAll` and `Night.Tie`, as he does.
- Is there nothing large in an open room, then the trial lays a bust; has he no 5 coins, then he gets them. The line says so.
- `hunter` and `rooms` ask for the key without searching. `hunter` lays a doll to see it fall.
- CONTINUE is clicked with `Menu.Use` (private), as ExeTour does.
- Your own kept night is put aside and given back, also after a trial that was broken off (at the next one).

## Not tried by these tests
Putting down (G), torch, horn, broom, goggles, the three locks and the front door; hiding; the end of the clock; voice; three or four players. A second guest exe on this computer pushes the first out (net/NEEDS.md); the editor can be the second guest.
The frame rate in the editor is lower than in the exe, and never above the vsync that "begin" names.
