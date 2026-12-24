# Sound of the trailer, version 2: music and noises in one
Follows plan.json by itself. Nobody has listened to it: everything below is measured.

## Put in
Copy `AgentScripts/trailer/score.sh` and `AgentScripts/trailer/score/` to the same paths. It borrows from the part `trailer`: `AgentScripts/trailer/sound/Shim.cs`, `TrailerPlan.cs` and `TrailerSound.cs`; keep those.
No longer needed: `Assets/Editor/Trailer/TrailerBand, TrailerMix, TrailerScore, TrailerTable.cs`, `AgentScripts/trailer/music.sh`, `music/`, `sound.sh`, and here `music.wav`, `loudness.png`, `spectrum.png`.

## Make
- In the project: `bash AgentScripts/trailer/score.sh Film/Trailer/sound.wav` (15 seconds). trailer.sh film does it by itself.
- From the drafts: `TRAILER=Drafts/Round11/trailer PLAN=Drafts/Round11/trailer/AgentScripts/trailer/plan.json bash Drafts/Round11/trailer-music/AgentScripts/trailer/score.sh <out.wav>`
- It stops with an error when it is not -14 LUFS, peaks above -1 dB, a silence is not silent, a hit is not on its cut, or the scream is not 3 dB louder than all before it.
- What is heard when: `score/score.mjs`, one block per shot, by a word in its name. The cracks of the change hang on the seconds of DemonTurn.

## NOT proven
How it sounds. Steps come from the length of the way, not from the real feet: they can be a few hundredths beside a foot.
