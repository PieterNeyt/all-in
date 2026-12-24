# look-hall: needs

## In this order
1. Add `look-hall` at the end of parts.txt and merge. It was made against Merged as it is now.
2. Make again: `Interior.FurnitureGame` (candle clusters, banners, new: Half banner, Stair candles), `Interior.Shell` (hall and dining portal; also makes the film ones), `Bedroom.Things()` (new: Bricked door), `GeraldSetup.Models()` (price tags).
3. `RoomMaker.Make("Bedroom", true)`, `await HallScene.Build()` (there are two lamps more in the bake), `NightSetup.Build()`. Or all of 2 and 3: `bash AgentScripts/night.sh all`.
4. `bash AgentScripts/night-look.sh`: hall, bedroom and shop.

## Changes
Hall
1. Candles along both railings, up to the landing. They burn on in the last minute.
2. Two lamps without shadow ("Stair light") outside the railings: the steps and the black wall below them. Midnight does not put them out.
3. The orange window above the front door is night now, in small panes.
4. The dining door glows less than half as much.
5. Candles and their light on the stone in the niches beside the stairs.
6. Banners hang on chains, and two of them are torn in half.
7. The candles on the floor are yellow and dirty instead of white; the two lamps beside the front door are weaker.

Bedroom
1. Both side doors are bricked up, so only the door to the hall looks like a way out. Placed in NightSetup: the old Castle scene keeps its doors.
2. A trail of two heels from the bed to the door of the hall, with scratches.
3. Four burning candles on the sills on both sides of Gerald.
4. The white cloth on the chair in front of him is dark.
5. Prices are pale and can be read.
6. Four different blankets in the portraits, and the third sleeper is awake.

## CHOICES
- "Stair light" are two lamps more, not a shift only: no shadow, range 6. If the hall gets too slow, take these out first; the candles stay.
- The film: chains, windows, niches and the weaker door also reach the film models when they are made again. The candles on the stairs, the half banners and the two lamps do not.
- "Bricked door" has no solid of its own: the shut leaf behind it stops the player, so one can stand up to 10 cm in the bricks.

## techniques.md
Used: 1 (few sides, no hidden parts), 4 (one mesh per model), 5 (emission instead of lamps, no shadow lamps), 13 (awake portrait, trail), 16 (light and lines to the way out). Left out: 6, no new shader.

## WANTS
- "Nothing but stone behind it." fits the bricks and can stay.

## NOT proven
- Nothing ran in Unity. Drawn with `Check/run.sh`, without the bake, bloom and fog of the game.
- Frame time of the two lamps and the draw calls of the new models are not measured.
- Whether players really go to the stairs sooner. In the front view the candles are small.
- Whether the bricks get in the way of the prompt on the door.
