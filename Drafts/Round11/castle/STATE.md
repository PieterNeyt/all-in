# castle: state
## Done, others can build on it
- `House.cs` (contract kept), `HouseDoors.cs`, `NightRing.cs`, `HousePlan.cs`, `Sightlines.cs`, `Doorway.hlsl`, `Assets/Editor/NightSetup.cs` (the scene). Compiles with net, night, loot and rooms-a.
- Extra members others may use:
  - `House.Bring(RoomSpot)`: puts the body of this computer in any room, also one that did not stand here. `Player.Place(House.World(spot))` works as well.
  - `House.DoorOf(room, port)`, `House.IsLocked(room, port)`, `House.DoorMoved` (room, port, isOpen; on every computer).
  - `House.Hear(spot, out from, out length, out shut)`: for voice and noise from a room that does not stand here.
  - `House.Mark(thing, room)`: call it for everything drawn that is made while playing and stands in a room, also again when it moves to another room. -1 (a player's own things) is never cut. Bodies of Crew and what hangs below Hunter: House does it itself.
- `House.Now` is there after Awake, not during it.
- Rooms: 0 hall (Left bedroom, Right dining, UpperLeft, UpperRight), 1 bedroom, 2 arched, 3 library, 5 bath, 6 chairs, 9 gallery, 12 dining. `House.Rooms` is null at every other number. Ports of every room but the hall: 0 Previous, 1 Next, 2 Hall.
- `House.Open` goes through a lock (he leaves through the red doors); such a door falls shut after 1.5 s. Players are stopped by the lock.
NightSetup puts the prefab "The Demon" in the scene itself (`house.Him`), then calls HunterSetup.Add, GeraldSetup.Add, NightBegin.Add, all `(house, crew)`. Hunter: do not add a second demon.
## For who has something in the scene (hunter, demon, gerald, night)
Make an editor class with `public static void Add(House house, Crew crew)`: HunterSetup, GeraldSetup, NightThingsSetup. `house.Rooms[number]` are the rooms, `house.Rooms[0]` the hall, `crew.View` the camera. NightSetup calls it after the bodies and the bags are there. Name it in your NEEDS.md.
## Simulations (all good)
`Check/rules.sh` (ring, places, sight), `Check/walk.sh` (House.Ground), `Check/shader.sh` (the shaders with the compiler of Direct3D).
## Half
Nothing. All nine parts compile together (0 errors, 24-12 11:34); rooms-a and rooms-b had not handed in yet.
## Next
When rooms-a and rooms-b are in: check.sh with all parts, Check/walk.sh again, then NEEDS.md from the top.
