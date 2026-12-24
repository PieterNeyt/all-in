# Three ideas for the store picture (24-12-2026)
Drawn outside Unity from our own rooms, people, loot and lamps in `Night.unity`, with the stage of the trailer. Rough: one colour a triangle, no shadows, no textures. All six together: `keyart/Pictures/sheet.png`.

Steam wants, larger than these: main 1232x706 (616x353 is half of it), header 920x430, small 462x174, vertical 748x896 ([store](https://partner.steamgames.com/doc/store/assets/standard)) and library 600x900 ([library](https://partner.steamgames.com/doc/store/assets/libraryassets)). Only the picture and the name, no other words, no scores, and fit for PG-13 ([rules](https://partner.steamgames.com/doc/store/assets/rules)).

## 1. The skeleton. Recommended.
![](<keyart/Pictures/skeleton 616x353.png>)
![](<keyart/Pictures/skeleton 600x900.png>)
Two friends run at you with a skeleton in their arms, he spreads his arms behind them. In one look: friends, loot, a joke, danger. The two yellow eyes stay visible when the picture is small.
To do for the real one: the runner needs a scared face, the eyes of the big one must look back, less brown and more difference between the red of him and the red of the wall (cold moonlight from the left).

## 2. The chair
![](<keyart/Pictures/chair 616x353.png>)
![](<keyart/Pictures/chair 600x900.png>)
The strong one hides behind the only golden chair in the room. It does not work. Clearest shape of the three and the funniest tall picture. It shows only one player, so it does not say co-op. His teeth and drool are the limit for PG-13: close the mouth a little.
To do: many more chairs behind them, a second friend who hides better.

## 3. The smile
![](<keyart/Pictures/smile 616x353.png>)
![](<keyart/Pictures/smile 600x900.png>)
The host greets you while his guests carry his furniture out behind his back. Best story and most own, but nothing in it says horror and the players are small. Good as the background of the page or the first picture of the trailer.
To do: the wall red on his side only, a shadow of him with horns.

## Make them again
`bash keyart/all.sh <folder for raw pictures>` with a path like `C:/...`; half a minute, never touches Unity. `draw.mjs` holds place, pose, light and camera of every idea, `title.mjs` puts the name on it. Another name, on raw pictures that exist: `NAME="Haul|Inn" node keyart/title.mjs <ffmpeg> <folder with raw> <folder for the result>`.
It reads `Drafts/Round11/trailer` and `Assets/Scenes/Night.unity`; when a room changes, the camera may need to move. The final picture should come out of Unity at 3840 wide with real shadows, same places and same camera.
