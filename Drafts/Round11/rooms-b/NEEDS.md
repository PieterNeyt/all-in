# rooms-b: needs (only the LIBRARY; bath -> rooms-bath, dining -> rooms-dining)
## State
Finished, look included: 30 stashes, 5 hiding places, solids, `LibraryThings`, dirt, black oak instead of green, five small lamps and the moon. Pictures: `Library before.png`, `Library after.png`, `l-*.png`. 390,907 triangles in all, of which 82,451 are the three doorways (shared, not mine).
## Files and changes, in this order
1. After loot and rooms-a: copy `Assets` (new: `Editor/Models/Joinery.cs`, `Editor/Models/LibraryPlaces.cs`).
2. `node AgentScripts/fixes.js Drafts/Round11/rooms-b/FIXES.md really` (Library, LibraryThings, RoomScenery).
## In Unity
`Hideouts.All()` first, then `RoomMaker.Make("Library", true)` (makes the five new models by itself, needs `Grandfather clock` as before), then `NightSetup.Build()`.
## castle
- In `NightSetup.Build`, after the Crew: `LibrarySetup.Add(house.Rooms[3]);`. Without it the secret case stays half shut and 08, 09 and 10 cannot be reached.
## WANTS
- rooms-a, `LoudFloor`: play a creak for the player too (`public string Sound`, for the library "Creak"); now the stairs only make noise for him.
## Proven outside Unity (`rooms-b/Check`)
- `Check/Room/run.sh Library count check`: all 30 places of the table (kinds and largest sizes exactly as in the plan), every item of its size against meshes and solids with the lid open and shut, taken from eyes at 1.25, 1.40 and 1.76 m, 5 hiding places with room for the body: 0 wrong. Drawings: `Pictures/above-library.png`, `above-library-gallery.png`.
- `Check/run.sh stairs`: the four bodies up and down the stairs, 72 of 72 walks.
- `check.sh castle net night loot rooms-a rooms-b demon gerald hunter`: 0 errors.
## The two bugs of the team
- "Cannot get off the stairs": the stairs themselves are good. Inference: it was the LADDER of `LibraryGame` (0.5.0), which seats who climbs it and lets go only when he looks steeply down. Nothing uses `LibraryGame` any more; keep it out of the scene. Now the ladder only rolls.
- Endless books: also `LibraryGame`. In `LibraryThings` a book falls once a night, stands back the next night, and is no loot.
## CHOICES
- Not where the table says, because it is no real surface or out of reach: 02 in a hole in the shelves beside the ladder (the ladder rolls, loot does not come along); 03 at 1.48 m instead of 3.2; 18 and 19 beside the doors (x 7.8, z 0 is a doorway); 28 upstairs at 1.48 m above the gallery.
- S1 (the nook) is only sight, so it has no HidePlace. For S3 one round column in a corner is gone; the space between the cases is just wide enough for the Nerd.
- A book, the ladder and the case are heard 6 m, like the stairs. The plan gives no number for them.
- Look: 2 of the 17 shelf lamps are left and burn; the left table lamp is weaker; a trail from the book to the secret case; six heaps of fallen books; one chair looks at the books. `RoomPuzzleSetup.Library` still names the old lamps, but nothing calls it.
- The lamps are set by our own drawing, not by the game: look at the first picture in Unity, then turn the powers in the plan of `Library.cs`.
- Globe and clock no longer spin or knock (RoomScenery): their clicks are now for 11 and 13.
## NOT proven
- Nothing ran in Unity. That "it cannot get off" was the ladder is not confirmed by the team.
- The demon on the stairs: `House.Ground` keeps one height per place, ask hunter/castle whether he can come upstairs.
## techniques.md
Used: 1 (few triangles, LODs by `Model.Save`), 5 (few lamps, only the moon and the nook candle cast shadows as before), 13 (dark with small islands). Left out: baked light, cookies and flickering (a new system for the whole castle, not for one room).
