# light: needs
## In this order
1. After gerald, night and loot are in: copy `light/Assets` over the project, then `node AgentScripts/fixes.js Drafts/Round11/light/FIXES.md really` (one method in Sculpt.cs; does not touch the blocks of Round10/triangles).
2. Make again: `GeraldSetup.Models()` (Hotel/Parts/Gerald models), Hotel/Parts/Loot models, and the bedroom models (`Bedroom.Things`, for the four "Night ropes").
3. Make the night scene again: the ties have other children now (13 instead of 130).

## Triangles
| Model | before | after | aim |
|---|---|---|---|
| Gerald at the window (15 parts, same names) | 36,024 | 7,424 | 8,000 |
| Great door ties | 38,205 in 130 parts | 5,991 in 13 parts | 6,000 |
| Broom | 2,334 | 861 | 1,000 |
| Welder | 2,062 | 776 | 1,000 |
| Night ropes 0-3, each | 1,232 (night had already brought 3,136 down) | 832 | 1,000 |
| Skeleton | 4,702 | 2,500 | 2,500 |

## What changed
- Same: names of prefabs, joints and Gerald's parts, pivots, places; outer sizes within 2 cm.
- Ties: GreatDoor lets every child fly on its own. Now each of the 13 planks takes along what hangs near it (nails, chain, rope, locks). Children are called "Tied 1" to "Tied 13"; no code uses the old names.
- The links of the chains are a quarter longer and fewer. Every other link has only a front: while the ties fly after the bang, chains seen from behind have gaps. On the door nobody sees that.

## Visibly different from close by
- Gerald: smooth fingers instead of knuckles, larger nose with more brown on it, fewer hairs high on the head, no lump at the elbow.
- Ties: angular knots, the big padlock has rust spots and a hard edge, nails without a bent shank.
- Skeleton: ribs and eye sockets are more angular, fingers end in a point.

## NOT proven
- Nothing ran in Unity. The drawings do not show the wood, paper and stone patterns of the clay shader.
- His blink and his turned head were drawn; his open mouth and raised brows were not, only that all shapes have the same number of points.
- No frame time was measured.
- Still heavy, not asked: Gerald stall 8,430 (bars 1,696, tags 2,772, coins 1,148), Gerald night 7,778 (hung things 4,340, rain 1,920), Gerald basket 3,960, Night scratches 2,736, Night box 1,572, Dynamite 1,400, Spell 1,391.
