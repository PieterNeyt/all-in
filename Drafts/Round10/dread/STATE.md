# dread: state on 24-12, stopped half way (session closed). NOTHING here is in the game yet.
Task: all sound + picture of fear, see Plan/HORROR.md ("dread") and BRIEF.md. Rules: 0 AI voices, max 2 loud frights, short term <= -14 LUFS, CPU < 0.3 ms, GPU < 0.3 ms.

## Finished
- `INTERFACE.md` + `Stub/Dread.cs` (stub, never deliver) + `Assets/Scripts/Fear.cs` (enum). Other agents build against these: keep the names. The real `Dread.cs` does NOT exist.
- `Assets/Editor/Sounds/FearSound.cs`: 70 clips "Fear ..." (`FearSound.Make()`). Compiles and runs outside Unity; the wavs are in `Listen/`. Needs the one block in `FIXES.md` (VillainSound.Laugh public), dry run done.
## Half done / not proven
- Only peak and average were seen (all peaks <= 0.80). NOT done: LUFS, spectra, clicks, loop seams, spectrograms, comparison. Nobody listened. Levels in `Make()` are first guesses.
- Not compiled with the whole game or in Unity.
- `Fear.cs` misses KnockBarnaby and KnockPip; the clips "Fear knock Barnaby" / "Fear knock Pip" exist (seconds knock + begging behind oak). Add at the end of the enum, tell headcount/stalk.
## Run the check
`bash Check/Sound/sound.sh all` (or a name, "Fear knock"): real SoundKit/Track/Babble/FearSound, Unity's own Mathf, fake importer (Shim.cs); output to Listen/. About 1 minute.
## Next steps
1. measure.mjs (node, own FFT + ffmpeg `ebur128`; the call to write it was cancelled): LUFS M/S, true peak, 10/50/90% frequency, flatness against noise, first/last sample, loop seam; spectrograms with ffmpeg `showspectrumpic`, look at them. My quick ebur128 grep gave empty output: parse it differently. Then set levels, "Fear fright" <= -14 LUFS-S.
2. `Assets/Scripts/Dread.cs`: MonoBehaviour added in Mixer.Awake (like Heard), static calls of the stub. Say -> Mixer.Play, Keep -> Mixer.Keep, Hush -> Mixer.Hold. Map Fear to clip names. Clear statics with SubsystemRegistration.
3. Mixer.cs edits: hush order clock first (0.3 s), wind/air (1 s), then own steps to 30%, back slowly; `Step` calls Dread for Copies (repeat 0.4 s later, some metres behind, one step more after the walker stops); music layers near 0 in the dinner, then one "Fear lullaby" far away every 60-90 s; "Fear low" loudness follows Level. MixerSetup.Refresh takes new clips by itself. Occlusion exists already (Mixer.Way/Ears).
4. Own words: ring in memory only, fed in TalkNet.HeardRpc (the FRIEND's voice, 16 kHz pieces of 20 ms, skip isPrivate packets), pick loud pieces of 1-2.5 s with silence before and after, play ~6% slow, soft, far. Setting "The castle may borrow your voice" in Settings.Voices + `tabOf` in SettingsPage (tab 3); the speaker's own choice must travel (free bit in packet[4], only Private=128 used and Steps < 89, so 7 bits are taken: needs another way, e.g. NetPlayer variable). Say it once before the first Microphone.Start (Talk.Open), like BrightnessPage.WasSeen. Clear on session end. No microphone: repeat clip+text of an earlier line (`Dread.Remember` from Voice.Say).
5. Picture: own global Volume like Brightness.cs (vignette, saturation; hall has vignette 0.34, saturation -6), field of view on top of Settings.View on NetStage.Now.View, napkin overlay with Paper.Screen, coat-face and second shadow in Unease.cs (hall only). Setting "Gentle". Respect Settings.CalmCamera/JumpScares.
6. NEEDS.md, more FIXES, Check/check.sh (copy from Round10/castle/Check).
## Recipes (all in FearSound.cs, one function each)
Body = force through material tones, decay = pi*f*loss (wood .028, cloth .11, bone .16). Breath in: noise through 4 throat tones + cloth lowpass, stops dead. Swallow: 15x click-gulp-click in 0.44 s, spread 56 ms. Napkin in: breath + slap. Nails: threads 0.52 mm at 5.5 cm/s. Seam: 11-14 stitches, faster, last one waits. Joint/neck: short cracks + stick-slip. Glass: 611+629 Hz, beats 5 and 4.25/s. Chair: stick-slip 0.3-0.6 s. Above: beam creak + 34-141 Hz landing. Limbs: palm 7 ms + 4 nails. Heart: 53/min, fifth beat missing. Low: 37+37.6 Hz. Laugh: 1.15 s late. Lullaby: menu tune D F A G#, last note missing / with second voice. Fright: room breathes in, blow, chairs, cut at 1.35 s.
Numbers found: swallow 0.28-0.71 s, mean 0.44; heart S1 70-150 ms 20-150 Hz, S2 60-120 ms 50-250 Hz; rubbed glass beats 4-8/s. Not found: length of a joint crack.
## Traps
- `Teller` has a property `Dread`: inside Teller/Evening/... write `global::Dread.Say`. In Dread do not name a method `Heard` (class).
- A shell command with a big heredoc is refused on Windows: use the Write tool. Plan.cs does not compile alone: sound.sh cuts out the needed part.
