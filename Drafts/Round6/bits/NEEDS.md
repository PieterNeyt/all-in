# Bits of the friends

## Copy
- Changed: `Assets/Scripts/NpcMind.cs`, `NpcBody.cs`, `NpcCast.cs`, `NpcTalk.cs`, `NpcWorld.cs`. Made from Assets including `Perform(spot, act, seconds)`. If one of them changed in Assets since, merge it, do not copy over it.
- New: `Assets/Scripts/NpcBits.cs` (choice), `NpcPose.cs` (poses), `NpcProp.cs` (things they pick up), `Assets/Editor/BitsSetup.cs`.

## Run
1. In `HallScene.Build`, right after the line `net.Cast = NpcSetup.AddCast(...)`: `BitsSetup.Add();` (it needs the cast, so not next to `BookSetup.Add()`).
2. For the hall as it is now: open the Hall scene, menu `Hotel/Parts/Things of the friends`, save the scene. Without this only Curl does not happen, and Stamp goes without a stamp.
3. Everybody needs the same build: the number of an act goes over the network. No new message, no traffic per frame.

## For the story
`NpcCast.Do(Speaker.Bro, NpcAct.Squats)` on the host: true when it starts (they may first walk a few metres), false when it cannot be done there. For a bit of two it does not matter who is asked.
- What is said does not break off an asked bit. Another order (`GoInto`, `Follow`, `SitOn`, `Perform`) does, and so does fear.
- `Perform(spot, act, seconds)` also takes the new acts of one person. Those with a thing (Curl, Pat, Stamp) are better asked with `Do`, which finds the thing.

| NpcAct | who | what | seconds | needs |
|---|---|---|---|---|
| Squats | bro | squats, also while somebody talks | 9 | |
| Stretch | bro | slow stretch at the wrong moment | 6.8 | |
| Mirror | bro | three poses | 7.4 | mirror or portrait, not when asked |
| Lift | bro | cannot lift it, dusts his hands, proud | 7.6 | something heavy, not when asked |
| Curl | bro | candlestick or case as a dumbbell | 9.3 | one of the things of step 2 |
| TooClose | bro | stands in somebody's face and nods | 5.8 | somebody; asked, also the host |
| Pat | bro | firm approving pats on wood | 4.4 | table or desk |
| Photo | tourist | photographs floor, ceiling or bare wall | 3 | |
| CloseUp | tourist | squats down for two photos of nothing | 5 | |
| Copy | tourist | copies him, worn out after two | 8.3 | bro who squats or poses, not when asked |
| Knight | tourist | same pose as the armour beside her | 8 | armour, not when asked |
| Stamp | tourist | stamps far too often | 8.2 | desk, and no host within 2.2 m of the spot |
| Spot | both | she guards his back during squats | 8.4 | each other |
| HighFive | both | both miss, both pretend | 4.6 | each other |
| StandStill | both | contest, he loses | 9.4 | each other |

Sideways goes by itself: the bro through a doorway, at most once in 40 s. Do not ask for it.

By themselves: a bit every 7 to 15 s, not the same twice in a row. Broken off when a player talks to them, when their name falls ("Pip", "Barnaby"), when they speak, at a bang, and when the others leave. None at dinner, in scares or while the story holds its breath. Whoever the story has put somewhere only does bits on the spot.

## Checked outside the Editor
- `bash Check/check.sh`: the whole game compiles.
- `bash Sim/Mind/run.sh 60`: three hours of play. One line can say BAD: "every bit is seen in an hour" depends on chance for the rare ones.
- `bash Sim/run.sh <folder>`: draws every bit.

## Look at in the game
- Whether the things of step 2 stand well: candlestick (11.7, 2.4) and case (3.6, 1.05) in the hall, case at the wardrobe of the friends, stamp on the desk. The setup has not run yet.
- They have no collider: players and friends can walk through them.
- Pip at the real desk, whether her hand reaches the stamp.
- "Spoken to" listens to the microphone of a player within 4 m who looks at them; the threshold 0.35 in `NpcCast.IsSpokenTo` is a guess.
