# What the new game no longer uses (24-12-2026)
Nothing was moved or deleted. `node Drafts/Round12/clean/clean.js` is the dry run; `clean.js sure`, `film` or `doubt` prints the exact paths, and still moves nothing.

| | files | on disk | in the build |
|---|---|---|---|
| sure | 1,024 | 633 MB | 58.5 MB |
| only the old film or trailer | 321 | 688 MB | 2.4 MB |
| doubtful | 72 | 25 MB | 1.0 MB |
| old code that still holds on ("stuck") | 66 | 0.5 MB | 0 |

## How it was proven
1. **A real build of only Menu and Night** (test build of 13:15, 282 MB): `build-report.txt` is Unity's own list of what went in. `graph.js` follows the guids from the two scenes, Resources and the project settings and finds the same: every asset in that list is reached. Zero differences, apart from one file that Netcode makes during a build.
2. **Resources and sounds go along without being used**, so guids say nothing there. A voice only counts when the night asks for its line. A sound only counts when it hangs on a source, when code that runs says its name (also "Step " + floor, and names kept in the scene such as Heard: Creak).
3. **Code** was followed member by member with the compiler of Unity (`Check/Reach.cs`): from the components in both scenes and prefabs and every RuntimeInitializeOnLoadMethod. For the makers: from night.sh, MenuScene.Build and the film models that the menu shows; rooms that RoomMaker finds by reflection were given by hand.
4. **What stays compiles without what goes**: game code 0 errors, without the sure group and also without the film group. Makers: no new errors (the 28 that this check always gives come from one double name, Volume, because it reads two projects as one). `Check/compiles.sh`.
5. Drafts that are not put in yet were searched for names. What they name is doubtful, not sure.

Not proven: nothing was removed and played. Menu and Night were made again at 13:24, after that build; the guids were followed again in the new ones.

## Where "Castle" came from
Night.unity > `Assets/Settings/LightingData-0.asset` > Hall.unity > `Story.cs` > Session.Go("Castle").
- NightSetup makes Night as a copy of Hall, and the baked light goes along (line 96 of both scenes, the same guid). That light file keeps the guid of the scene it was baked for: Hall (binary, at byte 1585).
- `AssetDatabase.GetDependencies(.., true)` follows that into Hall.unity, and Hall has a Story. A real build does not: Hall.unity, Start and Castle are not in the build report.
- So it was a false alarm. The version of ForFriends.Problem that does not go through other scenes is right.
- Story.cs itself is in Assembly-CSharp.dll, like every script. No component Story stands in Menu or Night and nothing makes one, so that Go can never run.

## Old code that still hangs on to the night
**Runs every frame, does nothing.** All are made by themselves at the start and wait for `NetStage.Now`, which is always null in the night:
| | what it still does |
|---|---|
| Ending/Stay | looks for DinnerTable, BelowGame and EscapeGame at every scene and writes PlayerPrefs "Stay"; Update |
| Guide, PrivateNotes | make a sheet, Update or LateUpdate |
| Pointing | a canvas, 2 lamps that are off, Update. The key Point does nothing in the night |
| Focus | materials, a ring, LateUpdate. The key Focus does nothing in the night (Keys.IsUsed hides both) |
| Heard | on the mixer, Update returns at once; Hunter hears in his own way |
| NpcProp, 3 in Night | LateUpdate; only NpcBody picks them up, and that does not exist any more |
| HuntNet, on Assets/Net/World.prefab | sends a HuntState that never changes, and holds HuntRules (945 lines) |

**Has a use, with an old half:**
- Chapters: the 8 old scenes; writes nothing for Night, because Night is not in the list. Session.Stopped, NetWorld.Carry and Unpack still use it.
- NetWorld: story, friends, hurt, blood, chain, scares. All behind NetStage.Now or Scares.Here, both always null.
- Player: Chain, Hurt and Shoulders are always null. Hud: Carrying, Guestbook, EscapeGame. MenuWindows and MenuAdvert: which old ending was reached last (PlayerPrefs), so whoever finished the old game sees no host in the menu windows.
- DiningDoors: its murmur is muted and the feet are off, but it moves them every frame.
- Static state: StoryLinks, Moments, Threshold, RoomGame, Teller, HuntNet, Endings. All empty in the night; no danger, only weight.

None of these was measured. By reading they cost little: tidiness, not speed.

**Six cuts that together should free most of the 66 stuck files (11,300 lines).** Read from who names whom (full list below), not tried:
1. RoomPuzzleSetup: the switch in Add with the old puzzles. RoomScenery only needs its helpers (Put, Touch, Box, Write, Note, Ground). Frees ArchedGame, BathGame, BentGame, ChairGame, ClockGame, GalleryGame, LibraryGame, ShrinkingGame and their rules.
2. CastleSetup: Build and what only that uses. NightSetup needs PrepareHall, Load, NewDoor, Named and Put. Frees Evening, CastleLamps, CastleVoices, NookRoom, SmallRoomsSetup, TinyRooms.
3. MixerSetup.Unpack: the names of LateCatch.Sounds and DinnerNight.Sounds.
4. Stay: whole file. Frees BelowGame, BelowRules, EscapeGame, EscapeRules.
5. HuntNet off World.prefab, together with a new version number, because the network prefab changes. Frees HuntRules.
6. Arrival: put the 3 helpers that MenuScene uses, such as Stretch, apart from the film. Frees Opening, Drive, Unpacking, Manners, OpeningSound, Score.

## The build now, and what it would win
282 MB on disk (with all old scenes it was 522 MB). Packed by Unity:
| | MB | |
|---|---|---|
| data.unity3d: models, scenes, textures | 80 | packed, 215 MB before |
| resources.resource: all voices | 53 | 1.9 MB of it is ever heard |
| sharedassets: sounds | 42 | 31.4 MB of it is used |
| .NET and game code (Managed, Mono, Burst) | 57 | |
| UnityPlayer and the rest of the engine | 49 | |

