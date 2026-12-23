# What story needs

## Main session, in this order
1. Take over the furnished bedroom (the other agent) first. `StorySetup.cs` looks in the bedroom for a part with "armchair" in its name (the host points at it) and stops with a clear message when there is none.
2. Copy `Assets/...` over: Story, StoryLinks, Teller, Npc, NpcMind, StorySetup, lines.json. `StoryLinks.cs` is changed as well: `INpc` has a new `Perform` (walk there, turn, do something); only Npc implements it.
3. `VoiceSound.Make()`, then make the Hall scene again (new fields on Story: AtSofa, AtCases, AtWelcome, HisChair). Without that the story stops at the sofa.
4. If "Host/Walk" was ever changed in the dev menu, put it back: a kept value wins from the new 1.3.
5. `AgentScripts/TryStory.cs`: nothing to change, but give it at least 260 seconds.

## Bedroom (the other agent)
- Keep free, in the bedroom itself: the line x 0.5, z -4.2 to 0.3 (he walks and stands there, the players are tied there), x 0 to 1 at z 0.3, and (-1.7, 0) and (-1.8, 0.4): the same room is that of the friends. `StorySetup.Check` stops when something stands there.
- The lines name four things: the door, a writing desk, a round window from which you see who arrives, and a chair in the corner. If one of them does not come, take out `room.2` (desk) or `room.3` and `room.4` (window). The numbers in a group may have gaps.

## Hall
- The friends stand at the sofa and at the luggage trolley. Checked against the furniture as it is now; if that moves, change the spots in `StorySetup.AddStory`.

## Plan/SCRIPT.md
Not changed; the words in lines.json are ahead of it.
