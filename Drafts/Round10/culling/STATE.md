# Culling: where it stands (24-12)
Goal: 120 fps on an Intel Arc 140T. This part: never draw what nobody sees. Rules: ../BRIEF.md. Nothing of this is in Assets yet; nothing ran in Unity.

## Finished (compiles with `triangles` on a copy of the live game: 0 errors, FIXES.md 24 fit, 0 miss)
- With `triangles surface partner small` first my blocks fit too, but that copy has 4 errors, those shown in NoteMate.cs (Partner.Ducks) and PartnerMind.cs: `partner` and `notes`, not this folder.
- `Assets/Scripts/Doorways.cs`: the sums (what a doorway shows, which shadow can fall into view).
- `Assets/Scripts/Drawn.cs`: switches parts off just before the picture is made; `Warm` draws every room once behind the Passage cover.
- `FIXES.md`: Room, Moving, Fixed, Passage, Flicker, RoomLight, Door, PerfTour, Model and Sculpt (parts over 8 m fall into loose pieces), HallPlaces, EscapeSetup, and the three scene makers.
- `NEEDS.md`: order, what to measure, what to look at, what was not done and why.

## Not finished: the check that nothing in view is missing
- Shadows (`Check/Sight/Dark.cs`): done, 0 missing in all 20 rooms of Castle, Hall and Dinner. Things on per lamp: about a third to a half of those in reach.
- Doorways (`Check/Sight/Through.cs`): NOT at 0. Last run was cut off by its 580 s limit: Castle complete, Hall only from three rooms, Dinner not at all.
  - Castle: 0 to 524 wrong rays of 1.2 to 4.5 M per room. The printed ones cross the wall beside the hole, from places against or behind a wall (such as Shrinking corridor -2.17, 0.59, -7.40), so probably places where nobody can stand. That is inference, not proven.
  - Hall: 647 from the hall, 476 from the entrance, 12,816 from the bedroom of the friends. The last one is NOT explained. Do not put the culling in before it is.

## Next steps
1. Explain the 12,816: run Through.cs for the scene Hall only (comment out the Castle loop in Main), read the lines "crosses at". Inside the hole (x within 1.55, y -0.3 to 3.85) is a mistake in Doorways or in the room order; outside it is a place or wall of the check.
2. Then Dinner, and leave out places nobody can reach (better: the solid boxes of the rooms instead of the models).
3. `triangles` must be in Assets first (Slim.cs was not there yet; `shadows` was partly or wholly in: LampShadows.cs is). Then follow NEEDS.md and measure `unseen parts drawn too`.

## Numbers
- Room behind an open door (Castle): 134 to 162 parts, after Unity's own culling 105 to 125, with the doorway 54 to 83. Triangles about 600k to 400k (full meshes).
- Pieces of 8 m, scenes of 0.5.0, triangles in view: Hall 601k to 428k, Dining hall 288k to 214k, Portrait gallery 207k to 153k, Bedroom 256k to 219k.
- Shadow maps, triangles: Hall 1067k, in pieces 781k, only shadows in view 419k; Dining hall 302k, 230k, 106k. Unity may already leave part of this out: measure.
- The game waits for the graphics chip (Hall 32 ms, render thread 1.8 ms), so fewer draw calls alone gain little.

## Tried and dropped
- Baked occlusion, GPU Resident Drawer, off by size, merging small parts: reasons and numbers in NEEDS.md.
- A doorway of 1.4 x 3.45: rays slipped past the frame. Now the whole hole of the wall, 1.55 x 3.85.

## How to run
- `bash Check/check.sh triangles` compiles a copy (leave `triangles` out once it is in Assets; add `shadows` if it is not).
- `node Check/read.mjs <project>/Assets/Scenes/Hall.unity <out>/Hall` for Castle, Hall and Dinner, then `bash Check/sight.sh Dark.cs <out>` or `Through.cs`. All of Through takes over 10 minutes and all processor cores: run it in the background, without a time limit.