- **Sure group out: about 58 MB less, 282 > 224 MB.** Voices 50.6, sounds 7.9. Sound is packed already, so the zip gets smaller by almost the same amount.
- Film group: 2.4 MB more. Doubtful: 1.0 MB.
- Old models, rooms, scenes and code win nothing in the build: they are not in it. They win 1.3 GB in the project.
- Models that are used, before packing: hall 27, portraits 24, dining hall 16, bath house 16, doorways 15, menu 15 (the castle of the film alone 9.7), library 12, bedroom 11, armour 8, players 7, chair room 7, corridor 6, demon 5, rest 26.

## Before anything goes
1. Commit first. 394 new files of the night, not counting their .meta, are in no commit at all.
2. **Voices and lines together.** With only the voices gone, VoiceSound.MakeNew in night.sh makes them all again. lines.json itself has to stay: Lines.All reads it by name.
3. **The mixer of Night holds every sound.** After taking sounds away: `MixerSetup.Refresh()` or `night.sh scene`, before anybody plays. Mixer line 112 asks each sound for its name, and one that is gone stops it there (by reading, not tried).
4. Take the scenes that go out of EditorBuildSettings first: Refresh opens all of them. HallScene.Build puts Start and Hall back.
5. New version number: Shop.Says and ChatRpc send a line by its place in Lines.All. Two games with the same number but other lines say different things.
6. **The film group cannot go yet:** HallScene.Build also makes Start.unity and stops without Assets/Film/Opening.mp4. First take that part out. Castle, Dinner and Arrival are sets of the old trailer; the new trailer only uses Night.
7. Must stay although it looks old: Hall.unity (Night is made from it), Lineup.unity, LightingData-0, "Castle film", "Land film" and the trees (the menu), Hall bounce (HallScene bakes it).
8. AgentScripts that no longer compile after the sure group: TryBelow, TryCellar, TryEscape, TryHome. After the film group also ChainReach, TryDinner, TryLate, TryNight, TryTwo, Outside and Trailer. Outside also makes the trees, castle and land of the menu: only its reviewer lines have to go. everything.sh, first to fourth.sh, round10*.sh, tests*.sh, story-step.sh and whole.sh make or try old scenes.

Again after new parts were put in: `Check/reach.sh`, then `graph.js`, `code.js`, `classify.js`, `unused.js`. clean.js looks up itself whether something needs a file by now.

# FULL LIST
Made by unused.js from list.json. A model is its prefab and its meshes together; 1 to 4 of a sound together.

## SURE: 1024 files, 632.9 MB on disk, 58.5 MB in the build

