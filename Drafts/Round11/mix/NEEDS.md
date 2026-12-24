# Needs of mix
Put `mix` last in parts.txt. Then make the night scene again (Hotel/Night/Scene): the reach of the doors (2 to 4 m) is saved in it. The other changes work without it. No sound has to be made again for these fixes.

## Sounds to make again (not done; quality, nothing breaks without them)
1. **Demon step**: nearly all bass. The ears differ by 0.2 dB when he is straight beside you, so only the time difference tells the side, and that needs headphones. Make the nails and the drag (1.5 to 3 kHz) clearly louder; `Burst(... 0.35f)` to about 1 as a start, then measure again (aim: 3 dB between the ears).
2. **Host step**: peak 0.23, volume is already at its highest. Peak to about 0.5, or a copy of its own for the night, because old scenes use it too.
3. **Plate** is a plate that is put down, not porcelain that breaks: 3 to 7 dB softer than a clang or thud. A real break is missing; `Fear glass` in Drafts/Round10/dread is a possible start.

## Decide: these are not volumes, so not in FIXES
- **Nobody sets `Mixer.Danger` in the night.** So `Music calm` plays all night, also while he hunts; `Music curious`, `afraid`, `hunted` and the scared breath never sound. The plan wants a low drone and silence. Suggestion: the hunter sets it every frame from his mood and his distance to whoever plays here. Not written or tried.
- **The drag has no sound of its own**: you only hear his steps and breath. `Body dragged` exists and is not used in the night. feel left it out on purpose (feel/NEEDS.md, CHOICES).
- Real silence never happens apart from the 0.85 s of the scare and the stare: music and room air always run. They are 5 and 3 dB softer now.
- `Mixer.Airs` is empty in the night, so the tick of the hall clock goes on in the silence before the scream (-41, hardly audible).
- The bell is only heard by whoever rings it, although he comes to it.

## CHOICES
- MusicLoud and AirLoud count for every scene with a Mixer, also the old ones.
- Friends' voices were not touched.
- With jump scares on Fewer the growl stays at full volume (-17), softer than the scream.

## NOT proven
Measured, not heard. Nothing ran in Unity. See REPORT.md for what the calculation assumes.
