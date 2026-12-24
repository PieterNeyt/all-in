# events, loot2 and crypt on top of build 2

## 1. Put it in
Order: everything of `Drafts/Round11/parts2.txt`, then `../Round12/events`, `../Round12/loot2`, `../Round12/crypt`. Each time `FIXES.md` first, then its `Assets`. Another order does not fit: loot2 changes a loop that events writes.

Then copy `together/AgentScripts/*` over `AgentScripts/`: `night.sh` (3 sounds and the crypt), `NightLook.cs`, `NightCost.cs`, `night-look.sh` (room 10, that has no door to the hall). Made from the files of 24-12 14:06: look at the difference first when they changed since.

## 2. Make, in this order
When build 2 is made already, only this:

```
UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Lineup.unity"); return "lineup";
LootModels.All(); return "loot";
return GeraldSetup.Models();
return ThunderSound.Make();
return OddSound.Make();
return CryptSound.Make();
return VoiceSound.MakeNew();
return RoomMaker.Make("Crypt", true);
return NightSetup.Build();
```
- `VoiceSound.MakeNew`: 18 new lines of Gerald.
- `RoomMaker.Make` makes the things of the crypt too. The hideouts and doorways have to be there (`Hideouts.All`, `Shared.Doorway`), as after every build.
- `NightSetup.Build` last: it collects all sounds for the mixer, adds the events and hangs the rope.
- No other room, not the hall, no shared model. Or everything at once: `bash AgentScripts/night.sh models`.

Then: `night-loop.sh`, `night-loop.sh rooms` (goes through the crypt by itself), `night-tools.sh`, `night-look.sh crypt`.

## 3. What was changed to make them fit
- **Gerald threw an exception** as soon as somebody sold an egg, mask, heart or coffin, or bought a rope or bell: `Lines.ByTrigger` wants a line. Added, 3 for each.
- **Coffin**: what lies somewhere followed from who was playing at that moment, so two computers could disagree on what the guest wants. Now everybody draws the same, and only who lays it puts a skeleton there for one player.
- **Older saves**: the free rooms are opened again on CONTINUE, so the crypt is open. `Other` is set to -1. What still lay in the basket gets its ordinary price.
- **Praise of Gerald** counts what he really pays (a grown egg, a broken one).
- **Crypt 8 pieces instead of 12** (47 coins, was 71). It paid twice as much for a minute as any other free room and as much as the dining hall behind its lock.
- With 8 pieces it can be the full room or the room of the guest, like the others. One large piece at most, as everywhere.

## 4. Read together, no change needed
- Thunder: he is deaf, also for the bells, his heart and the knocking coffin. The sleepers still hold their breath when he is near, that goes by where he is.
- The full room in the crypt: he begins inside, and nobody snores.
- No event before night 3, so the trials of one and two nights are as before. `night-exe.sh` plays three: night 3 can have one.
- 9 rooms: the light shader takes the 8 nearest, as it is meant.

## 5. Money (`bash Check/sim.sh`, 150 to 200 groups each)
Nights until the front door, opening every room first, and going for the dynamite at once:

| players | without crypt and events | with the three | dynamite at once | with `prices/FIXES.md` | and dynamite at once |
|---|---|---|---|---|---|
| 1 | 13.2 | 11.2 | 5.6 | 7.0 | 5.6 |
| 2 | | 6.8 | 3.8 | 7.0 | 5.9 |
| 3 | | 5.5 | 3.3 | 7.4 | 6.5 |
| 4 | 5.6 | 4.9 | 3.0 | 7.8 | 6.9 |

Four people can be out after three nights and never need a locked room. Paying by the head (dynamite 100, spell 15, welder 25, crowbar 35 for each player, horn 10) makes it seven to eight nights for any number.
`prices/FIXES.md` does that, but is **left out**: 100 for the dynamite was a decision of the team. After a yes: put it in last, then `GeraldSetup.Models()` and `NightSetup.Build()`.
In the simulation nobody carries a coffin, lets the egg grow or is hunted for the heart, and people walk into a cord one in ten times they look for something: my guess.

## 6. Not proven
- Nothing ran in Unity and nothing over a line with two computers. Everything together compiles with 0 errors (`check.sh`, 24-12, with parts2.txt of that moment).
- The coffin goes through walls and door posts, and through a door that shuts between the two. Further apart than 2.1 m it falls. Not made better: it needs trying with two people first.
- Reading an older save was read in the code, not tried.
- Everybody needs the same build: an older one does not know the room, the things and the events.
