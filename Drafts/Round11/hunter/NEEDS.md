# hunter: needs
## In this order
1. Copy `hunter/Assets` over the project, instead of the contract or stand-in versions of `Hunter.cs`, `HidePlace.cs` and `HunterSetup.cs`. `HunterMood` and `HunterState` live in `HunterRules.cs` now. There is no FIXES.md.
2. Needs castle, night, net, loot, gerald (`Tools.Now.IsLit`) and demon at the same time.
3. Nothing to rebuild except the scene (NightSetup). HidePlace keeps its fields, so the rooms stay as they are.

## Scene builder (castle)
- `HunterSetup.Add(house, crew)` makes "The hunter" and gives it `house.Him`. `house.Him` must be set by then (NightSetup does so).
- HidePlace: `Eye` and `Leaf` are needed for a Cupboard. 0.95 m before it (its z) somebody has to be able to stand.

## Techniques (techniques.md)
- Used: the fear comes from the wait (he stands still before he runs, breathes before the cupboard), sound that goes through doors, a clear sign before every danger, one scare at a time.
- Left out: a music level for danger (nobody owns `Mixer.Danger` in the night), a director who sends him on purpose; he is only drawn to people more often as time goes by.

## CHOICES
- Door of the bedroom left open at Demon: he never crosses the threshold. He stands before it for 3 s and takes whoever is within 1.5 m of the hole, then goes away again. Before Demon he only stands and looks.
- At Demon he always knows where the nearest one outside is. Of whoever hides he knows the room: when nobody else is outside he opens every hiding place there, one after the other.
- At Demon he hunts at 6.6 m/s. BESLIST says 5.0, but with that half of the solo players got home. The drag takes 4 s then (2 s scare, 2 s drag) and he goes for the next one at once.
- The 8 s of dragging include the 2 s of the scare. In those 2 s he stands still, because the demon part needs a camera that does not move. Then 6 s to the nearest dark door.
- `Bags.DropAll` comes after those 2 s: helped sooner, you keep your things; helped later, they lie where you were taken.
- Walking is heard at 4 m, laden 5 m, a shout 12 m; a shut door counts for 5 m. At Demon all senses 1.5 times and a cone of 140 degrees.
- Early he needs longer to notice you (up to 1.6 s) and stands still for 2 s before he runs; 0.8 s from halfway, 0.2 s at Demon.
- He leaves doors open behind him. A door shut in his face costs him 1 s, at Demon 0.6 s.
- After a catch he leaves everybody alone for 20 s, at Demon not at all. Nobody is put elsewhere by magic.
- Climbing on furniture is not out of his reach.
- "Seen going in" means that he saw you less than half a second before.
- A broom lays him on his back (the model is tilted, there is no pose for it).

## WANTS
- demon: his sounds only within 25 m. I pass no distance.
- night: with everybody tied Home follows at once.

## NOT proven
- Nothing ran in Unity and nothing over a real network.
- To look at first: the eye at the slit, the leaf that swings outwards, where you stand when you come out, the body on its back while he drags it (it can go through a wall or a door), the hand of the demon on the body, how he lies after the broom.
- The simulation has players with simple rules. `Check/night.txt` has the old rooms, `Check/rooms.txt` those of Assets/Rooms on 24-12 around 12:00: the library, bath, chair room and dining hall had no hiding places in their prefabs yet. After they are made again: `node Check/rooms.mjs <project> Check/night.txt Check/rooms.txt` and `ROOMS=rooms.txt bash Check/sim.sh 1000`. "Stuck" in Tune, Night/Hunter has to stay 0.
- The numbers say something about the rules, not about how tense it is for people.
- Overtime, home without being caught: 15% alone, 28% of two players, 47% of four (before: 51% alone, 73% of four). For four 25% was not reached: he can only have one at a time. A speed of 8 with the drag as it was still gave 64%. Letting him stand before the bedroom door gave nights without an end.
