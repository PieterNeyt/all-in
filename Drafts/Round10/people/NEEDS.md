# people: what it needs

## Order
1. `cp -r Drafts/Round10/people/Assets/. Assets/` (three new files: Needle, PersonHead, PersonClothes).
2. `node AgentScripts/fixes.js Drafts/Round10/people/FIXES.md really` (31 blocks). People.cs and Host.cs are blocks of the whole file: put nothing else into those two first. Fits before or after `surface` (tried together on a copy).
3. Compile, then make the models again:
   - `models.sh Friends Rest` (friends, host, visitor);
   - `opening.sh cast` and `opening.sh host` (film models), then the film itself and the menu and trailer pictures;
   - what borrows these bodies: Gore (`BroFound`, `TouristFound`), `EndingModels.MakeAll` (guests, painted Pip), ScareModels (glove), GeraldModel (his hand);
   - what borrows the grin (Grin.cs has duller teeth and gums): the clock, Gerald, the reviewer, the piece in HallFurniture.
4. `Make.cs` warns above 15000 triangles for each model. It already did.

## Changed for others
- Volume: `Fold`. Sculpt: `Shade`. Paint: `Worn`. All three are additions, nothing old behaves differently.
- ScareModels, EndingModels, Gore: only colours and gloss, and the hand of the host is now a sewn glove.
- Joints: same names, parents, places, turns and sizes. Only the eyes lie 7 to 10 mm deeper and the lids stand differently.
- The nerd wears one watch now, on the left. The right wrist is free for the chain.

## Triangles (before, now, times)
nerd 46026, 68853, 1.50. Moustache 42982, 65375, 1.52. Pip 40758, 61430, 1.51. Barnaby 56910, 79712, 1.40. Host 50672, 72526, 1.43. Film versions are 107 to 139 thousand each.

## Look at by hand
- Chain cuff on the right wrist of both players, and the hand of the nerd around the handle.
- Looking down at yourself while walking and sitting, thighs and belly (Pictures/*/looking down.png only shows standing).
- Talking, blinking and frightened faces in the game. The mouth closed to a small round o is the weakest shape: Pip's and Barnaby's teeth stand close together there.
- The two players in a really dark corridor. They are darker than before; the nerd and Pip are the hardest to see. Too dark: raise `Skin` and `Shirt` in `People.Friends`, nothing else.
- Leather, cloth and Pip's flowers under the new inside shader of `surface`. I never saw them together.
- The host at the door: his face is a mask with a cut edge and a bow at the back. From straight ahead it has to look like a face for a second.

## Not proven
- Nothing was seen in Unity. The pictures come from my own renderer (Check/look.sh), which copies the light and the patterns but is not the game.
- Speed with 1.5 times the triangles, and the simpler far versions Unity makes of the meshes: not measured, not seen.
- The found friends and the ending guests were built with their numbers (heights, smiles, lids) without errors, but not drawn in their poses. ScareModels, EndingModels and Gore themselves were compiled, not run.

## Checks
- `bash Check/check.sh` compiles a copy of the game. `bash Check/look.sh after <folder> nerd belly tourist bro host all hands down count joints others` draws and counts.
