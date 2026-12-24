# In this order
1. After castle and reach (both are in Assets). Before or after watch and surface: compiled with both, 0 errors.
2. `cp -r Drafts/Round10/small/Assets/. Assets/` (SmallDoor, Discovery, SmallRooms, SmallRoomsSetup, TinyRoom, TinyRooms, TinyRoomModels, MeshPile)
3. `node AgentScripts/fixes.js Drafts/Round10/small/FIXES.md`, and again with `really`.
4. Compile, then `CastleSetup.Build()`. It makes the models (Tiny ...) and `Assets/Rooms/Small rooms.asset` itself. If the shapes of a room are rebuilt (surface), do that first: the doorways are cut out of what stands there.

# For the others
- reach: the secret case of the library stays yours. Only a note was added in the nook behind it. What lies in a tiny room is off while its door is shut, so it cannot be touched through the leaf.
- castle: the plate "Reserved" hangs on the leaf of the empty frame now and turns with it. The basket of the bath stands 0.9 m further left, the old books of the bedroom between stool and desk, one banner of the entrance is gone.
- watch: the night chair, bath and bench stay where they are. The desk chair moves to the bed once. No place of HostSpots is in front of a small door (read by hand).
- Everybody: do not put furniture in front of these doors, in room coordinates (x, z): Hall 2.02, 22; Bedroom -2.66, 4.47; Entrance 2.5, 0; Arched 2, -2.6; Shrinking 2, 7.3; BathHouse 5.4, 5.5; Clock room 0, 7; Gallery 3.5, 0.

# What it costs
- Door shut: 2 renderers, 420 to 680 triangles, no lamp (gallery 3, with its plate). Open or somebody inside: 1 or 2 renderers of 3,400 to 13,400 triangles and 1 lamp without shadow; the smaller bedroom 37,500 at its finest shape. Doors further than 7 m are not looked at.

# To look at by hand
- Every tiny room with both bodies. The stairs and the smaller bedroom first. The peephole of the watching room: sit at the chair and look over the pillows.
- The bedroom door is behind the tapestry: is "Pull it aside" what you see first, and is the edge of the door below it not too clear?
- Walls around the doorways: seams or light through them.
- F-menu, Small rooms: go to each door.

# Unproven
- Nothing ran in Unity. Check/run.sh runs the real setup and the real SmallRooms.cs outside Unity on the rooms of Castle.unity as it was before this round (so without RoomScenery, the books of reach and new surfaces). Walking there is upright bodies on boxes, not the CharacterController.
- Bounced light: a tiny room has none of its own, so it may be darker or take over the light of the room beside it.
- The LODs and the cost on the Arc 140T were not measured. The network was only read, and the rules were tried on the deciding computer alone.
- Whether the computer player walks along into a tiny room.
