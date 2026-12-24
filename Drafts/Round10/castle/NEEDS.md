# In this order
1. `cp -r Drafts/Round10/castle/Assets/. Assets/` and `cp Drafts/Round10/castle/AgentScripts/*.cs AgentScripts/`
2. `node AgentScripts/fixes.js Drafts/Round10/castle/FIXES.md`, and again with `really`.
3. Delete with their .meta: `Assets/Scripts/DoorRibbon.cs`, `Assets/Rooms/Castle scratches.asset`.
4. Compile, then rebuild the castle: `CastleSetup.Build()`. No new models or sounds. An old chapter kept in the castle does not fit any more: start the evening again.

# For others
- Everybody: rooms 6 (chairs) and 7 (bent corridor) are gone, `Moving.Rooms[6]` and `[7]` are null like 10. The other numbers stay. `CastleRules.Friends` is now `Ring.Friends`. `CastleState` has no Solved and Needed, `Moving` no IsPuzzling.
- An hour is 25 s. Whatever counts in minutes or waits for an hour in the castle has to be looked at again.
- The friends are behind the left hall door at eleven only.
- watch: Evening.cs, mine are HintNow, Still, all of RoomTalk, the solved/slow half of LookBack, Hours, SetTable, StandStill's IsPuzzling. Chats.cs: solved, failed, slow, carried and room6 are out of the list. castle.json: hour20, hour22, set, solved, failed, slow, carried and room6 are out, the second hour21.2 is hour21.3, midnight.1 has new words. I could not reach that agent: check that its blocks fit after mine.
- portal: its change of red into black also has to reach castle.json (midnight.1, hour21.3); its command only looks in Scripts and Editor.
- reach: its shelves, ladder and secret case replace those of the library game; RoomScenery leaves them alone.
- The room puzzles, RoomPuzzleSetup, RoomTalk, BathProps, RoomThings stay in the project, unused, apart from the tools and the row of shoes in RoomPuzzleSetup. AgentScripts/TryRooms.cs and the castle part of ChainReach.cs look for those puzzles: they find nothing now.

# To look at by hand
- A castle door in 0.7 s: does it still feel heavy, and do the creaks (1.8 to 3.8 s) not sound on after it? `DoorTime` in CastleSetup; live: Castle/Door shuts behind you after.
- Through door after door while running, also as guest: a hitch when the next room appears was not measured.
- Midnight: candles burn only above the door that leads to the table. Is that seen while running?
- Plan of the castle with nine places in the ring; the letter on the paper has to fit.
- Everything in RoomScenery: notes on the wall (library, clock room, gallery), words on the mirrors and the lectern, handles, the pendulum and hands of the clock, the eyes in the gallery, the water in the bath.
- The clock strikes twelve in 27 s (was 20), 0.4 s between the strokes of the other hours (was 0.55).

# Unproven
- Nothing was seen or heard in Unity. Compiled on a copy: 0 errors.
- The simulation (Check/check.sh) uses the real CastleRules, but people in straight lines, estimated distances, an average hinge, no furniture and no time to look for a handle.
