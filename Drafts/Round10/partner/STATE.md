# STATE: computer companion (Drafts/Round10/partner), stopped 24-12 01:40

Task: Partner.cs (the computer that plays the other body when you play alone) was bad; make it a good companion. Written only in this folder, nothing in the game yet.

## Finished
- `Assets/Scripts/Partner.cs` (replaces the live one, same public fields), `PartnerWalk.cs` (where it goes), `PartnerMind.cs` (what it looks at, scares, host, pointing out curios). Both new files are plain classes, no scene change.
- `FIXES.md`: 2 blocks in Player.cs (`Haste`, the computer may run up to 25 % faster to catch up). Dry run on live Assets: 2 fit, 0 miss.
- Builds in the simulator with the real scripts. NOT yet compiled against the whole game.

## Numbers (1200 walks of 1 minute in the real room geometry, stub physics): before -> now
chain tight 8.8 -> 1.3 % | speed you lose 1.6 -> 0.3 % | held back 0.63 -> 0.11 s/min | further than 2 m 0.48 -> 0.23 % | in front of you 4.8 -> 3.0 % | between you and what you look at 10.1 -> 5.1 % | longest stuck 5.8 -> 1.1 s | shaking 3.3 -> 0.6 /min | fast head turns 8.5 -> 3.6 % | looks at a new host in time 30 -> 50 % | shows something by itself 0 -> 0.15 /min | relocations 2.8 -> 1.2 /hour, none seen.
Not better: closer than 0.55 m 3.2 -> 3.1 %, door held > 1 s by it alone 1.2 -> 1.5 %, through the door after you 0.49 -> 0.56 s.
CPU not proven: 0.01 to 0.29 ms measured for the same work, because the machine was busy. About 4.7 casts per frame. Measure in the Profiler (limit 0.2 ms).
After this run one line was added (Partner.Forget sets Haste of your own body to 1); only 8 walks run since.

## Next steps
1. `Check/check.sh` does not exist: compile on a copy, modelled on `../watch/Check/check.sh`, for live and for live+small+watch (watch deletes Chats.cs). Include TryCastle, TryDinner, TryTwo, TryChain, TryPull, TryLate, TryBelow, TryRooms, SeeStory. Dry run of FIXES.md after watch and small: 0 miss.
2. Nobody calls `Partner.Startle(Vector3)` yet. Add `Stage.Partner.Startle(...)` in Moving.cs: in `Slam` when loud, and in `Shift()` after `TornSeam.Shake(Trembling)`. Choose OLD text that also fits after watch.
3. Dinner.cs `FollowOnChair()`: let it walk to its chair by `Errand` before it sits, never before you; clear Errand on sitting. DinnerMate.cs can stay.
4. NEEDS.md does not exist. Order: copy Assets, FIXES dry, then `really`; no scene rebuild; no package to install.
5. Look by hand: doors onto the hall stairs, library stairs, bath pool, small doors (standing in a SmallDoor is not handled), dinner, host scares, Tab change.
6. Coming close when you turn round in narrow rooms (Bedroom, Shrinking corridor) is the largest thing left to tune.

## Research (no package needed, no notices needed)
Used rules:
- Ellie, The Last of Us (Game AI Pro 2, ch. 35, gameaipro.com): places around you, checked with casts and scored; same side; few small moves; up to 25 % faster; steps aside late.
- Elizabeth, BioShock Infinite (gameinformer.com 18-03-2014, gdcvault.com/play/1020831): looks at marked things, draws attention, long pauses in between. Walking ahead not used: chain too short.
- Atreus, God of War (gdcvault.com/play/1025768, talk itself behind a paywall): helps, never hinders. Alyx (gamesradar.com Speyrer interview, page 3): the player solves things. No good source on chained co-op bots found.
Rejected:
- com.unity.ai.navigation 2.0.17 (Unity's own, released for 6000.7): it walks within 1.35 m of you on a way you just walked, and rooms and doors move.
- com.unity.behavior 1.0.16 (Unity's own, limited development): too much for a few rules.
- RVO2-CS (Apache-2.0, licence read): made for crowds. UnitySteer and unity-movement-ai: licence text not read, old.

## Tried and failed
- Same top speed as you: a lag never closes, chain stays tight. Hence Haste.
- Trail not trimmed while walking beside you: it ran back 8 m. Now trimmed at every compare.
- Straight casts over height differences: got behind stair railings. Now crumb by crumb above 0.15 m.
- Choosing a side around you every frame: shaking in doorways. Now chosen once (`FindsWay`).

## How to run
`bash Check/sim.sh 1200 [before|after]` (Git Bash). `TELLS=1` prints TIGHT, FAR, DOOR, STUCK, CLOSE and SHAKE moments; `FROM=20.5 bash Check/sim.sh 1 after 96` prints 6 s of walk 96. Output in %TEMP%\partnersim. On a busy machine it can take minutes; do not pipe it to `head`.
