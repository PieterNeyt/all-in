# What hands needs in files of others

## Keys.cs (agent 9): done, already in Assets
Used: `Do.Slot1`, `Do.Slot2`, `Do.Slot3`, `Do.NextPage`, `Do.LastPage`.

## Stage.cs (agent 1): nothing to change, only keep it so
The slots stand beside or above the subtitles. `HudRules.SubtitleWide` is `Widest` 860 + 4 * `Around` 12 = 908, and there is room for three lines. When `Widest`, `Lowest` or `Around` change, change it there too.

## HowPages.cs (agent 9)
Old: `Empty hands? The tall one climbs on the short one. Walk slowly.`
New: `The tall one sits on the short one, when both say yes. Walk slowly.`

## PipCamera.cs (chapter Escape, later)
It reads 1 and 2 by itself for the photos, and Escape has slots as well: there the same key does two things.
