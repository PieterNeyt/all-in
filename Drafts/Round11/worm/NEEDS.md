# worm: what it needs

- FIXES.md (22 blocks, against Assets of 24-12, 15:59) and the three new files in Assets/.
- Models again: GeraldSetup.Models() ("Lock planks" has other planks). Then NightSetup.Build (NightBegin sets Stands, Planks and NightWorm). Without both he has no places and the planks are the old ones: do not ship one without the other.
- No new sounds.
- Trials that wait too short for a stare of 8.5 s: AgentScripts/TryNightLoop.cs line 167 `4f` -> `7f`; AgentScripts/TryNightTools.cs line 159 `8f` -> `12f`.
- Measure or draw again: `bash Drafts/Round11/worm/Check/run.sh name at=0.3,1.2,2.5 near` (or `side`), the whole game: `Check/compile.sh`.
- Look in play, nothing of this ran in Unity: the light on him at the planks, whether his stop looks natural after the walk, loudness of the bones from 17 m, black behind the planks until the door is shut, breaking the planks with the crowbar, and the door opening as before after that.
