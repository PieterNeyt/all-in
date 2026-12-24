# Light of the nights: look, measure, tune
Copy `look/AgentScripts/*` to `AgentScripts/`. Nothing goes in Assets. The scene Night and the part `tests` (NightHands.cs) have to be in. Keep the Game view in front.

| Command | What |
|---|---|
| `bash AgentScripts/night-look.sh` | all: eight rooms, shop, demon, scare. 62 pictures, 11 sheets |
| `bash AgentScripts/night-look.sh library` | one of them; also `shop`, `demon`, `scare` or a part of the name of a room |
| `bash AgentScripts/night-look.sh library 5` | the pictures of the last minute with 5 seconds left; without it 20 (then 9 of 12 parts of the lamps are out) |
| `bash AgentScripts/night-look.sh lamps [Library]` | every lamp with file and line, as Assets is now. Does not touch Unity |
| `bash Drafts/Round11/look/check.sh` | compiles it outside Unity |

Out: `Temp/Shots/look.txt` (the table), `Temp/Shots/sheet look_<subject>.png` (left the beginning, right the last minute; yellow words = marked), `Temp/Shots/look_*.png`.

## Tuning in four steps
1. Run it, look at the sheets. Below each room the table names its lamps with their strength at that moment, and which one throws a shadow.
2. Change the strength (list below). In a part of Round11, not in Assets: merge.js refuses files that were changed by hand. The numbers below are lines of Merged; `lamps` gives those of Assets.
3. Put it in, then `unity command --project-path . script eval --timeout 580 'return RoomMaker.Make("Library", false);'` (false: no new models, only places, lamps and the bounced light) and `bash AgentScripts/night.sh scene`. For the hall: `bash AgentScripts/night.sh hall`.
4. `bash AgentScripts/night-look.sh library`

Change the strength and leave the reach alone: within 0.4 of the reach of a lamp the hunter sees somebody as well lit (HunterCastle.cs:9).

## Bounds
In percent of white as the screen shows it. Measured in the same way on ten rooms of the present castle (`Temp/Shots/castle_*.png`) and pictures of the game in `Drafts/Round10/boek/beelden`.

| | beginning | last minute | measured |
|---|---|---|---|
| median | 4 to 22 | 1.5 to 12 | castle 4.5 (clock room, very dark and still readable) to 19; hall 17 to 23; the old pink chair room 31 to 36 is too bright to scare; cellar 1.2 and cellar stairs 0 cannot be played |
| light (90% is darker) | at least 18 | at least 10 | castle 19 to 55; cellar 13, cellar stairs 3 |
| black (no colour above 5 of 255) | at most 35% | at most 50% | castle 1 to 34%; cellar 50%, cellar stairs 80% |
| blown out (a colour from 250 of 255) | at most 1% | same | castle 0 to 0.9% |
| last against beginning | | median at most 0.75 of it | a guess: otherwise nobody sees that time is up. Not for the bedroom, whose lamps stay on |
| him or Gerald: `middle`, a fifth of the width and a third of the height | 8 to 55 | same | the host in the library 12, in the scare 26 to 53, in the dark 4.5. The background counts too: look at the picture |
| frame at 1.8 s of the scare | at least 99% black | | DemonScare.Black is 1.74 s |
| processor or graphics card | at most 16.7 ms | same | the aim of 120 fps is 8.3 ms; the hall took 35 |
| shadow lamps | at most 3 | same | LampShadows.cs:6 |

The bounds for the last minute are my proposal: there were no pictures of a room with its lamps out. They stand together at the top of NightLook.cs (`Start`, `Last`, `Face`).

## How it looks
- The camera of the game with its own effects, 1600 x 900 whatever the size of the window, without what is written on the screen. Eyes at 1.6 m for everybody.
- The night stays in its first phase, so the clock only stands where the tool puts it and nothing is kept in the saved game. The hunter is off, the three locks are gone, all doors are shut: with an open door it costs more than the table says.
- "Door": 1.4 m inside the door to the hall. "Middle": the free floor nearest to the middle, looking where the room is longest. "Hide": 1.4 to 2.6 m from a hiding place, cupboards first. The hall and the bedroom have none: there it is the look back from another door.
- The demon stands in the arched corridor, first four times in the light of the beginning, then in the light there really is at that danger (at 1 every lamp is out). The scare begins at danger 0.5, from 1.2 m.
- Milliseconds are the middle of 20 frames in the editor: good to compare rooms, higher than in the exe. Triangles and draws are those of the Stats window, shadows included.
- "Brightness of the player" in the first line of the table has to be 0.

## Numbers for everything at once (Merged/Assets)
| What | Where |
|---|---|
| exposure of all rooms, 0.7 | Editor/HallScene.cs:253 |
| the least light in corners | Editor/HallScene.cs:234-236 |
| mist, 0.012 | Editor/HallScene.cs:226 |
| how much bounced light goes with the last stroke, 0.93 | Scripts/Midnight.cs:16 |
| when the lamps begin to go out, 60 s | Scripts/Night/DialRules.cs:8 |
| Gerald's lantern: reach 3.2, strength 1.6 | Editor/GeraldSetup.cs:121 |
| lamp of the scare: 0.35 before the scream, 1.5 after | Scripts/Night/DemonScare.cs:23 (reach 2.2: Editor/Models/Demon.cs:117) |
| torch, 14 | Scripts/Night/Tools.cs:34 |

