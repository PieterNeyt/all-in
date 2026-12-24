# hunter: state
## Done
- `HunterRules.cs` (the mind, plain C#), `HunterSight.cs` (walls between eyes), `HunterCastle.cs` (House as the rules see it), `Hunter.cs` (line, drawing, hiding, taking, dragging), `HidePlace.cs`, `Assets/Editor/HunterSetup.cs`.
- Compiles with castle, night, net, loot, rooms-a, rooms-b, gerald and demon together.
- Simulation with the real room plans: `bash Drafts/Round11/hunter/Check/sim.sh 3000`. `Check/night.txt` holds the rooms, made by `Check/export.mjs` from the committed Castle.unity.
- Overtime made harder (only what happens at Danger 1): see CHOICES in NEEDS.md. `Check/rooms.mjs` reads the rooms as they stand in Assets/Rooms.
## Half
- Nothing ran in Unity yet.
## Next
- See NOT proven in NEEDS.md: try hiding, the scare and the drag in the scene.
