# Triangles: state on 24 December 2026: finished, see NEEDS.md

- `Assets/Editor/Models/Slim.cs` and `FIXES.md` (19 blocks, the BathHouse one moved to rooms-bath): compile against the real DLLs, alone and with the parts of Round11. Already in Assets.
- Never ran in Unity, frame time not measured.

## Rules that came from broken pictures
- Loose edges stay (`Border`): walls grew over door arches, the host's eye socket closed.
- A new triangle must lie near the old surface (`Astray`): glasses closed at a distance.
- A small loose piece may move at most 5% of its size, unless it is smaller than 6 cm: tiles and bricks sank into the wall.
- More than 4x `Fine` to reach the budget breaks shape: twisted lamp arm, dented armchair.
- Faces get `FaceWorth` 2: with 1 the host became angular and lost his stitches.
- Unity's own curve keeps nearly everything at full detail, so most is won by the own levels.
- Grey wedges in the carpet of the hall were a fault of the drawing tool (it dropped triangles with a corner behind the camera), not of the model. It clips them now, but its lamps still drop what is behind them.
- Counts never showed any of this. Always draw and look.

## Still heavy
Dining hall posts (12x 4.9k) and armour (17k each), library railings, cases and books, doorways (8k to 9k), Portrait gallery walls.

## Check (all of it on the frozen game in Drafts/Round11/Base)
- `bash Check/check.sh`: puts the blocks on a copy and compiles. Wants 19 fit, 0 miss, 0 errors.
- `cd Check; node --max-old-space-size=12000 export.mjs W Hall Castle Dinner`: saves the meshes of the scenes to folder W (420 MB). Not while models are being made.
- `bash Check/run.sh W out.txt`: counts, 3 to 5 minutes.
- `bash Check/make.sh draw <folder> Host,Shared "The Host" "Armour axe:0.4:0.1:1.4:0.8"`: rows are present, ours, present far, ours far. `SHADOW=1` shows the shadow level, `FAST=1` keeps the pictures of the present models. With four names or more it also makes `compare.png`.
