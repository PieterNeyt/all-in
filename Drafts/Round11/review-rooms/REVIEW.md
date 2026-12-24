# Review: rooms, hiding, hunter, light
Read only: Merged of 24-12 (same code as Assets). Nothing was played. FIXES.md fits on Merged and the whole compiles with 0 errors.
"Sure" = follows from the code. Nothing of review/ or review-net/ is repeated, except where 3 solves a suspicion of review/.

## 1. High, sure: the key to come out also uses what you hold or look at
`Tools.Press` (Tools.cs) and `Player.Touch` listen to the same key as `Hunter.ShowHiding`, and neither knows that somebody hides.
- Horn in the hand in a cupboard, E to come out: the horn blows and one of its two times is gone. The broom swings and is heard, torch and goggles go on or off.
- Below a table, below a bench or in a gap (Driver, Nerd) you look past it: E comes out AND tips the chair, takes the loot or opens the lid beside you. A tipped chair is heard 5 m.
- The words are wrong too: Hud shows the thing you look at before the hint, and the hint of the tool comes before "Come out". You read "Tip over" or "Blow" and never how to get out.
- Fix: whoever hides touches nothing and uses no tool. G still puts down.

## 2. Medium to high, sure: the scare is cut away when he takes you from another room
`House.MarkPeople` draws him only where the doorway of HIS room shows it (up to 0.6 m before that wall). For the scare he hangs 0.3 to 0.66 m before your eyes, in YOUR room.
- Always with the open bedroom door at Demon (`Reaches`: he stands in the hall, you up to 1.5 m inside), and often when he gets you just past a door (`HasHold` through an open door).
- You see a piece of him or nothing, only the scream and black. The closer to the doorway, the more is left.
- Fix: for whoever he holds he has number 0, never cut. That is what the own body has.

## 3. Medium, sure in the code, how often is suspicion: something blocks his eyes for the rest of the game
`HunterCastle.IsClear` collects what is solid when he first looks in a room, and keeps that. By then these can be in it:
- the loot that lay there, also after it was taken (the suspicion in review/);
- the black curtain (`Dark`, a solid 3 m wide) that hangs in an open door on the HOST's screen when the next room has no place there. After that he never sees anybody through that door.
- Fix: collect it at the start. No loot and no curtain is there yet.

## 4. Low to medium, sure: what somebody laid on a chair stays in the air when it is tipped
Chair room and dining hall (rooms-chairs says it in its NEEDS). Loot of the spawn is not concerned: none of it lies on a chair that can be tipped.
- Fix: `Bags.Spill`, called where the tipping is decided. It lies on the floor where the chair stood.
- Not solved, low: the same on a lid, a drawer or a cap that somebody opens after laying something on it.

## 5. Low, sure: a guest pushes the ladder of the library the wrong way
`LibraryThings.Push` looks at the body of the guest in the world of the host. When the library does not stand there, that body is switched off and stands where it was last seen, so the ladder can roll towards the guest.
- Fix: `Crew.At`, a place in the room.

## 6. Low, sure in the code, a choice: the secret case stays open for ever
At a new night only the books go back. The case stays open and the ladder stays where it was, so from the second night loot 08, 09 and 10 are no longer behind anything. The plan does not say it. The fix puts both back; leave block 6 out when it is meant to be opened once per game.

## In HunterRules.cs, no block (hunter agent)
- Sure: `Walk` also gives true when he CANNOT get there (`GiveUp`). `Hunts` (SawHide) and `Searches` then open the hiding place from where he stands, and `Waits` grabs whoever is in it, at any distance in that room. It needs a place whose front he cannot reach; the new rooms were not tried with him. Only open when he is within about 1.5 m of `place.Front`, else `Leaves`.
- Sure: Merged reads DRAG, CALM, FIRST and DEMON from the environment of the computer (lines 115 to 117). That is for the simulation and may not go into the game.

## GeraldShop.cs, no block
Nothing found that has to do with these parts.

## Suspicion, look at it while playing
- He drags you 0.9 m behind him. When he turns next to a wall you go through it, and more than 0.5 m outside `House.FindMe` can take another room as yours: black or a jump of the picture for a moment.
- The hiding places Low and Gap have a solid box to click on (`RoomPlaces`, "Touch"). Something laid down there with G can land on the invisible top of it.

## Followed through the code and found right
- Hiding: two at once, a tied one, leaving the game, coming back, being taken out of it, the last one who is caught. The place is always free again and `Seated` goes back.
- The end of the night with somebody hidden outside does not exist: the night only ends when he is in or tied.
- Noise: one computer each time. Chair room, library, lids, loud floor and strain by whoever does it; dining, music box and falling loot by the host.
- Second night: chairs of both rooms, books, lids and doors. The cutlery that falls is only a sound.
- Late or returning guest: tipped chairs, books, ladder, case and lids stand right at once, without the sounds.
- The drag: he only takes you from his own room or through an open door, and both rooms then stand on your computer. For the others he and you are switched off when that room does not stand there.
- Order at the start: House, Bags, Hunter, LooseChairs, DiningNight and LibraryThings find what they need. The ground of the hunter is made before anything can be tipped; he walks through fallen chairs, as rooms-dining says.
- light: only models, no code that runs in the night.