### models: 386 files, 316.0 MB
- nothing refers to it: Bath bracket (70 kB), Bath flush lever (43 kB), Bath hook (36 kB), Bath pin (90 kB), Bath stream (38 kB), BathHouse basket (3 kB), BathHouse bench (3 kB), BathHouse blockage (3 kB), BathHouse tag (3 kB), Blood ceiling (0.5 MB), Blood hand print (0.3 MB), Blood pool door (0.6 MB), Blood pool small (0.3 MB), Blood smear (0.3 MB), Blood sole (3 kB), Blood tap (0.2 MB), Blood trail corner (0.8 MB), Blood trail straight (1.0 MB), Blood trail up (1.7 MB), Bone (0.1 MB), Castle advert (58 kB), Castle cell (3 kB), Castle peeper (6 kB), Castle pillow (3 kB), Castle sleeper (3 kB), Cellar dress (6.9 MB), Cellar drop (22 kB), Cellar tunnel dress 1 (3.0 MB), Cellar tunnel dress 2 (3.2 MB), Cellar tunnel dress 3 (3.4 MB), Coat over the eyes (0.1 MB), Dining hall sign 1 (3 kB), Dining hall sign 10 (3 kB), Dining hall sign 11 (3 kB), Dining hall sign 12 (3 kB), Dining hall sign 13 (3 kB), Dining hall sign 14 (3 kB), Dining hall sign 15 (3 kB), Dining hall sign 16 (3 kB), Dining hall sign 2 (3 kB), Dining hall sign 3 (3 kB), Dining hall sign 4 (3 kB), Dining hall sign 5 (3 kB), Dining hall sign 6 (3 kB), Dining hall sign 7 (3 kB), Dining hall sign 8 (3 kB), Dining hall sign 9 (3 kB), Dinner board axe (3 kB), Dinner board bell (3 kB), Dinner board candle (3 kB), Dinner board cat (3 kB), Dinner board chest (3 kB), Dinner board crown (3 kB), Dinner board cup (3 kB), Dinner board eye (3 kB), Dinner board feather (3 kB), Dinner board hourglass (3 kB), Dinner board key (3 kB), Dinner board moon (3 kB), Dinner board snake (3 kB), Dinner board sun (3 kB), Dinner board tower (3 kB), Dinner chair (0.5 MB), Dinner lamp (0.5 MB), Dinner lens cap (29 kB), Dinner table (1.4 MB), Dish bird (2.3 MB), Dish fish pie (2.7 MB), Dish jelly castle (2.3 MB), Ending bolt door (0.3 MB), Ending bolt (71 kB), Ending guest 1 (4.8 MB), Ending guest 2 (4.3 MB), Ending guest 3 (4.2 MB), Ending hall (8.1 MB), Ending last door (0.5 MB), Ending mirror (51 kB), Ending napkin (56 kB), Ending painted Pip (4.1 MB), Ending papers (69 kB), Ending sandwich (0.1 MB), Ending small frame (0.2 MB), Ending small table (57 kB), Ending wheel (0.2 MB), Ending wheel post (0.3 MB), Floor candle (1.3 MB), Late guest in the water (7.8 MB), Late guest on skis (7.1 MB), Late guest on the beach (7.8 MB), Name card (3 kB), Old guest book (0.9 MB), Place setting (3 kB), Puzzle bell cord (9 kB), Rib bird cage (2.7 MB), Rooms late guest (24 kB), Rooms needle (0.1 MB), Rooms red book (47 kB), Rooms shadow (14 kB), Rug hatch (11 kB), Rug stain (0.3 MB), Sign Boot iron (1.3 MB), Sign Boot wood (1.3 MB), Sign Crown iron (1.9 MB), Sign Crown wood (1.8 MB), Sign Eye iron (1.6 MB), Sign Eye wood (1.7 MB), Sign Fish iron (1.4 MB), Sign Fish wood (1.3 MB), Sign Hand iron (1.4 MB), Sign Hand wood (1.2 MB), Sign Ladder iron (1.5 MB), Sign Ladder wood (1.7 MB), Sign Moon iron (1.3 MB), Sign Moon wood (1.3 MB), Sign Snake iron (1.3 MB), Sign Snake wood (1.5 MB), Skull (1.1 MB), The bro found (5.2 MB), The bro's chair (0.4 MB), The tourist found (4.1 MB), Tiny cloakroom (9 kB), Tiny closet of watches (9 kB), Tiny coats (3 kB), Tiny dead stairs (9 kB), Tiny dolls (3 kB), Tiny dome (3 kB), Tiny drying room (9 kB), Tiny host shoes (3 kB), Tiny host's room (9 kB), Tiny lid (3 kB), Tiny mouse door (6 kB), Tiny room for two (9 kB), Tiny smaller bedroom (9 kB), Tiny watching room (9 kB), Unmentionable roast (2.7 MB)
- scenes Below; rooms Kitchen: Kitchen blackboard (1.3 MB), Kitchen block (1.7 MB), Kitchen cauldron hand (0.7 MB), Kitchen cauldron (0.5 MB), Kitchen cold door (0.8 MB), Kitchen dumb waiter (0.9 MB), Kitchen grinder (1.4 MB), Kitchen hatch (0.7 MB), Kitchen hook (0.4 MB), Kitchen ice (0.4 MB), Kitchen lamp (0.4 MB), Kitchen (17.5 MB), Kitchen mop (0.3 MB), Kitchen pantry (4.0 MB), Kitchen range (3.1 MB), Kitchen shape (0.9 MB), Kitchen shape shoes (1.3 MB), Kitchen shape wide (0.8 MB), Kitchen sign cold (0.2 MB), Kitchen sign regulars (0.2 MB), Kitchen sign service (0.2 MB), Kitchen strips (88 kB), Kitchen trolley (1.1 MB), Kitchen washing (1.3 MB)
- rooms Kitchen: Kitchen blackboard (3 kB), Kitchen block (6 kB), Kitchen cauldron hand (6 kB), Kitchen cauldron (6 kB), Kitchen cold door (6 kB), Kitchen dumb waiter (6 kB), Kitchen grinder (6 kB), Kitchen hatch (6 kB), Kitchen hook (6 kB), Kitchen ice (3 kB), Kitchen lamp (3 kB), Kitchen mop (3 kB), Kitchen pantry (3 kB), Kitchen range (3 kB), Kitchen shape shoes (6 kB), Kitchen shape wide (6 kB), Kitchen shape (6 kB), Kitchen sign cold (3 kB), Kitchen sign regulars (3 kB), Kitchen sign service (3 kB), Kitchen strips (17 kB), Kitchen trolley (3 kB), Kitchen washing (3 kB), Kitchen (22 kB)
- scenes Below; rooms TortureRoom: TortureRoom blade (0.6 MB), TortureRoom candles (0.2 MB), TortureRoom chair (1.8 MB), TortureRoom desk (1.6 MB), TortureRoom foot plate (0.5 MB), TortureRoom high cage (1.7 MB), TortureRoom lamp (0.6 MB), TortureRoom lever (0.2 MB), TortureRoom lounger (2.5 MB), TortureRoom low cage (1.4 MB), TortureRoom maiden (3.6 MB), TortureRoom (28.1 MB), TortureRoom press (2.6 MB), TortureRoom rack (3.1 MB), TortureRoom sign deep massage (0.2 MB), TortureRoom sign foot care (0.2 MB), TortureRoom sign haircut (0.2 MB), TortureRoom sign quiet time (0.2 MB), TortureRoom sign stretching (0.2 MB), TortureRoom slippers (2.0 MB), TortureRoom stand (0.1 MB), TortureRoom tools (2.0 MB), TortureRoom trolley (2.0 MB)
- rooms TortureRoom: TortureRoom blade (6 kB), TortureRoom candles (3 kB), TortureRoom chair (3 kB), TortureRoom desk (6 kB), TortureRoom foot plate (6 kB), TortureRoom high cage (6 kB), TortureRoom lamp (3 kB), TortureRoom lever (6 kB), TortureRoom lounger (3 kB), TortureRoom low cage (6 kB), TortureRoom maiden (6 kB), TortureRoom press (6 kB), TortureRoom rack (9 kB), TortureRoom sign deep massage (3 kB), TortureRoom sign foot care (3 kB), TortureRoom sign haircut (3 kB), TortureRoom sign quiet time (3 kB), TortureRoom sign stretching (3 kB), TortureRoom slippers (3 kB), TortureRoom stand (3 kB), TortureRoom tools (3 kB), TortureRoom trolley (3 kB), TortureRoom (16 kB)
- rooms Cellar: Cellar barrel (0.5 MB), Cellar camera (0.2 MB), Cellar coat brown (0.6 MB), Cellar coat green (0.6 MB), Cellar coat yellow (0.6 MB), Cellar hooks 1 (0.7 MB), Cellar hooks 2 (0.7 MB), Cellar hooks 3 (0.7 MB), Cellar hooks 4 (0.7 MB), Cellar lectern (0.3 MB), Cellar (39.4 MB), Cellar rack (1.0 MB), Cellar satchel (0.3 MB), Cellar scarf (0.5 MB), Cellar shoes (0.5 MB), Cellar straw (0.8 MB), Cellar suitcase (1.5 MB), Cellar tun (1.2 MB), Cellar umbrella (0.2 MB)
- scenes Below: Blood bare feet (1.2 MB), Blood hands sliding (0.9 MB), Blood pool (0.6 MB), Blood sole (0.2 MB), Blood wall weeping (1.8 MB), Blood (1 kB), Bone pile (5.0 MB), Comfort dress (1.5 MB), Kitchen dress (1.8 MB), Leaking sack (2.4 MB), Tooth collection (3.7 MB)
- scenes Hunt: Hunt camera (0.3 MB), Hunt candle (0.3 MB), Hunt hook (1.3 MB), Hunt key eye (0.4 MB), Hunt key hand (0.3 MB), Hunt key heart (0.3 MB), Hunt key moon (0.3 MB), Hunt key skull (0.5 MB)
- rooms Cellar tunnel: Cellar table (1.1 MB), Cellar tunnel (19.4 MB)
- scenes Below; rooms Kitchen, TortureRoom: Wall torch (0.7 MB)
- rooms Kitchen, TortureRoom: Wall torch (6 kB)

