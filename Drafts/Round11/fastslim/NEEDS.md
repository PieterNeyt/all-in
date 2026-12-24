# fastslim: what has to happen to put it in

## Order
1. Copy `Assets/` over the project: `Slim.cs`, `Model.cs`, `Sculpt.cs` are whole files (made from those of 24-12, 12:04), `SlimRing.cs` is new. Do this BEFORE the blocks of light-rooms: its 40 blocks still fit on top (tried on a copy). If one of the three files changed in the project since, compare first.
2. Compile. Nothing has to be made again: the meshes stay the same.
3. The next time everything is made, compare the times in `Temp/night.log`.

## What changed
- `Slim`: arrays instead of lists and dictionaries, a quick lower limit for every neighbour so that only the best ones are worked out, and no question answered twice when nothing around the place changed. The first questions of a mesh go over all cores.
- `Model`: a part gets its lighter shape and its levels on another core while the maker goes on. The meshes are filled in `Save`, or earlier when somebody asks for `model.Root`.
- `Slim.Begin` is new, all public members of Slim are still there.

## New rule for makers
A `Sculpt` that was given to `Part` or `Living` (with shapes) is gone: using it again gives an error at once. The mesh of a part is empty until `Save` or `model.Root`. Nobody in the project does either now.

## No cache
Not needed: only 6 to 8% of the work is asked twice.

## Kept on purpose
In a shut mouth a triangle can be a line. Then the old Slim gets "not a number" and forgets the costs it had before, so on four friends and the host a triangle may turn over. That is a small fault of the old one, but repairing it changes the meshes.

## NOT proven
- Nothing ran in Unity itself: only in the same Mono, with a stand-in for Mesh, GameObject and AssetDatabase. Unwrapping, Optimize and saving are Unity's own and did not get faster.
- Not run here, only compiled and searched for a second use of a Sculpt: loot, demon, GeraldShop, Gore, Land, tiny rooms, and the makers outside `Editor/Models`.

## Check (writes to `%TEMP%/fastslim`)
- `tape.sh`: writes down everything that is asked of Slim. `replay.sh old|new mono|net [every] [threads]`: asks it again and compares all answers.
- `whole.sh old|new`: makes all models and writes down every mesh, `wholemono.sh` the same in the Mono of the editor. Compare `old.txt` with `new.txt`.
- `real.sh`: compiles against the real DLLs, as Unity did last.
- `OldSlim.txt` is the Slim of before. `whole.sh old` only works as long as this is not in the project yet; `replay.sh` always.
