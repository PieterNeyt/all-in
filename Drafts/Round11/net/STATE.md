# net: state
## Done
- `Crew.cs` (contract kept), `RoomBody.cs`, `FarBody.cs`, `Net/Roster.cs`, `Assets/Editor/CrewSetup.cs` (makes the four bodies for the scene builder), `FIXES.md` for Session, NetPlayer, Lobby, Post, TalkNet, Physique, Player, Hud, Menu.
- Extra public in Crew: `View` (the one camera), `Starts` (4 points in the bedroom), `IsPlaying(body)`, `IsIn` (this computer plays along), `Tell`, `Hear`.
- `StateOf` gives Place, Turn, Speed, Wish IN THE ROOM of `At(body)`. `Loudness` is the voice only.
- For night: net changes Lobby.cs (CONTINUE and NEW NIGHT call NightSave.Choose) and in Menu.cs ONLY the line of Meet(). The rest of Menu.cs and MenuPlank.cs is night's.
- For loot and night: net makes Hud.cs work without a NetStage (prompt at the dot, lessons). Slots are not touched.
- Simulation: `Check/sim.sh`.
## Half
- Nothing.
## Next
- Try in Unity: see NOT proven in NEEDS.md.
