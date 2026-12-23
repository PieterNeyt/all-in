# scare: what to run, in this order

After `seamless` (LateCatch uses its `Session.Take` and `PictureCover`). Not before.

```
node AgentScripts/fixes.js Drafts/Round8/scare/FIXES.md
cp -r Drafts/Round8/scare/Assets/. Assets/
cp Drafts/Round8/scare/AgentScripts/TryLate.cs AgentScripts/
node AgentScripts/fixes.js Drafts/Round8/scare/FIXES.md really
```
Take the class `TryLate` out of `AgentScripts/TryCastle.cs`: the new one has its own file. Then:
```
bash AgentScripts/go.sh
unity command --project-path . script eval --timeout 590 'return CatchSound.Make();'
unity command --project-path . script eval --timeout 590 'VoiceSound.Make(); return "ok";'
unity command --project-path . script eval --timeout 590 'return MixerSetup.Refresh();'
unity command --project-path . script eval --timeout 590 'return await HallScene.Build();'
unity command --project-path . script eval --timeout 590 'return CastleSetup.Build();'
unity command --project-path . script eval --timeout 590 'DinnerSetup.Build(); return "ok";'
```
The hall comes first because Castle takes over its Mixer with the new clips. The sounds must be there before CastleSetup.Build: it stops with an error when one is missing.

## Trying: scene Castle, `TryLate.Run(where, room)`
`open` in 3 (library), `table` in 3 and 12, `open` in 2 (corridor), `corner` in 1, `away` in 6, `nolook` in 0 (hall). Pictures: `Temp/Shots/late_<where>_*`. Right when:
- the first phase comes within 5 to 10 s after `over`, "I moved" stays 0.00 m until Holds (not with `away`), and no picture is black;
- `longest frame` below 50 ms (the first time he is drawn can be slow);
- it ends with both seats taken and control True.
Then with two (TryTwo): the guest looks first; the guest is the one who hides; both hide.

## Blackness before his face that belongs to others
- `Dinner.LayTheFifth`: blink, then he sits there. `UntilUnseen(Bodies.HostFloor().place, 3f)` instead of the blink, if the turned chairs allow it.
- `Story.TieThem` and `Escape.Breakfast`: story, not a scare. Left alone. `BelowRules.Blackout` was not looked into further.
