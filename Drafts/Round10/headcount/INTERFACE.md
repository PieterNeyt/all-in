# headcount: what `stayed`, `stalk` and `dread` need to know

## Fate (Assets/Scripts/Fate.cs, FateLine.cs)
`Fate.Tonight` : read it anywhere, on both computers, in every scene, from the first Awake on.
`Fate.Change(f => f.KnockOpened = true)` : only where `Session.Decides`, otherwise it throws. Goes over the line and to the disk by itself.
`Fate.Live(Fate.Barnaby, Lived.HidBehindYou)` : for `stalk`, each time a friend really went through something together with the players. The real one tells about it at the table; the Copy cannot.
- `Copied` 0 Barnaby, 1 Pip: known from the hall on (a new night draws it). The knock, "the other one" and the double at dinner are always this friend.
- The knock: set `KnockHeard = true`, `KnockWasReal` (who really stood there) and `KnockOpened` together, once it is over. `CopyWasAmongYou` and `TrustsLess` follow from it.
- `LateChair`: set by `stalk` to the body (0, 1) whose chair somebody took, or left at -1. `Carried.WereLate` still says that they were late.
- `Lost`, `SatDown`, `Tries`, `CandlesLess` are written by the dinner only.

## The numbers of the table (all of it adds up, a player may count)
Nineteen chairs: sixteen along the table, two at the foot (x -0.62 and 0.62, z -8.8, facing +z), and one that stands apart: the chair the Copy left. The throne of the host does not count ("I never count myself").
Fourteen Stayed sit after the dark, with the Copy that makes fifteen. Your two chairs (6 and 7) and the one of the doubled friend stay empty.

## What `stayed` is asked for
Fourteen Stayed on chairs (seat 0.54 high, as the friends sit), napkin over the face that is breathed in, head down. Each: head to a place in the world (or down), hands on a lid / off it, get up from the chair, stand and come closer (moved from outside, only the pose is theirs), sit down again.
Once more than one try: one of them without a napkin and with the body and face of a player.
The Copy: looks exactly like the friend it copies, walks and sits like one; unfolds in about 3 s; then hunts: stands, runs, climbs on the table and goes over it, bends down to look below the table, holds somebody, lies pinned below the chandelier. Moved from outside.
Two hands that come from both sides for whoever sits below a napkin (seen through cloth).

## Sounds
The dinner uses the names of dread itself (Drafts/Round10/dread/INTERFACE.md); no own list.
