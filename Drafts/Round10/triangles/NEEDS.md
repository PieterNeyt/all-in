# Triangles: what has to happen to put it in

## Order
1. Put this part LAST, after all parts of Round11: `node Drafts/Round11/merge.js castle net ... ../Round10/triangles` (it only needs a folder with FIXES.md and Assets). By hand: copy `Assets/`, then `node AgentScripts/fixes.js Drafts/Round10/triangles/FIXES.md really`. 19 blocks. The BathHouse block (no side on tiles that hardly stick out) now stands in `rooms-bath/FIXES.md`: keep it there, the bathhouse numbers below count on it.

   On 24-12 all of this already stood in `Assets/`, the same as here (compared file by file). Steps 2 and 3 are what I cannot see from here.
2. Compile, then make ALL models, rooms and scenes again. Without that nothing changes: the triangles are in the saved meshes.
3. Look at the hall, a bedroom, the bathhouse, the dining hall, a talking friend and the talking host. Then measure the frame time in the hall, before and after.

Static batching must stay off (it is, `m_BuildTargetBatching` is empty): as far as I know it throws the levels of a mesh away.

## What it does
- `Slim.cs`: every model loses the corners nobody would miss, and gets up to 8 levels of its own. A level is taken when its error is about one pixel.
- Faces get twice the usual number of triangles (`FaceWorth` in Model.cs).
- Cobwebs have fewer, flat threads; stones have one slope per edge.
- `CheapShadows` uses `Slim.ShadowLevel` (level 4) and no longer the last level, which is now too rough for a shadow.

## Numbers (triangles, counted outside Unity on the scenes as saved on 24-12, 11:19, so without the new parts of Round11)
| | full detail | lowest level |
|---|---|---|
| Hall scene | 4776k -> 1632k | 1011k -> 106k |
| Castle scene | 7966k -> 3463k | 1692k -> 258k |
| Dinner scene | 3826k -> 1609k | 778k -> 121k |

From the middle of a room, looking in all directions, nothing hidden by walls. "Shadow" is one side of one lamp, at most.
| | drawn | shadow |
|---|---|---|
| Great hall | 2233k -> 445k | 419k -> 194k |
| Bedroom | 625k -> 190k | 111k -> 61k |
| Arched corridor | 340k -> 125k | 65k -> 53k |
| Library | 432k -> 299k | 194k -> 147k |
| BathHouse | 535k -> 211k | 96k -> 105k (a little MORE) |
| Portrait gallery | 846k -> 358k | 158k -> 127k |
| Dining hall | 1353k -> 535k | 243k -> 218k |
| The host | 72k -> 32k | 28k -> 3k |
| A friend | 65k to 79k -> 30k to 32k | 24k to 33k -> 2k |

The aim was 5x fewer at full detail and 15x fewer at the lowest level. Reached: 2.3x to 2.9x, and 6.4x to 9.5x. Drawn in the hall: 5x. Going further cost shape every time. The Chair room is not in the three scenes, so it only has a count of the room model: 82.6k -> about 45k.

## NOT proven
- Nothing ran in Unity. The frame time was NOT measured: 35 ms may have other causes than triangles (lights, shadows, fog), so do not promise 8.3 ms from this.
- That Unity takes the levels where I calculate it (the formula comes from the URP source).
- Levels together with changing faces (talking). Unity gets the levels before the shapes. Look at a talking face from 1, 5 and 15 m first.
- 101 of 715 meshes (small rooms and others) were counted by making the saved mesh lighter, not by running their maker.
- Making all models takes longer now. How much inside Unity is unknown.

## Collisions
- **All parts together** (Base, Contract, castle, net, night, rooms-a, gerald, demon, hunter, light, loot, rooms-b, then this): every block fitted and 0 compile errors on 24-12, before rooms-bath, rooms-chairs, rooms-dining, shared and glue existed. Only compiled, not looked at.
- **rooms-a** and this both change `Stonework.cs`, **demon** and this both change `Sculpt.cs`: other places, both fit.
- **demon**: `Demon.cs` calls `Model.Living` without shapes and keeps his own stages with the same points. So `Living` leaves a model without shapes as it was. His face stays correct, but does not get lighter and has no levels.
- **PersonHead, Host, GeraldModel, GeraldShop** pass all shapes to `Living` and get lighter on their own. A new maker that keeps its own list of points must do what the demon does.
- **rooms-a, rooms-b**: new models get lighter through `Model.Part` on their own. I have not seen those pictures.
- **ChairCrowd.cs** forces levels 0, 1 and 2 and uses 2 for the shadow. Still valid, but there are lower levels now: whoever owns the Chair room can use 0, 2, 4 and shadow 4.
- **SmallRoomsSetup.cs** line 239 still takes the LAST level for shadows, and that is rough now: use `Slim.ShadowLevel(mesh)`. `prop.Lod` there means another level than before. Not changed by me (small rooms were outside the task).

## Known differences
Seen in pictures outside Unity (`Shots/compare.png`: above as it was, below ours):
- The host: folds in the face and sleeves a little flatter from very close. From far away his teeth go dark a little sooner.
- Armour: the round gold buckle is slightly angular from close by. Glasses of the nerd: the corners too.
- Portraits: the eyes fade a little sooner at a distance.
- Hall: faint streaks on the planks of the front door from far away.
- Cobwebs: thinner and more angular.
- Bedroom: the bathroom tiles get darker beyond about 100 m, which nobody reaches.

Nothing had to be left as it was, except the demon (see above).
Seen: host, friends, armchair, sofa, wall lamp, chandelier, doorway, bed, armour, place setting, portrait, hall rug, and one or two views inside every room of the list, the Chair room only from outside. The shadow level only on the host and in the hall. NOT seen: candle cluster and reception desk.

`FIXES.md` leaves the film alone (`ForFilm`).
