# Seen: how the four look on another screen

Order: after everything in `parts.txt`. Copy `Assets/`, then `FIXES.md`. Nothing to build again or to place in a scene.
Network: one extra bool (`Works`) in `BodyState`, in bytes that were empty padding.

## What was wrong and is changed (Pictures/before, Pictures/after)
- Things were held at eye height on stiff arms, in front of the face; looking down put them in the chest. Now at chest or belly, from the shoulder. The own view stays as it was.
- Large things hung away from the hands when crouched. Now nearer and lower.
- Goggles stayed in the hand. Now on the head.
- Hiding: belly, arm and jar stuck out of the cupboard; below a bench the head and the jar did. Now he stands against the back with empty hands, and curls up below a bench.
- Tied up: stared at the ceiling, did not move, floated when caught while crouched. Now the head follows where he looks and he wriggles when he pushes the movement keys.
- Untying: the friend stood with hanging hands. Now he bends and tugs with both hands.
- Dragged: the head looks around. Talking: the head nods with the loudness of the voice.
- Down the stairs the shoes went through the steps. Share of the time deeper than 4 cm, before and after: big one 70 and 6%, nerd 65 and 13%, tourist 86 and 21%, gym bro 46 and 4%.

## CHOICES
- Waving and pointing do not exist in the night; not added. It would need a key.
- A lit torch in the pocket still shines from the hip, also through a cupboard.

## Not good yet
- Going down, a shoe of the nerd and the gym bro still goes up to 0.22 m into a step for a moment. Going up is not changed (4 to 18% of the time).
- With the clock the hands of the big one, nerd and tourist are close to the face.

## Not proven
- Drawn outside Unity with the real Gait, Grips and Embrace, but the calls of Bags, Hunter, TiedPoses and Voice are copied in `Check/Way1.cs`. Not run in Unity and not with two computers.
- The light of the torch and the nodding with a real microphone are not checked.
- `NightTour.cs` line 309 checks that the other one holds his thing in his hand: it will complain if he hides at that moment.
