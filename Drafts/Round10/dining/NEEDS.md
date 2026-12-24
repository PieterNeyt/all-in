# The dining hall: how to put it in

## Order

1. Copy `Assets/` (new: `DinnerMate.cs`) and `AgentScripts/` (`TryDinner.cs`, `TryTwo.cs` as whole files, because `fixes.js` only does `Assets/`; if another part changes `TryTwo.cs` too, merge by hand).
2. `node AgentScripts/fixes.js Drafts/Round10/dining/FIXES.md really`, then compile.
3. `ScareModels.Make` when the model "Scare mount" is not there yet: it is now the chain above the chandelier.
4. `RoomMaker.Make("Dining hall", true)`: the boards of the chandelier no longer have their sign baked in.
5. `DinnerSetup.Build`: makes the cards and the sixteen signs, and builds `Dinner.unity` again. Not optional: `DinnerUse` lost a value, so the old scene has the wrong numbers.
6. Both players need this build: the state that goes over the line changed.

`bash Check/check.sh [evenings]` does the blocks on a copy, compiles, and plays the rules.

## What is different

- Everybody does everything with one key: look under a chair, lift, take, lay, wipe, push, pull. No lens cap, no beam, no board that only one can reach. The chandelier comes down 1.4 m and hangs in reach.
- One line: the card shows a guest, the chandelier shows that guest with a sign, the chair with that sign. The castle shows it once when the chandelier falls (one lid, one guest, one chair).
- Chairs, lids and chandelier are all open from the first second; nobody waits for the other.
- Other right chairs every evening (never the ones of the friends).
- A wrong card: the sign of that chair and the board of that guest beat together for 6 s, and the line on the screen says who does not belong where. The card goes home, everything found stays found. After the fourth mistake the candles burn again and what lies right stays.
- Without progress: a friend says something (12 s), plain words (25 s), it shivers and the tourist looks at it (40 s), the castle does that piece (65 s). It does not seat a guest for you, except one after a second time of four mistakes.
- Last lid: two push twice as fast; one holds the cord, the other takes the key. Alone it also works: the lid stays up 3, 6, then 12 s after letting go.
- Playing alone: the computer does the same kind of thing you did last, never begins, never seats a guest. After you felt the lid fall shut it holds the cord.

## For the other parts

- `reach`: a chair that was looked at has a refusal as its prompt (`Prompts.No("The chair with the moon")`). It is information; it should not glow as something to do. `IsHeld` is only true for the sideboard and the cord.
- `surface`: my blocks in `DiningHall.cs` are the names of the guests, `DrawGuest`, `DrawBoardSign` and the boards of the chandelier.
- Blueprint 12 is outdated.

## Look at by hand

- Chandelier: the fall and the swing beside the candlesticks (1.8 m against about 1.72 m), and whether the lower boards are in the way of the view over the table.
- The two lights after a wrong card: bright enough, and not too bright on the chair?
- Pushing the sideboard while somebody stands in its way.
- The ways of the computer partner around the table and between the chairs.
- Card pictures and names in the hand; the pictures are small (2 cm).

## Not proven

- Nothing ran in Unity: no play, no network, no frame rate. Compiled on a copy, rules played outside Unity, chandelier boards and cards drawn outside Unity.
- The times come from a simulation in which thinking and walking are guesses, and the computer partner is imitated (`DinnerMate` itself was only compiled).