### lines: 9 files, 37 kB
- 0 of 17 lines are said in the night: below.json (3 kB), castle.json (2 kB), rooms2.json (2 kB)
- 0 of 26 lines are said in the night: hunt.json (6 kB)
- 0 of 13 lines are said in the night: cellar.json (2 kB)
- 0 of 115 lines are said in the night: dinner.json (16 kB)
- 0 of 8 lines are said in the night: escape.json (1 kB)
- 0 of 3 lines are said in the night: home.json (1 kB)
- 0 of 23 lines are said in the night: notes.json (4 kB)

### voices: 479 files, 235.2 MB
- lines.json, and nothing that runs asks for these lines: banging.* (0.6 MB), bed.* (0.7 MB), chair.* (1.2 MB), clock.* (0.6 MB), corridor.* (2.5 MB), crouched.* (1.3 MB), dinner.* (0.6 MB), extra.* (10.6 MB), friends.* (1.6 MB), hall.* (1.5 MB), heard.* (2.5 MB), look.* (0.5 MB), lookedunderbed.* (1.4 MB), menu.* (6.5 MB), npc.* (57.6 MB), rangbell.* (1.1 MB), ready.* (0.5 MB), room.* (1.8 MB), rules.* (3.9 MB), scare.* (0.5 MB), sofa.* (0.9 MB), stairs.* (1.2 MB), tie.* (0.3 MB), tight.* (0.6 MB), trieddoor.* (1.3 MB), tugged.* (3.4 MB), waiting.* (1.7 MB), welcome.* (0.5 MB), yours.* (0.5 MB)
- notes.json, and nothing that runs asks for these lines: notes.* (3.9 MB), slip.* (19.8 MB)
- below.json, and nothing that runs asks for these lines: below.* (24.6 MB)
- castle.json, and nothing that runs asks for these lines: castle.* (8.3 MB)
- cellar.json, and nothing that runs asks for these lines: cellar.* (4.8 MB)
- dinner.json, and nothing that runs asks for these lines: dinner.* (52.2 MB)
- escape.json, and nothing that runs asks for these lines: escape.* (2.4 MB)
- its line does not exist any more: gerald.* (1.2 MB)
- home.json, and nothing that runs asks for these lines: home.* (0.7 MB)
- rooms2.json, and nothing that runs asks for these lines: rooms.* (9.5 MB)

### rooms: 8 files, 3.0 MB
- rooms Cellar: Cellar light.asset (0.4 MB), Cellar.prefab (0.5 MB)
- rooms Cellar tunnel: Cellar tunnel light.asset (0.4 MB), Cellar tunnel.prefab (0.2 MB)
- scenes Below; rooms Kitchen: Kitchen light.asset (0.3 MB)
- rooms Kitchen: Kitchen.prefab (0.4 MB)
- scenes Below; rooms TortureRoom: TortureRoom light.asset (0.4 MB)
- rooms TortureRoom: TortureRoom.prefab (0.3 MB)

### scenes: 5 files, 4.5 MB
- not built; only old code goes there: Below.unity (1.4 MB), Cellar.unity (0.7 MB), Escape.unity (0.7 MB), Home.unity (0.7 MB), Hunt.unity (1.0 MB)

### settings: 1 files, 4 kB
- scenes Below: Below.asset (4 kB)

### shaders: 2 files, 10 kB
- scenes Below: Blood.shader (10 kB)
- nothing refers to it: Over.shader (1 kB)

### sounds: 85 files, 73.7 MB
- only in the list of the mixer; no code that runs says its name: Armours rattle (0.4 MB), Barrel knock (0.5 MB), Bell cord (0.8 MB), Blade swings (1.3 MB), Blood drip (0.7 MB), Bolt cutters (0.5 MB), Bolt slides (1.0 MB), Book shuts (0.3 MB), Cage rattles (1.8 MB), Cage swings (2.2 MB), Cauldron (4.4 MB), Chalk writes (1.0 MB), Cold door opens (2.1 MB), Cold door shuts (1.9 MB), Door lock (0.4 MB), Door opens (0.7 MB), Gate bangs open (0.8 MB), Gate chain (0.4 MB), Gate groans (1.1 MB), Gate wheel (0.7 MB), Helmet turns (0.5 MB), Hook rail (0.9 MB), Host behind the door again (1.5 MB), Host behind the door once (0.5 MB), Host behind the door twice (0.9 MB), Host hums (0.4 MB), Host laughs (2.0 MB), Iron maiden shuts (1.1 MB), Lever falls back (1.5 MB), Lever pulled (1.5 MB), Menu click (0.2 MB), Menu hover (56 kB), Menu music (8.8 MB), Music caught (0.7 MB), Music host (7.0 MB), Music lost (1.3 MB), Music safe (8.8 MB), Music won (1.0 MB), Pip shrieks (0.4 MB), Press lands (0.7 MB), Press turns (0.9 MB), Somebody chews (1.6 MB), Steps come down (1.3 MB), Throne scrapes (0.6 MB), Van coughs (0.5 MB), Van door (0.7 MB), Van engine (1.5 MB), Van rolls (2.2 MB), Van starts (0.8 MB), Wet slap (0.7 MB)

