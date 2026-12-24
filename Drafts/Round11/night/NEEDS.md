# night: needs
## Order
1. castle, net and loot go along: `Ring.Deal`, `House.Bring`, `Crew.View` come from them; night alone does not compile. `check.sh night castle net loot` (on Base): all blocks fit; the 3 errors left are all in castle's NightSetup.cs, for `HunterSetup`, `GeraldSetup` and `NightScares` of parts that were not in that run.
2. `FIXES.md` (Midnight, Player, Menu, MenuPlank, Pause, Bedroom.cs, CastleSetup.Put public).
3. Make the bedroom things again (`Bedroom.Things`: new are "Night drawer", "Night desk drawer", "Night box", "Night ropes 0" to "3", "Night scratches"; "Bedroom bed" gets stains), then the room, then the scene.

## For the scene builder (castle)
- `NightBegin.Add(house, crew);` in `NightSetup.Build`, after the doors, the crew and `The Demon` (DemonLook) are in the scene and before `CheapShadows.Scene`. It throws when there is no DemonLook.
- `Night`: `Bedroom`, `DoorOut`, `Free`: already filled in by NightSetup.
- `Assets/Resources/Parts/night.json` goes along.

## WANTS
- hunter: during `NightPhase.Stare` NightStare moves DemonLook, switches it on, and switches it OFF when the phase ends. Hunter must not touch it in Locked and Stare (so do not use HunterRules.Stare), and has to switch it on again when he appears in Out.
- hunter: when the scare is over give `Mine.HasControl = true` back, also for whoever is tied: `Player.IsTied` and `Seated` do the rest. `Night.Now.Tie(body)` is all it takes; NightTied brings the body to the bed.

## CHOICES
- He stands at the end of the clock on the floor (5, 0, 8.1) and leaves through the red doors: the only dark door he reaches within 5 s. That makes about 6 m/s.
- Everybody is put 4.5 m left of the middle for the stare: the reception desk stands right in front of the bedroom door.
- Under the bed is a crate that is pulled out, so nobody has to crouch.
- The clock strikes once for every minute, twelve in the last. The bedroom keeps its light.
- Opening the door and shutting it without going out does not end the night.
- Saving in the middle of a night: you go on at Home of that same night.
- LiftRug, HostActor and Unpacking are not used: KeySpot does the rug too, HostActor needs the old Story, Unpacking is only a scene of the film. EyesCover takes 2 s, so the stare has a short black of its own.
- What you sell and buy at Home is kept the next time somebody enters the bedroom or a night ends. Stop before that, and both the loot and the old money are back.
- How to play (`HowPages.cs`, a whole new file on the same path) has 17 pages for the new game. Gone: the chain, pointing, the lens, the suitcase, sitting on shoulders, the guest book, papers, hurt, the chair, changing doors.
- techniques.md, read and used: 8 (a clock that is heard, other sounds make room), 10 (what you must know is in the world, the view narrows). One web search on clocks in horror: a stroke per minute and lights that go out instead of a counter, as it was. Left out: 7 and 9, nothing here moves by physics. Nothing is marked [in], because that file is outside this folder and nothing has run.

## NOT proven
- Nothing has run in Unity. Only the rules were simulated (`Check/Sim/run.sh`); the models were drawn outside Unity (`Check/Models/draw.sh`), the stare as a still of the hall with the old host.
- Two computers; the reach of the hands on the six places; how the tied body looks with its arms from Gait; the clock and the lamps together with Unease and LampShadows.
- Saving with loot: `Check/Save/run.sh` keeps and gives back 100,000 evenings with the real `Bags.Keep`, `BagRules` and `NightRules`: all that lay in the bedroom or belongs to Gerald comes back, once. Not tried: Unity's own JsonUtility, PlayerPrefs, and `NightSave` and `Bags.GiveBack` themselves.
- The ropes are 1,232 triangles each (were 3,136), the scratches 2,736.
- ChaptersPage still tells about the old game; the menu no longer opens it. The pages of How to play were drawn outside Unity (`Check/Pages/draw.sh`), not seen on the sheet itself.
