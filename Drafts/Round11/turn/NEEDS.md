# The change: how to put it in

1. `crack` first (or together): `Mixer` throws on a sound that does not exist, and `NightTurn` asks for all 15 at the start. The names are in `SOUNDS.md`; the names in `crack/TurnSound.cs` are the same.
2. `node AgentScripts/fixes.js` with `turn/FIXES.md` (57 blocks), in the order of `parts3.txt`: it needs `events` and `gore` before it, and fits with `seamless` and `warm` after it. New files: `DemonBones.cs`, `DemonTurn.cs`, `NightTurn.cs`.
3. Make again: the demon (`Demon.Build()`, new parts and the dark place are in his prefab), the sounds of `crack`, and the night scene, because its Mixer holds the list of sounds and it holds the demon.
4. `seamless` comes after this, so only there: `NightEyes.cs`, `(sinceHeld, fear) = (0f, Night.Now.Danger);` becomes `Night.Now.Looks`, otherwise he leans over the bed as more of a demon than he was a moment before.
5. The trials: `NightHands.Frame` waits as long as the film plays and `NightHands.Clock` stands still with it. `NightTour`, `NightFour`, `TryNightLoop` and `TryNightTools` do everything through it, so the last two need no change (neither sets the clock to the end).

## For the trailer
`var film = new DemonTurn(look);` then for every picture `film.Show(seconds)` (0 to 8.1) and take `film.Eye`, `film.Turn`, `film.View` for the camera; `film.Leave()` at the end. Turn `look.enabled` off first and put him on a place of his own. Any time in any order, nothing depends on the frame before. `DemonTurn.Sounds` has the sounds with their times. Black background for the camera.

## Choices
- The host counts (`NightState.Turning`); the clock, the hunter, the fuse and everybody stand still. Nobody is moved, only the view goes away and comes back.
- If he is dragging somebody when time runs out, he first brings him to bed; the film comes the moment he lets go. If that ends the night, there is no film that night.
- Somebody who is still in the black of the scare at that moment, who waits in the bedroom, or who joins during it, does not see it and waits.
- Front door blown out or the fuse burning: no film.
- Skipping: SPACE (pad: south) 0.6 s. With others you are back in your own view, standing still, until theirs is over; alone it is over at once.
- Whoever loads a saved game that already had it gets the short one.
- Fewer jump scares: 7.6 to the end is black and the scream is a growl. Less gore: no blood, no slit in the breast; the ribs stay.

## Not proven
- Nothing of this ran in Unity. The pictures come from a drawing tool outside it, with its own light. In Unity the room may be lighter or darker.
- Two computers, joining halfway, menu open at that moment: only thought through.
- Time per frame: he is about 64,000 triangles in the film, of which the dark place about 21,000.
- How loud it is, and how voices of friends sound during it.

## His look before time is up
- `Night.Looks` is what `Hunter` gives to `Become`: at most 0.6 until time is up, then 1. If he has somebody at that moment it stays 0.6 until his film. Dynamite: no film, so at once 1. `Danger` (rules, speed, sounds of the night, dread) is unchanged.
- Blood goes on by danger up to 0.6, and by catches as before; the scare still tears him to the full demon. Drops on the floor began at 0.8 and now at 0.5, otherwise there would be none before time is up.
- Running on hands and feet begins at 0.93, so that is now only seen after time is up.

## Whatever goes wrong
- An error in the film: caught in `NightTurn.LateUpdate`, written in the console, and in the same frame view, papers and hunter are back; the control follows when the time of the film is over.
- The host counts in `Night.Decide`, before everything else, and not in the film: an error in his film does not stop the count.
- The word of the host does not come: every computer counts itself, and after 12 s the control comes back anyway. On the host the night then goes on too.
- Somebody leaves: nothing waits for a person, only for the seconds. The host leaves: the menu, as always; the papers that were hidden come back in `OnDestroy`.
- Menu open: with others the time goes on, and the control comes back when the menu shuts. Alone the menu stops the whole game, so the film too, and it goes on afterwards.