### makers: 21 files, 0.3 MB, 5432 lines
- no code that stays names it: BelowSetup.cs (19 kB), CellarSetup.cs (25 kB), CellarTunnel.cs (18 kB), DinnerLay.cs (15 kB), DinnerLook.cs (4 kB), DinnerNightSetup.cs (5 kB), DinnerSetup.cs (13 kB), EndingAdvert.cs (2 kB), EndingModels.cs (20 kB), EndingScene.cs (11 kB), EndingSound.cs (1 kB), EscapeSetup.cs (23 kB), HomeSetup.cs (10 kB), PhotoSets.cs (6 kB), GeraldModel.cs (15 kB), HuntSetup.cs (9 kB), HuntThings.cs (11 kB), CellarDress.cs (31 kB), Gore.cs (69 kB), CatchSound.cs (5 kB), VillainSound.cs (7 kB)

### scripts: 28 files, 0.2 MB, 3471 lines
- no code that stays names it: BelowArrive.cs (1 kB), BelowFriend.cs (1 kB), BelowSeat.cs (1 kB), BelowShow.cs (15 kB), BelowThing.cs (1 kB), BloodSteps.cs (4 kB), CellarArrive.cs (1 kB), CellarBook.cs (3 kB), CellarGame.cs (10 kB), CellarHands.cs (1 kB), CellarMap.cs (6 kB), CellarRules.cs (14 kB), CellarShow.cs (8 kB), CellarState.cs (1 kB), CellarStory.cs (4 kB), CellarThing.cs (1 kB), CellarTunnels.cs (4 kB), CellarWalls.cs (1 kB), CellarWords.cs (1 kB), ChaptersPage.cs (1 kB), Bill.cs (3 kB), Escape.cs (6 kB), EscapeScreen.cs (2 kB), EscapeShow.cs (11 kB), HomeScreen.cs (3 kB), Gerald.cs (10 kB), HuntGame.cs (29 kB), HuntScreen.cs (15 kB)

## ONLY THE OLD FILM OR TRAILER: 321 files, 687.2 MB on disk, 2.4 MB in the build

### film: 1 files, 181.7 MB
- only Start.unity: Opening.mp4 (181.7 MB)

