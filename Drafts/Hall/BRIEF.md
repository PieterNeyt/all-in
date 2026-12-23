# The entrance hall: shared brief

Game: "All In", a multiplayer psychological horror escape game in a giant castle, Unity 6000.7, URP, Input System. The opening film ends with the front doors shutting behind four friends. Then the player gets control inside, in a hall that is far larger than the castle outside.
Mood and layout: look at `Drafts/Hall/reference.png` (mood only, make our own design; no logos, no copy of details). Dark mahogany panels, brass, green-black marble, a grand staircase in the middle, a gallery all around, warm small pools of light in a lot of darkness.

## Rules
- Write ONLY the files named in your task, all in `C:/Users/neytp/UnityProjects/Hotel/Drafts/Hall/`. Never touch `Assets/`, never run anything in the Unity editor except this compile check, one file at a time:
  `cd /c/Users/neytp/UnityProjects/Hotel && unity command --project-path . script run --file Drafts/Hall/X.cs --dry-run`
  If it says the editor is busy or compiling, wait 10 seconds and try again. The lead does all integration, scenes and renders.
- No new packages. No git. No deleting. No network services.
- Style: simple C#, no namespaces, 4 spaces, descriptive names, few comments (one short line saying why). No fallbacks, no options nobody asked for, no speculative code. Look at `Assets/Editor/Models/Furniture.cs`, `Castle.cs`, `Assets/Scripts/Walker.cs` for the house style. Private static fields and fields in PascalCase, locals in camelCase.
- Models: only with `Sculpt`, `Volume`, `Model`, `Paint` in `Assets/Editor/Models` (read them first). Flat colours in the vertices, one material, slightly chunky and stylised like the rest. No textures, no primitives, no ProBuilder. `var model = new Model("Name"); model.Part("Part", parentOrNull, place, sculpt); return model.Save();` gives a prefab.
- Two surfaces may never lie in the same plane on top of each other (they flicker): at least 1 cm apart, or not overlapping.
- Game text in English. No AI voices.
- Read the chapters of `techniques.md` that belong to your part.

## Fixed measures (metres; hall space: origin on the floor in the middle of the front door, +z into the hall, +x right when you walk in, y up)
- Walls, seen from above: (-13,0) (-13,19) (-8,27) (8,27) (13,19) (13,0). Ceiling at y 14.
- Front doorway: x -2.2..2.2, y 0..4, z 0. Two door leaves as separate parts "Door L" and "Door R", joints at (-2.2,0,0) and (2.2,0,0), shut.
- Grand staircase: 24 steps, first riser at z 12.5, last tread ends at z 22, up to y 5.4. Half width 4.2 at the bottom, narrowing in a curve to 2.6 at the top. Brass and iron railings that sweep outwards at the bottom, ending in heavy posts.
- Landing: y 5.4, z 22..27, x -8..8. Gallery at y 5.4 along the side walls and the slanted corners, 2.6 deep, from z 1 to the landing, with railing. Open under the gallery and under the landing beside the stairs.
- Columns at (+-10.4, 4), (+-10.4, 11.5), (+-10.4, 18.5): carry the gallery, go on to the ceiling.
- Closed double doors to later rooms: at x -13 and x 13, z 8, floor level; and in the back wall z 27 on the landing at x -5.5 and x 5.5, floor y 5.4. 1.8 wide, 2.9 high.
- Tall narrow lit windows (amber glass) in the back wall above the landing at x -2.6 and 2.6, y 7..12.
- Floor: warm parquet, with a round marble inlay (dark green ring, geometric wood pattern inside), middle (0,9), radius 7. Everything of the floor at y 0 or a few millimetres layered with the 1 cm rule.
- People are 1.2 to 1.9 tall. Eyes at 1.65.

## Names of the prefabs and scripts (others rely on them)
- Shell: prefab `Hall`, class `Hall` with `public static GameObject Build()`, parts: Floor, Walls, Ceiling, Stairs, Railings, Gallery, Columns, Windows, Door L, Door R, Room doors.
- Furniture (class `HallFurniture`, one public static GameObject method each; origin on the floor, front looks along +z): `Armchair`, `Sofa`, `Side table`, `Floor lamp`, `Grandfather clock`, `Cabinet`, `Vase`, `Reception desk`, `Desk bell`, `Key board` (origin on the wall), `Wall lamp` (origin on the wall), `Portrait 1`..`Portrait 4` (origin on the wall, each with a joint "Eyes" whose local x/y movement of +-0.012 moves the pupils), `Chandelier` (origin at the hanging point in the ceiling, hangs down 5 m).
- Runtime scripts: `Player` (first person), `Intro` (plays the film, then loads the hall), `Unease` (small psychological things), `Steps` belongs to Player.
- Sounds in `Assets/Sounds`: `Hall air.wav` (loop, 60 s), `Hall clock.wav` (one tick and one tock, 2 s loop), `Hall door.wav` (heavy doors shut, heard from inside), `Step wood 1..4.wav`, `Step stone 1..4.wav`, `Creak 1..3.wav`, `Bell.wav` (desk bell).
- Scenes: `Assets/Scenes/Start.unity` (Intro) and `Assets/Scenes/Hall.unity`.

## Report
At most 15 lines: files, public names, what you checked, what you are not sure about. No praise, no plans.

## Change of direction (23 December, from the user; wins over everything above)
Less like the hotel photo. The outside of our own castle must flow into the inside, and the hall must look old, neglected and eerie, with cobwebs.
- Look at `outside1.png`, `outside2.png` (our castle) and `now.png` (the hall as it is now: too neat, too red-brown, too much a posh hotel).
- Same materials as outside, straight from `Castle` (public now): `Castle.Stone`, `Pale`, `Dark` (masonry), `Roof`, `Wood`, `Iron`, `Light`, `Unlit`, `Gold`; `Castle.Cloth` for the red carpet; `Castle.Window(...)` for pointed windows. Masonry needs large plain faces: the shader draws the stones by itself.
- Same shapes as outside: pointed arches, heavy tapering stone, loose blocks that stick out, crooked iron, everything slightly leaning and too tall.
- Neglected for a hundred years: wood is dark, dull and partly rotten away, gold is tarnished, colours are faded and dusty. Funny and chunky, but uneasy.
- All fixed measures, prefab names, part names, joints and public members stay exactly as they are; only looks change.
- Do not overdo it (user): it is a facade. An old-fashioned castle in decent shape, kept up for guests, not too much wood, with clear wear and tear on the second look. One flaw per view, not ten.
- The own idea of this hall: the castle eats its guests, noticed only on the second look. Tongue-like carpet, rib vault, teeth-like balusters, vertebra columns, the great clock as an eye, a giant stone roulette wheel with body parts in the floor. Less wood everywhere.

## Newest direction (wins over everything above)
Gambling and losing body parts are dropped from the game. The "castle eats its guests" idea (tongue, teeth, molars, ribs, vertebrae) is dropped too. The hall is simply OUR castle: the crooked fairy-tale stone castle of outside with its witch-hat roofs, continued inside; a huge clock as the heart (midnight is the theme); a bit withered, cobwebs, dust, yet just good enough that you would still stay the night.
- Objects may keep simple, chunky shapes and flat colours, but there must be enough detail: nothing round shows corners, and the rooms around them are rich.
