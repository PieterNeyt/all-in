# loot2: goes in after events, see ../together/NEEDS.md
Six built: small coffin, warm egg, mask, heart of the host, rope, bells. Why these: IDEAS.md (Dutch). The team decided nothing of this yet.

# To put it in
1. After all of parts2.txt and ../events: FIXES.md and Assets/. The coffin block in Bags is written against the Laid of events.
2. In the editor: `LootModels.All()`, `GeraldSetup.Models()` (stall with a crate, Rope, Rope strung, Bell), `OddSound.Make()`, the clips of the mixer again. Add `OddSound.Make()` beside `LootSound.Make()` in the script that makes sounds.
3. `NightSetup.Build`: `LootSetup` finds the new models by itself, `GeraldSetup` hangs `Tools.Strung` and puts the two wares on the crate.
4. With `balance`: its blocks change the same tables. In its `IsPerHead` it says `good >= Good.Spell`; make that `good >= Good.Spell && good <= Good.Crowbar`, or rope and bell cost more with more players.

# The rules
| what | rule | on the line |
|---|---|---|
| Coffin 50 | The first click waits at an end, the second lifts it. Further apart than 2.1 m, or one lets go: it falls (8 m). Knocks every 35 to 90 s (8 m). For one player a skeleton lies there. | `BagThing.Other` |
| Egg 10 to 35 | A coin for every 5 s in the hand outside the bedroom. Falls, or its owner is hit with a broom: 1 coin. | `BagThing.Extra` |
| Mask 15 | Turns to him, or to the doorway he is behind, within 25 m. Otherwise it hangs its head. | nothing, every computer sees it |
| Heart 45 | Still until somebody takes it. Then a beat every 9 s that he hears at 60 m. Within 1.6 m of it he takes it and runs for 12 s. | `Plays`, `BagsState.TakenBack` |
| Rope 15 | Two ends. Tight between two hands, 1.2 to 7 m, same room: he falls for 5 s and lets go of anybody. Rope gone. | `ToolsState.Trips` |
| Bells 12 | Shake one: all others ring, and he hears those at 10 m. The one in the hand is silent. | `ToolsState.Rings`, `Ringer` |

# CHOICES
- The new kinds stand at the end of `Good`, so that a kept night still fits. At most one of each in a room.
- Coins in a room go up most in the dining hall (48 to 64) and, with friends, in corridor and bath house (about 9 more). Prices were not balanced again.
- A pair: one in the hand of the buyer, the other one stays on the crate. The ware is back when that one is taken.
- The coffin goes through walls and door posts; the two people do not. It was drawn at 1.3 to 2.3 m: over about 1.9 m the hands no longer touch it.
- A broken egg lies whole in the basket of Gerald, but he pays 1.
- techniques.md: used the thing that looks when nobody is looking at it (13), one ray and one interface (11), one mesh with vertex colours, no lights. Left out: physics for rope and coffin, too much for one thing.

# Proven outside Unity (`bash Check/rules.sh`, `Check/draw.sh`, `Check/Sound/sound.sh`)
- A million acts of four people: never two big things, never a coffin carried by one, no end left over. It found one mistake, that is out.
- Where it is laid: 20,000 nights a room, with places as in the plan and not the real ones.
- The heart with the real hunter in the castle of the hunter agent, 300 tries each: he has it within two minutes in 98 to 99%, middle 12 to 14 s; without a beat 24 to 27%. After it he is gone in 94 to 96%.
- The rope: at 6.6 m/s and 30 pictures a second he never slips past.
- Models and hands drawn and looked at. Base triangles: egg 1,090 and 767 broken, mask 1,376, heart 1,243, coffin 818, rope 1,102, bell 558.

# NOT PROVEN
- Nothing ran in Unity, and nothing with two computers: the coffin with real lag, the rope between two moving hands, the turning mask.
- Nobody listened to the sounds; only length and loudness were measured. The icons, and the crate under the plank, were not drawn.
- The tiny tourist hardly sees the rope in her own hand (short arms): `Check/Pictures/view small and big.png`. The pieces under the egg in those pictures come from the drawing tool.
- Whether two people can catch him with the rope without a third as bait.