### models: 253 files, 328.9 MB
- used by Dinner, a set of the film or the trailer: Dining hall lit sign 1 (3 kB), Dining hall lit sign 10 (3 kB), Dining hall lit sign 11 (86 kB), Dining hall lit sign 12 (3 kB), Dining hall lit sign 13 (3 kB), Dining hall lit sign 14 (3 kB), Dining hall lit sign 15 (76 kB), Dining hall lit sign 16 (3 kB), Dining hall lit sign 2 (3 kB), Dining hall lit sign 3 (3 kB), Dining hall lit sign 4 (3 kB), Dining hall lit sign 5 (70 kB), Dining hall lit sign 6 (3 kB), Dining hall lit sign 7 (3 kB), Dining hall lit sign 8 (3 kB), Dining hall lit sign 9 (3 kB), Dining hall sign 1 (52 kB), Dining hall sign 10 (45 kB), Dining hall sign 11 (83 kB), Dining hall sign 12 (37 kB), Dining hall sign 13 (43 kB), Dining hall sign 14 (41 kB), Dining hall sign 15 (69 kB), Dining hall sign 16 (50 kB), Dining hall sign 2 (60 kB), Dining hall sign 3 (44 kB), Dining hall sign 4 (54 kB), Dining hall sign 5 (67 kB), Dining hall sign 6 (44 kB), Dining hall sign 7 (45 kB), Dining hall sign 8 (48 kB), Dining hall sign 9 (48 kB), Dinner board axe (33 kB), Dinner board bell (62 kB), Dinner board candle (51 kB), Dinner board cat (0.1 MB), Dinner board chest (51 kB), Dinner board crown (38 kB), Dinner board cup (47 kB), Dinner board eye (0.1 MB), Dinner board feather (37 kB), Dinner board fish (88 kB), Dinner board hourglass (33 kB), Dinner board key (86 kB), Dinner board moon (29 kB), Dinner board snake (40 kB), Dinner board sun (0.2 MB), Dinner board tower (49 kB), Dinner card (3 kB), Dinner fifth place (3 kB), Dinner guest burger (3 kB), Dinner guest camera (3 kB), Dinner guest dumbbell (3 kB), Dinner guest glasses (3 kB), Dinner meat (3 kB), Dinner place candle (3 kB), Dinner red cheeks (3 kB), Dinner soot (3 kB), Name card (25 kB), Place setting (1.6 MB), Puzzle bell cord (2.2 MB), Puzzle photo (3 kB)
- made for the opening; scenes Arrival: 1 The IT nerd film (7.0 MB), 2 The big one film (7.0 MB), 3 The tiny tourist film (6.6 MB), 4 The gym bro film (8.9 MB), Armchair film (2.9 MB), Barrel film (38 kB), Cabinet film (2.8 MB), Candle cluster film (1.3 MB), Cellar hatch film (2.5 MB), Chandelier film (7.5 MB), Cloak lamp film (1.8 MB), Cloak stand film (0.9 MB), Coat rack film (3.8 MB), Cobweb corner film (2.4 MB), Cobweb strands film (2.3 MB), Cobweb wide film (1.9 MB), Crow film (12 kB), Desk bell film (0.6 MB), Dining doors film (3.4 MB), Dust sheet film (2.1 MB), Fireplace film (1.7 MB), Floor lamp film (1.8 MB), Fountain film (0.1 MB), Grandfather clock film (2.9 MB), Grave film (32 kB), Great clock film (6.1 MB), Hall film (87.6 MB), Hall rug film (2.8 MB), Key board film (3.0 MB), Left luggage film (1.0 MB), Low table film (1.1 MB), Luggage pile film (4.0 MB), Luggage trolley film (1.3 MB), Old car blue film (0.3 MB), Old car red film (0.3 MB), Portrait 1 film (3.3 MB), Portrait 2 film (3.2 MB), Portrait 3 film (3.2 MB), Portrait 4 film (3.3 MB), Reception desk film (3.4 MB), Review photo (0.1 MB), Rock film (73 kB), Shoe row film (3.3 MB), Side table film (0.6 MB), Sofa film (3.0 MB), Spider film (1.7 MB), Suitcase black film (0.4 MB), Suitcase brown film (0.4 MB), Suitcase green film (0.4 MB), Suitcase pink film (0.4 MB), Suitcase teal film (0.4 MB), Table lamp film (0.3 MB), The Host film (7.9 MB), Tired plant film (0.4 MB), Torn banner film (2.5 MB), Umbrella stand film (2.0 MB), Van film (1.4 MB), Vase film (1.2 MB), Wall lamp film (1.1 MB)
- used by Castle, a set of the film or the trailer: BathHouse basket (1.8 MB), BathHouse bench (0.2 MB), BathHouse blockage (0.7 MB), BathHouse tag (37 kB), Castle cell (0.1 MB), Castle peeper (1.4 MB), Castle pillow (0.7 MB), Castle sleeper (4.4 MB), Rug hatch (0.2 MB), Tiny cloakroom (0.4 MB), Tiny closet of watches (2.5 MB), Tiny coats (0.1 MB), Tiny dead stairs (0.6 MB), Tiny dolls (0.2 MB), Tiny dome (86 kB), Tiny drying room (1.2 MB), Tiny host shoes (0.2 MB), Tiny host's room (0.3 MB), Tiny lid (27 kB), Tiny mouse door (0.3 MB), Tiny room for two (0.3 MB), Tiny smaller bedroom (0.4 MB), Tiny watching room (0.7 MB)
- made for the opening; nothing refers to it: Dining doors sign film (0.2 MB), Rock film (3 kB), The Reviewer before film (5.7 MB), The Reviewer film (6.1 MB)
- named by the trailer; nothing refers to it: Castle bare wall (3 kB), Door chain (11 kB), Gerald (6.3 MB)
- used by Bent corridor, a set of the film or the trailer: Bent corridor listener (4.1 MB), Bent corridor runner (7 kB)
- named by the trailer; scenes Castle: Castle bare wall (1.0 MB), Door chain (0.4 MB)
- named by the trailer; rooms Bent corridor: Bent corridor (9.0 MB)
- used by Bent corridor runner, a set of the film or the trailer: Bent corridor runner (0.2 MB)
- named by the trailer; scenes Castle; rooms Clock room: Clock room (39.4 MB)
- named by the trailer; rooms Clock room: Clock room (0.2 MB)
- used by Dining hall lit sign 1, a set of the film or the trailer: Dining hall lit sign 1 (57 kB)
- used by Dining hall lit sign 10, a set of the film or the trailer: Dining hall lit sign 10 (44 kB)
- used by Dining hall lit sign 12, a set of the film or the trailer: Dining hall lit sign 12 (43 kB)
- used by Dining hall lit sign 13, a set of the film or the trailer: Dining hall lit sign 13 (45 kB)
- used by Dining hall lit sign 14, a set of the film or the trailer: Dining hall lit sign 14 (41 kB)
- used by Dining hall lit sign 16, a set of the film or the trailer: Dining hall lit sign 16 (49 kB)
- used by Dining hall lit sign 2, a set of the film or the trailer: Dining hall lit sign 2 (61 kB)
- used by Dining hall lit sign 3, a set of the film or the trailer: Dining hall lit sign 3 (44 kB)
- used by Dining hall lit sign 4, a set of the film or the trailer: Dining hall lit sign 4 (54 kB)
- used by Dining hall lit sign 6, a set of the film or the trailer: Dining hall lit sign 6 (42 kB)
- used by Dining hall lit sign 7, a set of the film or the trailer: Dining hall lit sign 7 (49 kB)
- used by Dining hall lit sign 8, a set of the film or the trailer: Dining hall lit sign 8 (48 kB)
- used by Dining hall lit sign 9, a set of the film or the trailer: Dining hall lit sign 9 (48 kB)
- used by Dinner card, a set of the film or the trailer: Dinner card (18 kB)
- used by Dinner fifth place, a set of the film or the trailer: Dinner fifth place (67 kB)
- used by Dinner guest burger, a set of the film or the trailer: Dinner guest burger (43 kB)
- used by Dinner guest camera, a set of the film or the trailer: Dinner guest camera (48 kB)
- used by Dinner guest dumbbell, a set of the film or the trailer: Dinner guest dumbbell (50 kB)
- used by Dinner guest glasses, a set of the film or the trailer: Dinner guest glasses (81 kB)
- used by Dinner meat, a set of the film or the trailer: Dinner meat (96 kB)
- used by Dinner place candle, a set of the film or the trailer: Dinner place candle (30 kB)
- used by Dinner red cheeks, a set of the film or the trailer: Dinner red cheeks (26 kB)
- used by Dinner soot, a set of the film or the trailer: Dinner soot (33 kB)
- used by Puzzle photo, a set of the film or the trailer: Puzzle photo (1.3 MB)
- named by the trailer; scenes Castle; rooms Shrinking corridor: Shrinking corridor (7.6 MB)
- named by the trailer; rooms Shrinking corridor: Shrinking corridor (14 kB)
- scenes Arrival: Sky (1 kB)

### voices: 5 files, 2.0 MB
- lines.json, and nothing that runs asks for these lines: tie.* (0.3 MB), tight.* (0.6 MB)
- castle.json, and nothing that runs asks for these lines: castle.* (0.2 MB)
- dinner.json, and nothing that runs asks for these lines: dinner.* (0.9 MB)

### rooms: 9 files, 103.7 MB
- used by Castle, a set of the film or the trailer: Clock room light.asset (0.4 MB), Hall light.asset (0.4 MB), Shrinking corridor light.asset (0.2 MB), Small rooms.asset (101.6 MB)
- used by Bent corridor, a set of the film or the trailer: Bent corridor light.asset (0.4 MB)
- named by the trailer; rooms Bent corridor: Bent corridor.prefab (0.2 MB)
- named by the trailer; rooms Clock room: Clock room.prefab (0.3 MB)
- named by the trailer; rooms Entrance corridor: Entrance corridor.prefab (0.2 MB)
- named by the trailer; rooms Shrinking corridor: Shrinking corridor.prefab (0.1 MB)

