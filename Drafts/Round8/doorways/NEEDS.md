# Torn doorways

1. Copy `Assets/` over the project (`SharedSeams.cs`, `TornSeam.cs`), then `node AgentScripts/fixes.js Drafts/Round8/doorways/FIXES.md really`. Compile.
2. Make the models of `Shared` again: `Doorway` stays, `Doorway 1` to `Doorway 5` are new.
3. `RoomMaker.Make` for every room and corridor except the Dining hall. The models of the rooms themselves need not be made again (withModels false).
4. `CastleSetup.Build`.

Look at in the Editor: the loose thing and the dust when the hour changes, and the cold light of `Doorway 5` with bloom on.
The Dining hall keeps the plain `Doorway`. The great hall has its own door models and does not use these.
