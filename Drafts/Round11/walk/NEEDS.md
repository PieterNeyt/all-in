# walk: what it needs

1. FIXES.md fits the present Assets (24-12, 15:55): Gait.cs, Walker.cs (one field), Night/Embrace.cs (one word), Editor/Trailer/TrailerActor.cs (the loot rocks with the feet). No new files. No scene, prefab, model or network change.
2. Put this in before walk3: its point 1 (your own feet get the even rhythm too) is already in here. So the view on your own feet changes; arms and body from inside stay.
3. Film 01, 07, 18 and 19 again. In these shots the clips were already used for the body (load is 0 in plan.json, filmed 15:19 to 15:21): the wooden look came from the legs and the weight.
4. Look in play at turning fast on the spot: the legs still cross there (as they did), and at stopping from a run: a foot slides up to 15 cm (as it did). The hand of the big one at the bust still turns open and shut with the steps, less than before; that comes from Grips.cs.

Measuring again, with TEMP on a folder of your own: `FIX=0|1 bash Check/draw.sh Pictures feet | motion | joints walks | trailer | strips walks`. Compiling: `bash Check/compile.sh`. FIXES.md is written by make.mjs.
