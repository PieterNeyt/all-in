# seamless: needs
## To put in
1. `seamless` last in parts2.txt: after caught, finale and, when it is there, turn. 23 blocks, 5 new files. Only code: no scene, model or sound again.
2. Not wanted? Block 7 (end) and block 2 (menu) can each be left out alone. Block 3 to 6 belong together.

## Names
`NightEyes.Now.Hold(0..1)` lids for this frame, `Blink()`, `WakeUp()`, `WatchTheDoor()`; `NightEyes.HasHim`: he is drawn by these eyes and the hunter keeps off. `StareRules.Black` still exists.

## Safe
- Everything is only the view on one computer. Bodies, rooms, rules and messages know nothing of it, so nobody waits for anybody and nothing new goes over the network.
- The keyboard is taken twice: waking (4.2 s) and he over you when the night is over (1.25 s). `NightEyes.Update` gives it back 0.5 s after that, also when something else in it fails. Both end at once when the phase changes.
- No keyhole waits longer than PictureCover or EyesCover did: Passage itself is unchanged.
- `turn`: while it has `DemonLook.enabled` off, no lids and no view from here.

## Trials
- TryNightLoop, NightTour, NightFour, NightLook, NightCost, NightHitch wait for the keyboard already. After a catch they allow 1.5 s; that is why he hangs over you for only 1.25 s when the night is over.
- "menu" in TryNightLoop is shot 1 s after the change: the keyhole is through after 1.5 s, but IsUnderWay ends before that. Wait 2 s for a clean picture.
- The pictures "scare 19" and "caught" now have lids in them.

## CHOICES
- Waking comes at every start and with CONTINUE, never between two nights: there you go on without a break.
- At the end he stands in the front door and looks at you. `Dim` in EndPage is how dark it gets behind the sheet.

## NOT proven
- Nothing ran in Unity. It compiles, with and without turn.
- Drawn outside Unity (Pictures): the keyhole and lids over two old pictures, the bed at four moments of waking, and him leaning over a bed of plain boxes. Not drawn: him in the real bed with its curtains, the lamps in the drag, the change of light after a night. In lean.png the short body (the host before he changes) stands partly in the side of the bed; from the pillow you do not see that, but a friend in the room never sees him at all.
- How long the load takes and how it feels; two or four computers; frame time; sounds.
- The view at the end (9.5 m inside the front door, 1.45 m high) was never drawn. In HallPlaces nothing is put by a fixed place on the floor in between; what is put there in another way was not checked.
- Whether the way from the end of the gate 5 m on to the castle door is free in the menu.
