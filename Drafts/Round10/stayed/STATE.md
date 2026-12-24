# stayed: state on 24-12, stopped early
**No figure exists yet.** Finished: `INTERFACE.md` and three stubs in `Assets/Scripts` (StayedBody, CopyBody, UnfoldedBody: signatures only, they do nothing). The stubs were never compiled. `StayedSetup` in INTERFACE.md does not exist yet. Check/ and Pictures/ are empty. No FIXES.md or NEEDS.md.
A first Stayed.cs (15 guests) was drafted but never got saved: write it again from the decisions below. Nothing was drawn, counted or measured; all triangle numbers here are estimates.

## Next steps
1. Copy `../people/Check` (check.sh, look.sh, Look/) to Check/; change the output names in %TEMP%; add new files to Look.csproj. check.sh needs a FIXES.md (may be empty of blocks). Extend Look/Stub.cs: Range, Time, PerlinNoise, Physics.Raycast, renderer.enabled, lossyScale, so that Walker, Seating and the new runtime scripts run there and the pictures show the real poses.
2. Models/Stayed.cs, StayedHead.cs, StayedNapkin.cs; draw; fill in StayedBody. Then the Copy, then Unfolded, then Assets/Editor/StayedSetup.cs, FIXES.md, NEEDS.md. At least five rounds of looking: warm, dark, small at 12 m.
Pictures as people did: `bash Check/look.sh after <folder> bro tourist all count` (own renderer, not Unity). Compile: `bash Check/check.sh`.

## Measures
Chair: origin below the seat, z to the table, cushion 0.585, table top y 1.0, its edge at z 0.52 (Seating.cs, SeatKind.Dining). DiningHall has 16 chairs now, HORROR.md says 19: ask `headcount`.
Friends are 61,000 to 80,000 triangles each, so they are no base for fifteen guests. Paint, Sculpt, Volume, Needle and PersonHead.Eye are usable.

## The Stayed
- 15 different guests from data, about 4,000 triangles each; loose parts on joints (Hips, Chest, Neck, Head, arms, hands, legs). Tubes made with Sculpt.Sheet instead of Volume for limbs and fingers; Volume only for trunk and head, with large cells.
- Years: ruff 1620, wig 1770, widow, officer (six fingers on one hand), bride, twenties, dinner jacket, pearls, traveller, seventies, ski jumper, braces, nightshirt, hoodie with key card, and the child's coat: empty collar and sleeves, napkin hanging over nothing, small boots side by side. Four have too much neck (0.24 to 0.36 m), sewn from several people.
- Right hand has another skin than the left. A reaching arm grows out of the sleeve as five forearms sewn end to end (1.15 m), hidden otherwise.
- Face: a separate finer part, drawn only when the napkin is off. Smooth nothing with sewn patches in other skin colours. Six layouts: two people, one eye, slipped 14 degrees, mouth upside down, only a mouth, three eyes. Eyes are own joints and look at lookAt while the head stays down.
- Napkin: grid of about 15 x 15, draped over head and chest by marching outwards from the forehead. Blend shapes with normals: breathed in (shows sockets and open mouth), head down, fallen on the chest. Points moved as in Face.Shape, only nearby. Dark damp spot at the mouth.
- Far (12 m and more, sitting): one body mesh and one head mesh that still turns, about 530 triangles together.
- Stand: hips first while head and hands stay, then the trunk, the head last and tilted.

## The Copy
- The friend's own model. Nerd and big one: the ordinary prefab. Barnaby and Pip: own prefab from People.Build with the seam on the other side of the face and a third mouth shape, Smile. Needs small FIXES in PersonHead (second Face, Smile) and Face.cs (Smile, never blink).
- CopyBody runs after Gait (which sets Body, arms and Face each frame). Breath in only: shoulders and head rise in steps, never down, start again while IsSeen is false. Set joint places from a stored rest, never add to them.
- Late shadow: own renderers cast none, a shadows-only double follows poses from a fixed ring buffer.

## The Unfolded
- A long flat body of pale table linen with ironed fold lines and black thread, long arms and legs, large hands. Moves like a napkin that folds and unfolds: hands walk out, body stretches to 3 m, feet follow, body folds to a tent. Head hangs between the arms, crown down, and the friend's face looks forward: the wrong side.
- The friend's trunk is split in two halves along the front seam and hangs from its back like an open coat, limbs flattened as empty cloth.
- Opening, 3.2 s: seam opens and the smile stays; two linen hands hold the edges; it rises to about 2.4 m while the head turns 180 degrees; it bends over and the hands come down. Key poses as data. Hands find floor and table by raycast. Idle: Barnaby's flex, Pip's camera.

## Tried and failed
A long file through a Bash heredoc is refused on Windows: use the Write tool.
