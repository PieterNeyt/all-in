# castle: needs
## Files and changes, in this order
1. Copy the `Assets` of net, night, castle, loot, rooms-a, rooms-b, demon, gerald, hunter over the project (`Contract/` is not copied).
2. `node AgentScripts/fixes.js Drafts/Round11/<part>/FIXES.md really`, in the same order. For castle ALSO `castle/SHADERS.md` (Clay, Blood and Water; apart, because check.sh has no shaders). Never the shaders without `Assets/Shaders/Doorway.hlsl`.
3. First outside Unity: `bash Drafts/Round11/check.sh castle net night loot rooms-a rooms-b demon gerald hunter` must give 0 errors. Then compile (`bash AgentScripts/go.sh`). Everything goes in together: the scripts need each other.
## In Unity, in this order (save the assets after every step, as in AgentScripts/whole.sh)
1. Models: `Bedroom.Things()` (new key places, ropes, the wider middle window for Gerald), `Hideouts.All()`, `LootModels.All()` (Hotel/Parts/Loot models), `GeraldSetup.Models()` (Hotel/Parts/Gerald models), Hotel/Night/The demon.
2. Sounds: Hotel/Night/Demon sounds, Hotel/Parts/Loot sounds, Hotel/Parts/Gerald sounds (`ShopSound.Make()`), `VoiceSound.MakeNew()`, and those of hunter if it has any.
3. Rooms: `RoomMaker.Make(name, true)` for Bedroom (needed for the window, or Gerald hangs behind a wall), Arched corridor, Library, BathHouse, Chair room, Portrait gallery, Dining hall. LootSetup throws and names the room when it has too few places.
4. `HallScene.Build()`.
5. Hotel/Night/Scene = `NightSetup.Build()`. One call: makes `Assets/Scenes/Night.unity`, puts it in the build settings and gives the Mixer all sounds by itself. The old scenes are not touched.
6. Menu > new game goes straight to the bedroom (night's FIXES of Menu.cs).
Steps 3 to 5 again after every change of a room; step 5 alone after a change of a script that has fields in the scene.
## What NightSetup connects
Hall, seven rooms, 25 doors, House, HouseDoors, Night, Crew (four bodies), Bags, The Demon (`house.Him`), `HunterSetup.Add`, `GeraldSetup.Add`, `NightBegin.Add`, NightScares (ten doors of the ring), LampShadows, StashMap.
## CHOICES
- Every computer places the rooms around its own player. Rooms that stand in the same place are cut off by the shader at the edge of the doorway you look through, so you never see two together.
- You look through at most two open doors in a row. Behind a third, or where a room would stand twice, hangs black.
- A door of the ring or of the dining hall falls shut after 6 seconds with nobody within 2.5 m (slider Night/Door left alone shuts after). The bedroom door never does.
- A door does not shut on somebody: it waits until he is out of the hole.
- `House.Open` goes through a lock, for him after the stare; that door shuts after 1.5 seconds.
- The bedroom and the dining hall have two doors with stone behind them: "Nothing but stone behind it."
- The two doors upstairs lead to places 1 and 3 of the ring. Library and bath house are the locked ones of the ring (`Night.Free` = 2, 6, 9).
- LibraryThings, small rooms, carpets, vents and candle shelves of the old castle are not in this scene.
## WANTS
- rooms-a, rooms-b: 30 places a room. Hotel panel: Night/Places for loot says how many there are, Night/Show all places for loot shows them.
- gerald asked for rooms 3, 5 and 12 and for the old "Side door" block to go: both are done.
## Proven outside Unity (`castle/Check`)
- `rules.sh`: all 120 orders with all 32 sets of opened rooms, 20,000 seeds each; all sets of open doors: rooms join, none stands in yours, none blocks a doorway unseen; 1.7 million lines of sight.
- `walk.sh`: the ground of the hall and the rooms as they were this morning. Run it again after rooms-a and rooms-b: `House.Ground` throws at the start of the game when a doorway is blocked.
- `shader.sh`: the changed Clay, Blood and Water compile with the compiler of Direct3D.
## NOT proven
- Nothing ran in Unity: no scene built, no door opened, no picture seen. That the number of a renderer (SetShaderUserValue) reaches the shader is only read in the code.
- The frame rate. Up to eight rooms can be drawn at once and nothing is left out except what the graphics card cuts.
- Lamps and shadows are not cut at a doorway: light of a room that stands in the same place unseen can fall into the one you see.
- When you walk on, a room two doors back can turn to black.
- Two computers with different rooms around them.
