# crack: sounds of the turning, on the times of turn/SOUNDS.md
Nobody has listened to it: measured and looked at as spectrograms only.

## Put in
1. After `demon`: apply FIXES.md (`DemonSound.Throat` public), copy `Assets/`. The finished wavs are in `Assets/Sounds`; `Recorded` is an Editor folder and does not go into the build.
2. In the editor `TurnSound.Make("all")` (menu Hotel/Night/Turn sounds): makes the same wavs again and sets their import like the other sounds. The wavs only copied also work, with the import settings of Unity.
3. `MixerSetup.Refresh()`, as after every new sound: the mixer takes everything from `Assets/Sounds`.
4. `AgentScripts/night.sh`, after `DemonSound.Make()`: `E 'return TurnSound.Make();'`.

Without the editor: `TEMP=<own folder> bash Drafts/Round11/crack/Check/make.sh`, then `node Drafts/Round11/crack/Check/measure.mjs <wavs>`.

## Choices
- "Turn twitch" and "Turn neck" have two files (1 and 2); the mixer chooses. So the second snap of the neck is not always the longer one.
- "Turn drone" is silent from 6.8 to 7.3.
- `Extra` is not for the game: both versions mixed (8.4 s, and 2.1 s for later nights) to listen to in one go, and the scream of 2.5 s for the trailer.

## Not proven
How it sounds. Whether it is loud enough through the mixer in the game, and the import in Unity.
