# Names of the recordings (for dread and others)

FIRM since 14:16, all CC0. Ask them of the Mixer as always: `Mixer.Here.Play("Old floor creaks", place)`. Numbers behind a name are variations; ask without the number.
Files: `Assets/Sounds/Real/<name>.wav`. Every one of these below will be there.

| Name | What | Variations | Peak like |
|---|---|---|---|
| Old door creaks | a real door on dry hinges, 1 to 4 s | 3 | Creak |
| Old floor creaks | old wood that bends under a weight | 3 | Creak |
| Real door slams | a heavy door, further on in the castle (echo is in it) | 3 | Far door |
| Real chains | a chain that is pulled, stops | 3 | Chain clink |
| Whispers behind | a person mumbling, made into whispering, no words. Close by, 0.3 to 0.6 m behind the ear | 4 | Breath behind |
| Breathing close | a real person breathing in and out close to a microphone | 4 | Breath behind |
| Rats | squeaks and small feet in the wall | 3 | Far pipes |
| Stone drips | one drop in a cellar | 4 | Blood drip |
| Strings screech | violins high on the string, 2 to 4 s, swells. For a sudden sight: `Mixer.Here.Sting("Strings screech")` or `Frighten` | 3 | Scare swells |
| Real heels | two steps of heels in an empty hall, nobody there | 2 | Far steps |

Do not play these yourself, the Mixer does: Bed hall, Bed hall dread, Bed bath, Bed bath dread, Bed library, Bed library dread, Bed corridor, Bed corridor dread.
`Mixer.Here.Danger` from 0.15 up turns the quiet bed into the dread one; to make a place feel wrong without him, set Danger for a while.

FINAL 14:40. Also there, the Mixer plays them by itself: Far creaks (2), Far chains (2). All in `Assets/Sounds/Real/`.
In game code already: doors (Old door creaks), great hall (Old floor creaks), far away (Real door slams, Far creaks, Far chains, Rats, Real heels, Stone drips), night scares (Breathing close), bath (Real chains).
In dread: Whispers behind. In the turning: Turn strings. Free to use: Strings screech. Put `ambience` in AFTER `dread`, `crack` and `turn`.
