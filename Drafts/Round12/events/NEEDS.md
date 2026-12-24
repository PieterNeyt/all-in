# events: needs
## Order
1. After everything of `Drafts/Round11/parts2.txt`, before `../loot2`. The whole order: `../together/NEEDS.md`.
2. One new sound, `ThunderSound.Make()` (Thunder 1 to 4), before the scene. In AgentScripts/night.sh: `E 'return ThunderSound.Make();'` with the other sounds.
3. `NightSetup.Build()`: it calls `EventSetup.Add(house)`. No model and no room to make again; the note is the existing "Secret note".

## How it works
- `NightState.Event` is one byte. The host draws it from the new seed in `NightRules.Shuffle`, so it is known at Home, for the night that comes. It goes along with the state that everybody gets, also whoever joins later.
- The room, the thing of the guest, the pieces of loot and the moments of the thunder are not sent: they follow from the seed, the clock and the event on every computer.
- Everything asks `Night.Now.IsNow(...)`, which is only true in Out and Demon. Nothing is switched on and has to be switched off, so nothing can stay behind. CONTINUE keeps no event: it draws a new one for the next night.
- Tune menu, Night/Event: a button for each and for None. Press it while the bedroom door is shut, then it counts for the whole next night, also for night 1. In the middle of a night the loot is laid again and the doors shut, but he does not begin again.

## CHOICES
- After midnight the storm is over: his hearing is all that is left then.
- The guest is paid when the night ends: the thing may lie in the bedroom or be in the hands of whoever stands there. It is gone then, so it cannot be sold as well. No punishment without it.
- One you already had in the bedroom counts too.
- Gerald says nothing about it: lines need a new babble clip each. The note is enough.
- Fast: he also grows stronger faster, because that follows from the clock. His first 45 quiet seconds stay 45.
- CONTINUE can give the same event as the night before, because the last one is not kept.

## Checked
- `bash Check/run.sh rules`: 3,000 games of 12 nights with the real rules. Never before night 3, never the same twice, never two hard ones, never changes during a night, always something for the guest, loot always fits.
- `bash Check/run.sh hunter 600`: he never gets stuck, every night ends, and no event has more catches than an ordinary night. Uses the simulation of `hunter`, patched in a copy.
- `check.sh` with all of parts.txt (up to and with `menu`) and this part last: 0 errors. Everybody who starts with `shared` builds in the same folder, and two at once spoil each other: give it a TEMP of its own.

## NOT proven
- Nothing ran in Unity, and nothing over a real line.
- To look at first: how dark a dark night is without a torch, above all the hall; how bright the flash is (`NightThunder.Bright`); whether the note is seen on the floor and its light side is up; whether the card covers something of the shop.
- The thunder was not listened to. The sound must last as long as he is deaf: both come from `EventRules.RollsFrom` and `RollsTo`.
- The simulated people see as well in the dark as in the light and do not use the thunder.
- The places of the loot in `Check/Rules` are made up; the real ones have the same number but other sizes.
