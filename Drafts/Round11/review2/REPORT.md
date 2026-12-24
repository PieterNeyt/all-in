# Second review: ends, feel, hold, prompt, play1, play2, bright

Read in the merged code of 12:57. Nothing was played: every "right" below is from reading, the one finding also from numbers. The parts join, speed, mix and caught came later, see the end.

## 1. With a large thing you cannot walk up steps (fixed in FIXES.md)
Assets/Scripts/Night/Embrace.cs:33-35 and :47.
- Steps: play as the big one (body 0, so always the host) or the tiny tourist. In the BathHouse take the golden chair or the golden clock from the bottom of the bath (a place for large things: Assets/Editor/Models/BathPlaces.cs:45) and walk up the bath steps.
- What happens: the box that looks for walls hangs 0.2 to 0.35 m above the feet and reaches about 0.9 m ahead. It hits the second riser, and Move pushes back as fast as you walk. The same on the stairs of the hall, going up.
- Who: big one and tourist with chair and clock, everywhere. Tourist with the skeleton and gym bro with chair and clock, only in the bath. The nerd never, the bust never.
- Not for good: walking up backwards works, and so does putting it down. A player will not think of the first.
- Not new: before `hold` it was the same or worse.
- How sure: the code and the sizes are sure (Check/carry.js, bounds from the models). Not seen in the game.
- Fix: what is lower than 0.8 m above the feet no longer presses. The highest step within reach is 0.75 (bath) and 0.49 (hall). The price: a large thing can now go through low furniture a little.

## 2. The open front door was not kept (fixed in FIXES.md)
GreatDoor is an IKept now, in the same kept game as the bags and the shop. After CONTINUE, and for a guest who comes in later, it stands open without a bang. A burning fuse counts as open. An old kept game has no word about it, so the door is shut there; NEW NIGHT gives nothing back, so it is shut too. Not played.

## 3. Coin sound missed by a guest (cosmetic, not fixed)
When the basket is emptied and filled again between two messages, the guest can see the old thing in it for a moment and miss a sound. Suspicion.

## Suspected and disproved
- Invisible wall in the open front door: House.Clear switches everything back on that was on when the hall stood in the way (House.cs:294), so also what GreatDoor.Bang switched off. With the real sizes the hall only ever stands in the way of the hall door of the Chair room while the BathHouse beside it is the room with the open hall door. Two neighbours in the ring never both have a door to the hall, so that door is stone and never open. Cannot happen now; it can when a room changes size. (Check/scene.js, intheway.js, more.js)
- The ending not starting because another room is taken for the porch: no room stands there in any order, so Here stays the hall.

## Read and nothing found
- bright: 8 lamps on both sides, the names agree, the count goes to 0 with the last lamp, the dimming is undone when the clock goes away, other rooms and scenes keep gain 1.
- Caught with something large, in a hiding place, while buying or while untying; two who untie one; the last one caught; full pockets.
- A guest who leaves or comes in during a night, during the payment and after the host walked out. The host waits at most 3 s.
- Next night and back to the menu: what is kept, the old game against a new one, control after the stare with the pause page open.
- prompt, play1, play2: nothing.

## Later: join, speed, mix (13:09) and caught (13:09, still being made, without a report)
- **mix breaks playing unless a sound is made first.** Dentures, Doll and EyeJar fall with "Porcelain breaks" (mix/FIXES.md, Bags.cs FallOf). That sound does not exist in Assets/Sounds yet, and Mixer.Pick throws for a name it does not know. In Bags the throw comes before HasLanded = true (Bags.cs:458-459), so it comes again every frame, and the loot after it in the list is no longer moved.
  Steps: hold the doll, run into the hunter or let it fall. Sure in the code. mix/NEEDS.md says that no sound has to be made; that is older than this fix.
  Needed, in this order: `LootSound.Make()`, then `night.sh scene` (Tension, Dragging and the reach of the doors need that scene too).
- caught and mix both play "Body dragged" (Hunter.Drag and mix's Dragging.cs, each on another transform), so the drag sounds twice. Breaks nothing; one of the two has to go, best Dragging.cs with its line in HunterSetup.
- join, speed, caught: nothing found that breaks playing. speed only changes the test hands. caught: the scare still lasts two seconds, picture and control also come back when he disappears in the middle of it, and whoever leaves while dragged gives no exception. Its last change is of 13:09:33; later ones were not read.

## Compiled
check.sh with all of parts.txt (review2 and mix in it) and caught: 0 errors, all blocks fit.

## State of Assets at 13:11
- Assets/Scripts/Night/GreatDoor.cs does not compile: the merge took FIXES.md of review2 in the minute that it was wrong (a constant and a method both called Heard). My mistake; FIXES.md is right now. Merge again.
- Night.unity was made at 13:10:31 without Tension in it, so with the old editor code. Make it again after the merge, after LootSound.Make().
