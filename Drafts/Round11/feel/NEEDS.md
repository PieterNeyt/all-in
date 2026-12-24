# feel: needs
## To put in
`feel` last in parts.txt. Then make the night scene again (Hotel/Night/Scene): the candles upstairs are part of it. No model, sound or room has to be made again; the model `Castle candle shelf` exists.

## Solved
- C: the click is gone. The stare is only in the first night, 5 seconds, once a game (CONTINUE never shows it), so not skipping is simplest. "When all click" would need a counter on the line for 5 seconds.
- D: above both doors upstairs the shelf with three burning candles stays (CastleSetup already hangs it; NightSetup threw it away), with one lamp each: range 5 m, no shadow. They keep burning in the last minute.
- G: the bell carries 20 m, `Bell.Heard`. Others: a fall 8, broom and shout 12, dynamite 200. He comes to where the ringer stood, because the desk itself cannot be walked on.
- H: at the catch everybody except the one who is taken hears `Demon screams` once, out of the doorway that leads there (`House.Hear`), softer with every metre and shut door. Within 0.05 s of the catch, 8 seconds before he lies tied (4 after the hour). With jump scares on "Fewer" never louder than 0.4.

## CHOICES
- One scream, no dragging sound: the scream is only used for a catch, `Far dragging` and `Muffled scream` already come at random.
- He does not see you any better there: the lamp hangs 3 m above the floor, and HunterCastle only counts somebody as lit within 2 m of a lamp of this range.

## Left
- `Night.Skip`, `NightWhat.Skip` and `NightRules.Skip` are used by nobody in the game any more. Left there: others are changing Night.cs, and the simulations of night and balance call `NightRules.Skip`. Whoever owns Night.cs can take them out.
- The ring of the bell is still only heard on the computer of whoever rings, as before.

## NOT proven
- Nothing ran in Unity. Compiled after all parts of parts.txt: 0 errors.
- Light, only calculated from the lamps of the hall without shadows: middle of the door 0.9 before and 2.9 now, top of the door 1.2 and 9.1, wall beside the lamps 5.4. Look at it from the foot of the stairs; `LightWay` in NightSetup has the numbers.
- Loudness, only calculated from the sound files: about -6 dB from the next room with the door open, -17 dB with it shut, -24 dB from the far end behind three shut doors. The air of the hall is -25 dB at its loudest. Too soft: raise `ScreamHalves` in Hunter.
- The scream is placed in the doorway itself, just behind the leaf. In the hall it can sound a little clearer or duller depending on where you stand.
