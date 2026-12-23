# In this order

After guest and stuck; the blocks of all three fit together and compile together.

```
cp -r Drafts/Round9/polish/Assets/. Assets/
cp Drafts/Round9/polish/AgentScripts/TryLate.cs AgentScripts/TryLate.cs
node AgentScripts/fixes.js Drafts/Round9/polish/FIXES.md
node AgentScripts/fixes.js Drafts/Round9/polish/FIXES.md really
bash AgentScripts/go.sh
unity command --project-path . script eval --timeout 590 'return MixerSetup.Refresh();' </dev/null
unity command --project-path . script eval --timeout 590 'return RoomMaker.Make("Dining hall", true);' </dev/null
unity command --project-path . script eval --timeout 590 'return CastleSetup.Build();' </dev/null
unity command --project-path . script eval --timeout 590 'DinnerSetup.Build(); return "ok dinner";' </dev/null
```

Both players need the same build: `DinnerState` and `CatchState` have new fields. Refresh imports the sounds of `LateCatch.Sounds` and `DinnerNight.Sounds` again, once.

# Measure first

The 221 ms was measured while TryLate saved pictures, and those frames counted. So run it without pictures, before and after:

- `TryLate.Run` with `"open", 3, true`: the six longest frames, with what he did then. The aim is below 50 ms.
- `TryLate.Run` with `"cubicle"`: pictures of the door. Again with `"cubicle", 5, true` for the times.
- `TryDinner.Run`, up to the fifth place.

TryLate of this folder needs TornDoor. For a measurement of before, take the three blocks of LateCatch about `Prepare`, `Burst` and `Rehearse` out again.

# To look at

- Start of the castle: nothing of the host, the candle or its light may show while the picture opens.
- Cubicle: his shoes below the door while he stands still, the speed at which it shuts (`Shuts`), and the leaf that swings past him when he tears it open.
- Chandelier: `Lit` (glow 0.9) may be too bright or too weak; whether the plates touch the arms of the candles; whether the soot covers both sides.
- Lit sign on the back of a chair: flat on the leaning wood, not in it and not loose from it.
- Large cards: not through the plates, the open lids or the place candles.
- Fifth place: whoever stares at the head of the table for 9 s gets the lights out for 1.2 s, no black picture.

# To run the checks again

`bash Drafts/Round9/polish/Check/check.sh` compiles on a copy, `bash Drafts/Round9/polish/Check/cubicle.sh` tries the hiding place and the ways to its door in boxes.
