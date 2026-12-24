# finale: needs
## To put in
`finale` last in parts.txt, after review2 and caught: `GreatDoor.cs` is a whole file (review2 is in it). New: `LastOut.cs`, `EndPage.cs`. Only code: no scene, model or sound has to be made again.

## How the end goes now
1. Fuse lit (still 5 s): the clock runs out with it on every computer, so strokes, dying lamps and his change all follow by themselves. He walks to the door at once, also in the first 45 s of a night.
2. Bang: time is up. He comes into the hall by the door he would take, unless somebody is in the room with him. A scream after 1.1 s, moonlight through the hole, and "Midnight. The front door is open." for whoever is elsewhere.
3. Past the doorway he does not come. Alone: over. Together: whoever is out waits up to 60 s for who still walks about, 15 s when only tied friends are left, and can go back in.
4. Dark, then a sheet: who got out, how often each was caught, nights, coins from Gerald. AGAIN or MAIN MENU. The kept game is gone then.
5. AGAIN alone: a new castle. With friends: back to the gate, still connected, and the host starts. A guest only has MAIN MENU; when the host takes that, everybody goes.

## What was wrong
- Lit in the first 45 s nothing came, and otherwise he only came to listen.
- The host walking out ended it for everybody, also for a friend one step behind him. A guest who got out sat in the menu alone.
- The finished game stayed under CONTINUE, with the front door open.
- With the door kept open, the next night was a walk of 15 m without danger. Now every such night is midnight after 1 s.
- Loading Night from Night with friends hangs: Passage sees no difference. That is why AGAIN goes by the gate.

## Names for others
`GreatDoor.IsBlown`, `GreatDoor.IsEnd`, `GreatDoor.Now.State` (Left, IsOpen, Ends, IsOver, Out, There, Caught, Coins), `IsOut(body)`, `Again()`, `Home()`. A trial that waited for the menu after walking out now has to call `Home()` once `IsEnd`.

## CHOICES
- A failed escape keeps the door open and brings no more loot: from then on only running is left.
- He is not made weaker. Saving a tied friend after the bang takes a horn; without one it fails, see the numbers. Untying first, before the fuse, is the clever way.
- Coins and catches are counted from now on; an older kept game starts them at 0.
- Nothing before the bang says that this is the end [TEAM].

## Proven
- `Check/sim.sh <name of a check.sh run>`: the rules of LastOut (9 cases), and the last minute with the real HunterRules and rooms. The runner is simple: he stands still until the bang and then runs straight.


| 400 times each | gets out |
|---|---|
| alone, 2.5 / 5 / 8 m from the door while it burns | 83 / 75 / 66% |
| alone, a night later from the bedroom | 93% (he comes within 3.5 m; the game gives 1 s more) |
| two, untied before it is lit | both 79% |
| two, one goes back after the bang, no horn | both 0% |
| the same with a horn | both 100%, 12 s after the bang |
| four, one goes back without a horn, two wait in the hall | all 0%, 68% of the people |

## NOT proven
- Nothing ran in Unity or on two computers: the way back to the gate, the sheet, the moonlight (14, 13 m) and the loudness are only read and compiled.
- The rooms of the simulation (hunter/Check/night.txt) are older than those of now.
