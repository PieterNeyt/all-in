# rooms-dining: needs
## Put in, in this order
1. After castle, loot and rooms-a: `FIXES.md` (DiningHall.cs, RoomSound.cs, NightSetup.cs) and `Assets/`. Made by `Check/edit.js` + `Check/blocks.js`; do not edit FIXES.md by hand.
2. Models: `Hideouts.All()` first, then `RoomMaker.Make("Dining hall", true)` (makes the new models itself).
3. Sound: `RoomSound.Make("Room dining hall")` makes the air again (flies, creaking wood). Clips used while playing: "Cutlery" (there already) and "Loot thuds" (of loot).
4. `NightSetup.Build()` calls `DiningNightSetup.Add(house, crew)` by itself (in FIXES). It throws when chairs and solids do not match.
Do NOT build the old Dinner scene again (`DinnerSetup.Build`, last lines of AgentScripts/whole.sh): the signs, name cards, small domes, bell cord and the boards of the chandelier that it looks for are gone from this room. It still compiles.
## Rules in it
- 30 places as in the table of the plan (13 open, 7 in, 7 below, 3 behind), 6 hiding places: two cupboards, a curtain, two below the table (Driver), a gap beside the sideboard (Nerd). S7 behind his chair is only sight.
- Every chair can be tipped over once a night by anybody: heard 5 m; they stand again next night. Host decides, line "dining".
- Lids of the big covers are heard 4 m. Every 45 to 110 s, only while somebody is in the hall, cutlery falls off the table: heard 8 m.
- Planks, crowbar, 5 s and 12 m are done by gerald (Locks).
## CHOICES
- 5 m for a chair is taken from the Chair room; the dining hall gives no number.
- A fallen chair is solid for players once nobody stands where it lies; the hunter walks through it, as his ground is made once.
- Places moved to fit the real room: 13 to 16 and S3, S4 lie below the edge of the table between two chairs, 09 at z -6.35, 20 beside the end of the sideboard, 21 before the armour at z -4.45, 25/26 buffet at z 0.4, 27/28 in the niche (outside the walls in the plan), S6 at z -10.4.
- 22: the armour of the first niche on the right left it and stands in the corner, looking at the door. The loot lies behind it.
- 23: a shield on a hinge before a small shelf, left wall z 7.95.
- Place settings are own cheap ones (484 instead of 13,068 triangles). Tablecloth is stained linen, not red.
- Lamps: 8 instead of 10, 1 with shadow instead of 2.
## WANTS
Nothing.
## NOT proven
- Nothing ran in Unity: tipping, clicking a chair or a lid, the sounds, two computers.
- No frame time measured. The hall counts 1,013,000 triangles before the part triangles lightens it; ten armours are 419,000 and the shell 263,000 of that.
- The tests take loot as boxes; they do not hold the real loot models.
- The pictures come from an own ray drawer: Unity will look different, mostly in brightness.
