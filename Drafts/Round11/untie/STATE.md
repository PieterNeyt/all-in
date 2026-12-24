# Untie: ready

After everything in `parts3.txt` and `repair1`: `Assets/`, then `FIXES.md` (13 blocks). Compiled with all of that: 0 errors. Not run in the game.
Make again: the models "Night ropes 0" to "3" of `BedroomNight`. Without them nothing breaks, but the hands pull in the air as before.

- Whoever unties bends over the bed to a knot, or kneels on the bed when it is too far in. `TiedPoses` does it for the others only; own view, rules and network stay the same.
- Every friend has five knots: beside the belly and the shins, and one past the feet. The helper takes the nearest one with room, so not on the side of a neighbour who is tied too. Past the feet there is always room.
- Freed halfway: he comes up again in 0.4 s. Leaves halfway: begins again when he is back. No joints in the model: the friend is skipped.

Measured on 16 moments with one tied (`Pictures/untie.png`) and 12 with two or three side by side (`Pictures/two.png`): helper in anybody who is tied at most 1.5 cm, only hands.

Not proven or not nice:
- Only the visible body goes onto the bed, up to about 2 m from where the player stands, and over a neighbour if one is in between.
- At the knot past the feet of the long ones the hips of the helper are at or just over the edge of the bed.
- Two helpers at the same friend can take the same knot.
- `TiedPoses.LooksAtRopes` is compiled and read, not tried.
- Draw again: `BASE=<copy of the game with all of parts3.txt> bash Check/draw.sh <folder> untie` or `two`.