### scenes: 4 files, 28.8 MB
- a set of the trailer: Castle.unity (7.9 MB), Dinner.unity (4.0 MB)
- the opening is recorded in it: Arrival.unity (17.0 MB)
- plays the opening film: Start.unity (18 kB)

### settings: 2 files, 9 kB
- named by the trailer; scenes Arrival: Arrival.asset (5 kB)
- used by Dinner, a set of the film or the trailer: Drowsy.asset (4 kB)

### sounds: 34 files, 41.9 MB
- only the opening or the trailer: Blink (56 kB), Castle moves (2.1 MB), Chain clink (1.0 MB), Chain tied (0.9 MB), Dome lifted (0.6 MB), Door chain (0.4 MB), Door flies open (0.6 MB), Hall door slams (1.1 MB), He comes (0.9 MB), He has you (0.3 MB), He runs (1.4 MB), Host hammers (0.5 MB), Let loose (1.6 MB), Opening voices (12.9 MB), Opening world (12.9 MB), Pen scratches (1.2 MB), Polite cough (0.3 MB), Slab sinks (1.5 MB), Water rises (1.6 MB)

### makers: 7 files, 58 kB, 1143 lines
- only for the opening or the trailer: Reviewer.cs (12 kB), TrailerActor.cs (8 kB), TrailerFilm.cs (7 kB), TrailerPlan.cs (2 kB), TrailerSet.cs (4 kB), TrailerSound.cs (14 kB), TrailerStage.cs (10 kB)

### scripts: 6 files, 77 kB, 1742 lines
- only for the opening or the trailer: Dinner.cs (35 kB), DinnerBodies.cs (6 kB), DinnerMate.cs (6 kB), DinnerScreen.cs (9 kB), DinnerShow.cs (18 kB)
- stands in Dinner: DinnerPoses.cs (3 kB)

## DOUBTFUL: 72 files, 25.4 MB on disk, 1.1 MB in the build

### models: 31 files, 16.7 MB
- made or named by Hideouts, that also makes things of the night; nothing refers to it: Hideout coat (78 kB), Hideout hatch (77 kB), Hideout ledge (56 kB), Hideout pew (0.1 MB)
- made or named by RoomProps, that also makes things of the night; nothing refers to it: Rooms cord (36 kB), Rooms crate (0.3 MB), Rooms plug (45 kB), Rooms sheet of water (38 kB)
- used by Rooms sheet of water, which is doubtful: BathHouse water (1 kB)
- made or named by DiningPortal, that also makes things of the night; scenes Dinner: Dining doors sign (0.3 MB)
- named in Drafts/Round11/light-rooms, not put in yet; scenes Dinner: Dinner dust (6.5 MB)
- made or named by Library, that also makes things of the night; scenes Castle, Dinner: Dome (1.6 MB)
- made or named by Library, that also makes things of the night; scenes Dinner: Dome (6 kB)
- made or named by RoomProps, that also makes things of the night; scenes Castle: Rooms herbs (1.0 MB)
- named in Drafts/Round11/light-rooms, not put in yet; scenes Castle: Rug (5.4 MB)
- named in Drafts/Round11/light-rooms, not put in yet; nothing refers to it: Rug (6 kB)
- named in Drafts/Round12/events, not put in yet; nothing refers to it: Secret note (53 kB)
- made or named by DiningHall, that also makes things of the night; nothing refers to it: Sideboard (1.1 MB)

### lines: 1 files, 29 kB
- 0 of 201 lines are said in the night; Lines.All reads it by name, so the file must exist: lines.json (29 kB)

### settings: 5 files, 7 kB
- nothing refers to it: Ending screen.mat (2 kB), Escape sky.mat (1 kB), Home sky.mat (1 kB), NetTest.asset (2 kB), Solo.asset (2 kB)

### shaders: 1 files, 9 kB
- used by BathHouse water, which is doubtful: Water.shader (9 kB)

### sounds: 18 files, 8.4 MB
- asked by ScareShow, which is in neither scene: Canvas creaks (0.4 MB), Chandelier drops (0.8 MB), Door slams (0.5 MB), Host close (1.9 MB)
- named in Drafts/Round11/mix2: Press comes down (1.1 MB), Saw (0.9 MB)
- asked by Guestbook, which is in neither scene: Dust trickle (0.8 MB)
- named in Drafts/Round11/finale: Paper rustles (1.0 MB)
- asked by Carrying, which is in neither scene: Plate (0.9 MB)

### makers: 12 files, 0.3 MB, 5547 lines
- named in Cellar, which is doubtful: CellarThings.cs (16 kB)
- nothing starts it, but it names things that stay: Bed, Candle cluster, Cellar bucket, Cobweb corner, Cobweb strands: Cellar.cs (76 kB)
- nothing starts it, but it names things that stay: Hall: Kitchen.cs (64 kB)
- nothing starts it, but it names things that stay: Hall, Bell, Rack wheel: TortureRoom.cs (66 kB)
- nothing starts it, but it makes Assets/Resources/Passage.prefab, that stays: PassageSetup.cs (1 kB)
- nothing starts it, but it names things that stay: Wood knock, Shoe pat, Cloth slides, Breath behind: ScareSound.cs (3 kB)
- nothing starts it, but it names things that stay: Clock strike, Clock gears, Clock laugh: ClockSound.cs (10 kB)
- nothing starts it, but it names things that stay: Dinner murmur: DinnerSound.cs (2 kB)
- nothing starts it, but it names things that stay: Hall air, Hall clock, Hall door, Creak 1, Creak 2: HallSound.cs (17 kB)
- nothing starts it, but it names things that stay: Music calm, Music curious, Music afraid, Music hunted: Music.cs (18 kB)
- nothing starts it, but it names things that stay: Room kitchen, Air yard, Air van, Lid shuts, Lid opens: NightSound.cs (22 kB)
- nothing starts it, but it names things that stay: Vent lid, Rug lifted, Crate pushed, Sideboard pushed, Cutlery: ThingSound.cs (18 kB)