Exposure, mist and everything of the hall: `night.sh hall`. Gerald: `night.sh scene`. Demon.cs: make the demon again. The rest is only code.

## Lamps per room
After the name: colour and place, reach, then **strength** (the last number before `true`, the angle or the end; in the hall the last number before the colour). `true` = may throw a shadow.
The bedroom's "Fill", the library's "Bounced light" and the gallery's "Fill moon" do nothing: RoomMaker.IsFill leaves them out, also of the bounced light.
```
-- HallPlaces
HallPlaces.cs:80  "Dining light", parent, V(12f, 3.9f, 8f), 5f, 1.4f, Ember
HallPlaces.cs:81  "Dining light", parent, V(12.3f, 0.25f, 8f), 5f, 1f, Ember
HallPlaces.cs:89  "Lamp light", parent, V(-9.6f, 1.75f, 2.1f), 7.5f, 16f, Candle
HallPlaces.cs:94  "Fire light", parent, V(-11.7f, 0.9f, 15f), 8f, 22f, Ember
HallPlaces.cs:107  "Lamp light", parent, V(9.8f, 1.75f, 2.3f), 7.5f, 16f, Candle
HallPlaces.cs:115  "Clock light", parent, V(11.6f, 2.6f, 14.6f), 4f, 5f, Candle
HallPlaces.cs:128  "Wall light", parent, V(side * 12.4f, 2.2f, z), 5f, 5f, Candle
HallPlaces.cs:131  "Wall light", parent, V(side * 4f, Upstairs + 2.2f, 26.3f), 5.5f, 6f, Candle
HallPlaces.cs:132  "Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 9f, 22f, Amber
HallPlaces.cs:137  "Cloak light", parent, V(0f, 2.75f, 24.6f), 8f, 24f, new Color(1f, 0.72f, 0.38f
HallPlaces.cs:138  "Shelf light", parent, V(5.4f, 2.6f, 25.2f), 4f, 4f, Candle
HallPlaces.cs:141  "Great clock light", parent, V(0f, 7.2f, 23.6f), 7f, 12f, Candle
HallPlaces.cs:147  "Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 4f, 4f, Candle
HallPlaces.cs:149  "Candle light", parent, V(side * 5.9f, 0.8f, 12.3f), 4f, 4f, Candle
HallPlaces.cs:150  "Lantern light", parent, Hall.FootPost(side) + V(-side * 0.35f, Hall.LanternHeight, -0.35f), 4f, 3f, Candle
HallPlaces.cs:159  "Lamp light", parent, V(-2.75f, Upstairs + 1.15f, 26.2f), 5f, 6f, Candle
HallPlaces.cs:163  "Moon window", parent, V(side * 12f, Upstairs + 2.2f, z), 4f, 5f, Moon
HallPlaces.cs:199  "Moon", parent, V(side * 7.7f, 10.2f, 0.7f), 30f, 190f, Moon
HallPlaces.cs:205  "Chandelier light", parent, V(0f, 8.3f, 9f), 24f, 150f, Candle
-- Bedroom
Models/Bedroom.cs:70  "Moon", "#a9c4ff", new Vector3(-6.2f, 2.9f, 3.12f), 13f, 26f, true, 130f, new Vector3(0f, 0.6f, 0.8f
Models/Bedroom.cs:71  "Desk", "#ffb765", new Vector3(3.6f, 1.3f, 3.95f), 3.2f, 5f
Models/Bedroom.cs:72  "Fire", "#ff8a3c", new Vector3(4.6f, 0.6f, 2.55f), 8f, 14f, true
Models/Bedroom.cs:73  "Lantern", "#ffb27a", new Vector3(2.4f, 2f, -1.3f), 9f, 22f
Models/Bedroom.cs:74  "Candle", "#ffb45e", new Vector3(-2f, 1.05f, 4.1f), 3f, 4f
Models/Bedroom.cs:75  "Washing", "#d8e6b0", new Vector3(-3.9f, 2.1f, -4.1f), 6f, 9f
Models/Bedroom.cs:76  "Fill", "#5a6a9c", new Vector3(0f, 4.6f, 0f), 11f, 0.8f   << DOES NOTHING: fill lamps are left out
-- Corridors
Models/Corridors.cs:225  "Wall light " + (i + 1), "#e8772c", V(b.side * 1.45f, 2.35f, b.z), 4.2f, 4.2f
Models/Corridors.cs:226  "Candle light " + (i + 1), "#f08a3a", V(b.side * 1.7f, 1.5f, b.z), 2.8f, 1.5f
Models/Corridors.cs:227  "Moon", "#6c9fa6", V(0.6f, 3.6f, 7f), 7.5f, 10f, true) }).ToArray(
-- Library
Models/Library.cs:79  "Moon shaft", "#9db4dc", V(0f, 12.2f, 0f), 17f, 520f, true, 130f, V(0f, 0f, 0f
Models/Library.cs:81  "Table light right", "#ffc67e", V(TableAt, TableHigh + 0.36f, -TableAt), 7f, 13f
Models/Library.cs:82  "Table light left", "#ffb066", V(-TableAt, TableHigh + 0.36f, -TableAt), 6f, 6f
Models/Library.cs:84  "Nook candle", "#ffa24a", On(SecretWall, 10.7f, -0.75f, 1.3f), 7f, 9f, true
Models/Library.cs:85  "Shelf light", "#ffbe74", On(ShelfLight.wall, 7.4f, ShelfLight.u, 2.5f), 7f, 9f
Models/Library.cs:86  "Gallery light", "#ffbe74", On(GalleryLight.wall, 7.4f, GalleryLight.u, Upstairs + 2.2f), 8f, 11f
Models/Library.cs:87  "Bounced light", "#6a6d72", V(0f, 5.8f, 0f), 14f, 7f   << DOES NOTHING: fill lamps are left out
-- BathHouse
Models/BathHouse.cs:122  "Skylight", "#a3b89c", V(0f, 6f, 0f), 13f, 52f, true, 140f, V(0f, 0f, 0f
Models/BathHouse.cs:123  "Lantern", "#e8843a", V(-SideX + 0.6f, 2.1f, LanternZ), 6.5f, 9f
Models/BathHouse.cs:124  "Fire", "#e0501c", V(BoilerX + 1f, 0.45f, BoilerZ), 3f, 1.5f
-- ChairRoom
Models/ChairRoom.cs:106  "Bare lamp", "#ffb56a", LampAt + Vector3.down * (LampLength + 0.12f), 12f, 24f, true, 150f, LampAt + Vector3.down * 9f
Models/ChairRoom.cs:107  "Clean chair spot", "#f4e6cc", SpotAt, 11f, 90f, true, 24f, CleanAt + Vector3.up * 0.5f
Models/ChairRoom.cs:108  "Window", "#7f92bd", V(0f, 4.3f, 6.4f), 10f, 12f
-- PortraitGallery
Models/PortraitGallery.cs:51  "Moon 1", "#86a0c8", V(1.2f, 7.7f, -5.5f), 14f, 20f, true, 96f, V(0f, 0f, -5.5f
Models/PortraitGallery.cs:52  "Moon 2", "#86a0c8", V(-1.2f, 7.7f, 5.5f), 14f, 20f, true, 96f, V(0f, 0f, 5.5f
Models/PortraitGallery.cs:53  "Fill moon", "#7d94d6", V(0f, 6.4f, 0f), 15f, 22f   << DOES NOTHING: fill lamps are left out
Models/PortraitGallery.cs:54  "Frame light", "#ffc887", V(2.45f, 3.05f, 0f), 4.5f, 4.5f
Models/PortraitGallery.cs:55  "Wall light 1", "#e8772c", V(2.8f, 2.35f, -5.55f), 4.4f, 4f
Models/PortraitGallery.cs:56  "Wall light 2", "#e8772c", V(2.8f, 2.35f, 5.55f), 4.4f, 4f
Models/PortraitGallery.cs:57  "Wall light 3", "#e8772c", V(-2.8f, 2.35f, -5.55f), 4.4f, 4f
Models/PortraitGallery.cs:58  "Wall light 4", "#e8772c", V(-2.8f, 2.35f, 5.55f), 4.4f, 4f
Models/PortraitGallery.cs:59  "Candle light", "#e8772c", V(2f, 0.8f, 9.75f), 3.6f, 2.2f
-- DiningHall
Models/DiningHall.cs:115  "Chandelier", "#d98a4a", V(0f, 4.75f, TableZ), 15f, 44f
Models/DiningHall.cs:116  "Moon behind the host", "#8098bc", V(0f, 4.6f, 14.6f), 13f, 26f, true, 110f, V(0f, 0.8f, 6f
Models/DiningHall.cs:117  "Fire 1", "#e2491a", V(-4.25f, 1.35f, -10f), 7.5f, 19f
Models/DiningHall.cs:118  "Fire 2", "#e2491a", V(4.25f, 1.35f, -10f), 7.5f, 19f
Models/DiningHall.cs:119  "Fire 3", "#e2491a", V(-4.25f, 1.35f, 7.6f), 7.5f, 19f
Models/DiningHall.cs:120  "Fire 4", "#e2491a", V(4.25f, 1.35f, 7.6f), 7.5f, 19f
Models/DiningHall.cs:121  "Moon left", "#7288a8", V(-6.7f, 4.2f, 1f), 9f, 12f
Models/DiningHall.cs:122  "Moon right", "#7288a8", V(6.7f, 4.2f, -2.2f), 9f, 12f
```

## Not proven
Nothing ran in Unity. Proven outside: it compiles against all parts of parts.txt, the sheets are made right (with other pictures), the bounds are measured with the same sums. Most likely to need a look the first time: whether the Game view draws while the script runs (it says so when not), and whether the graphics card gives its time in the editor (otherwise a `-`).
