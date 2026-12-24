# lamps: needs

Put in after all of parts3.txt, repair1, untie, polish. Make again, in this order: `await HallScene.Build()`, then `NightSetup.Build()` (it works out the grid of the night hall from the new lamps). No models.
Compiled with check.sh. Nothing was run in Unity: all numbers below are calculated, except those of Temp/Shots/hall_cost.txt.

## The answer first
Half of the lamps per pixel is not possible within 10% of the light. The gain is about 6% fewer lamps worked out per pixel. If the 3.5 ms of all lamps goes down alike, that is 0.2 ms: too little to measure. The lamps are not what makes the hall slow.
Measured (hall_cost.txt): everything of the hall 12.6 ms; all lamps 3.5 (1.3 to 5.7); furniture 1.7; gallery 0.5; paintings 0.3; webs 0.15. About 6 ms is left over (a subtraction of noisy numbers) for walls, floor, stairs, ceiling and how their surface is drawn. That is the next thing to look at.

## Before and after
Calculated from 20 places in the hall at eye height, 25,920 pixels, with the falling off of URP, the grid of the night hall, and shadows of walls, floors and stairs as plain boxes. "Dark" is after the last stroke.

| | before | after |
|---|---|---|
| lamps in the hall | 35 + 2 "Way light" | 34 + 2 |
| lamps tried per pixel | 5.89 | 5.54 |
| lamps that reach the pixel | 5.27 | 5.03 |
| lamps worked out per pixel | 3.21 | 3.03 |
| same, below the landing | 5.55 | 4.88 |
| same, on the landing to the left | 5.61 | 4.79 |
| light, average | 0.927 | 0.927 |
| light in the dark, average | 0.099 | 0.099 |
| pixels within 10% / 20% of the old light | | 95.2% / 99.0% |
| the same in the dark | | 100% |

Largest change of a kind of surface: gallery floor -4%. The outermost 1% of pixels: 18% darker or 10% lighter. The bounced light was kept the same in this sum; the new grid will differ a little.

## What changed
- "Wall light" and "Lamp light" upstairs on the left (1.6 m apart) are one, named "Lamp light".
- Range shorter, a little stronger: Window light 9 to 8, Wall light upstairs 5.5 to 4.5, Wall light downstairs 5 to 4.5, Shelf light 4 to 3.5.
- Midnight: the list is made by name in HallScene, and no name that it looks for changed. It has one lamp less; the order over the twelve strokes is worked out from the length of the list.
- `Furnish` also lights the film of the opening: only when that is recorded again.

## Which lamp gives what
Average share of the light: chandelier 41%, cloak 6%, sofa lamp 4.6%, desk lamp 3.4%, windows 2.7 and 2.3%, fire 2.3%, great clock 1.5%, each moon 1.1%; the rest below 1.1% each. But nearly every small lamp is 60 to 97% of the light right beside itself, so none can simply go.
Tried and left out:
- One moon instead of two: 0.26 fewer worked out, but in the dark 18 to 24% of the pixels change more than 10%.
- One window light instead of two: 9% of the pixels change more than 10%, and it hangs in front of the clock.
- Way light shorter: up to 80% darker on the landing after midnight.
- Merging or shortening the small candles, lanterns and dining lights: lamps weaker than 3 cost 0.08 ms measured, so nothing to win.
- In Clay.shader, skipping a lamp that adds less than 1%: 3.21 to 3.00, with a chance of hard edges in shiny spots.

## A choice, not built
The moons off while the lamps burn, coming up as they die: 5.89 to 4.27 tried, 3.21 to 2.71 worked out, and two shadow pictures less. Price: 11% of the pixels change more than 10%, and a tenth of them lose half of their blue. That is the moonlight on the stairs, so measure first (HallCost.Pairs with the two "Moon" lamps) whether it is worth it.

## The other rooms
No waste of this kind found, nothing changed. Calculated in plain boxes: library 1.40 lamps worked out per point, dining hall 1.61, arched corridor 1.39, portrait gallery 0.98. "Bounced light" (library) and "Fill moon" (gallery) are already left out by RoomMaker. Bath house, chair room and crypt have 3 or 4 lamps, bedroom 6: read, not calculated.

## Settings of URP
Nothing found that is proven to be on, not needed and costing time.
- Needed: light layers (the demon), opaque copy (Water.shader; measured about 0 in Round10), depth (shade in corners, water).
- Off already: MSAA on all levels, moving reflection probes, and STP, which is set but never used (Round10). HDR is already the small format.
- On and used by nothing: light cookies, lens flares. No gain to expect: Clay.shader has no cookie variant.
- The directional "Night" light has no shadow, so cascades and the 2048 map do nothing here.
- To measure, not proven waste: shade in corners is at full size on level 1 too (same renderer as High). PerfTour has the row "occlusion half size".

## To measure next
1. `HallCost.Pairs` before and after this part, not single frames: the table is noisy ("every second lamp" cost more than "all lamps").
2. The surface itself: `Shader.SetGlobalFloat("_Plain", 1f)` against 0.5 of level 1, standing in the hall.
3. "occlusion half size" in the hall.