### scripts: 4 files, 17 kB, 381 lines
- named in Home, which is doubtful: HomeGame.cs (3 kB), HomeShow.cs (9 kB)
- the draft Round11/finale/Assets/Scripts/Night/GreatDoor.cs names Home: Home.cs (2 kB)
- named in HomeShow, which is doubtful: HostHands.cs (3 kB)

## CODE THAT DOES NOTHING BUT STILL HOLDS ON: 66 files, 0.5 MB on disk, 1 kB in the build

### makers: 14 files, 0.2 MB, 2636 lines
- AgentScripts/Interior.cs: PuzzleThings.cs (22 kB), Signs.cs (8 kB), Tableware.cs (14 kB)
- named (BathProps) in RoomPuzzleSetup: BathProps.cs (3 kB)
- named (CastleThings) in CastleSetup: CastleThings.cs (8 kB)
- named (CatchSetup) in CastleSetup: CatchSetup.cs (2 kB)
- named (MeshPile) in SmallRoomsSetup: MeshPile.cs (6 kB)
- named (TinyRoom) in SmallRoomsSetup: TinyRoom.cs (2 kB)
- named (TinyRooms) in SmallRoomsSetup: TinyRoomModels.cs (37 kB)
- named (TinyRooms.All) in SmallRoomsSetup: TinyRooms.cs (9 kB)
- named (RoomThings) in RoomPuzzleSetup: RoomThings.cs (5 kB)
- named (SmallRoomsSetup) in CastleSetup: SmallRoomsSetup.cs (23 kB)
- named (OpeningSound) in Arrival: OpeningSound.cs (8 kB)
- named (Score) in OpeningSound: Score.cs (8 kB)

### scripts: 52 files, 0.4 MB, 8712 lines
- named (ArchedGame) in RoomPuzzleSetup: ArchedGame.cs (6 kB)
- named (BathGame) in RoomPuzzleSetup: BathGame.cs (17 kB)
- named (BathState) in BathGame: BathRules.cs (6 kB)
- named (Below) in BelowGame: Below.cs (4 kB)
- named (BelowGame) in Stay: BelowGame.cs (12 kB)
- named (IBelowWorld) in BelowGame: BelowRules.cs (23 kB)
- named (BelowState) in Stay: BelowState.cs (9 kB)
- named (BentGame) in RoomPuzzleSetup: BentGame.cs (6 kB)
- named (Carried) in Chapters: Carried.cs (1 kB)
- named (CastleLamps) in CastleSetup: CastleLamps.cs (1 kB)
- named (CastleVoices.RoomVents) in CastleSetup: CastleVoices.cs (1 kB)
- named (ChairGame) in RoomPuzzleSetup: ChairGame.cs (13 kB)
- named (ChairRules) in RoomPuzzleSetup: ChairRules.cs (4 kB)
- named (ClockGame) in RoomPuzzleSetup: ClockGame.cs (13 kB)
- named (ClockRules) in Clockwork: ClockRules.cs (5 kB)
- named (DinnerLaugh) in DinnerNight: DinnerLaugh.cs (2 kB)
- named (DinnerNight) in MixerSetup: DinnerNight.cs (16 kB)
- named (DinnerThing) in DinnerTable: DinnerThing.cs (1 kB)
- named (Discovery) in SmallRoomsSetup: Discovery.cs (2 kB)
- named (Drive) in Arrival: Drive.cs (2 kB)
- named (ComputerBody) in EscapeGame: ComputerBody.cs (4 kB)
- named (EscapeState) in EscapeGame: EscapeRules.cs (10 kB)
- named (EscapeSpot) in EscapeGame: EscapeSpot.cs (1 kB)
- named (PhotoStudio) in PipCamera: PhotoStudio.cs (2 kB)
- named (PipCamera) in EscapeGame: PipCamera.cs (4 kB)
- named (Sitting) in EscapeGame: Sitting.cs (2 kB)
- named (Evening) in CastleSetup: Evening.cs (10 kB)
- named (GalleryGame) in RoomPuzzleSetup: GalleryGame.cs (16 kB)
- named (GalleryRules) in RoomPuzzleSetup: GalleryRules.cs (5 kB)
- named (HostChair) in CastleSetup: HostChair.cs (1 kB)
- named (HostSpot) in Evening: HostSpots.cs (4 kB)
- named (HuntState) in HuntNet: HuntRules.cs (39 kB)
- named (Intro) in HallScene: Intro.cs (3 kB)
- named (LibraryGame) in RoomPuzzleSetup: LibraryGame.cs (26 kB)
- named (LibraryRules) in RoomPuzzleSetup: LibraryRules.cs (6 kB)
- named (LiftRug) in CastleSetup: LiftRug.cs (2 kB)
- named (Manners) in Arrival: Manners.cs (3 kB)
- named (Moment) in Album: Moment.cs (1 kB)
- named (NookRoom) in CastleSetup: NookRoom.cs (5 kB)
- named (Opening) in Arrival: Opening.cs (12 kB)
- named (RoomLinks) in Moving: RoomPuzzle.cs (1 kB)
- named (CatchNet) in LateCatch: CatchNet.cs (5 kB)
- named (CatchWay) in LateCatch: CatchWay.cs (1 kB)
- named (LateCatch) in MixerSetup: LateCatch.cs (29 kB)
- named (TornDoor) in RoomPuzzleSetup: TornDoor.cs (2 kB)
- named (ShrinkingGame) in RoomPuzzleSetup: ShrinkingGame.cs (4 kB)
- named (SmallRooms) in NoteWatch: SmallRooms.cs (10 kB)
- named (Turning) in Arrival: Turning.cs (1 kB)
- named (Unpacking) in Plan: Unpacking.cs (8 kB)
- named (WakeUp) in CastleSetup: WakeUp.cs (1 kB)
- named (Walk) in Plan: Walk.cs (1 kB)
- named (Watching) in Evening: Watching.cs (6 kB)
