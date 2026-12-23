# What pace needs from others

## Main session
Assets/Resources/Parts/dinner.json, `dinner.untie.3` (a name nobody has heard):
Old: `"text":"I said I would, Barnaby."`
New: `"text":"I said I would."`

After taking over lines.json: run `VoiceSound.Make()`, otherwise the new lines have no voice or that of an old line.
`Assets/Scripts/FriendsOnly.cs` is new. The Hall scene has to be made again (new fields on Story and Stage, the wall in front of the room of the friends).

## Agent 7 (sound)
- "He runs" has to be in `Mixer.Clips`: Stage plays it with `Mixer.Here.Sting("He runs")` and `Sting` throws when it is not there. Seen in your Music.cs. The `sting.volume = 1` in your Mixer.cs is needed as well: now every sting is silent.
- Voice.cs: nothing. HostActor takes the mouth of the host off his body when the game starts and lets it follow his head, so the voice stays when the body is switched off. All setups keep finding it on the body.

## Agent 2 (friends)
- Nothing to change. The story waits until a friend is done (`StoryLinks.ChatsUntil`); your `Talk.Wait` does the other direction.
- All `npc.*.ahead.*` lines are gone from lines.json, with other lines about things that cannot be seen. Extra lines you need (such as "guard"): put them after `npc.bro.idle` in the lines.json of pace.

## Door.cs (agent 5)
- Keep: `Hurry()` on a door that is open or opening makes it move at once, and stays until it is shut. Stage uses that to let the door fly open.
