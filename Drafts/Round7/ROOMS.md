# Rooms with more to do
Feedback of the player after playing today: "flesh out the rooms a bit more: in the library for example there was no reason to go upstairs". First read Drafts/Round7/BRIEF.md (same rules) and Plan/KAMERS.md.
For each of your rooms:
- Walk it by reading: every floor, corner, nook and height that a player can reach. A place that can be reached and holds nothing gets a reason, or a player must see at once that it is only a view. The reason belongs to the room and its puzzle first: something you need, see, hear or do only from there; second a find (a paper with a dry joke or a creepy fact about earlier guests, a thing that reacts, a small secret, something for the album or the ending bill), third a small scare.
- The puzzle uses the whole room and BOTH players: each sees or does something that the other cannot, so they must talk. 3 to 6 minutes for two new players, two or three steps instead of one, with a clear beginning (you see what is wanted), a turn (something changes in the room) and an end that is a pay-off. No codes to look for, no pixel hunting. Never lost for good, never stuck; hint in focus mode for each step; alone the computer does the other half.
- Three or more small things that react when you touch or look: funny or unsettling, not needed.
- Keep what is good. Extend the present game class, rules and state (RoomGame, Post); no second system. The state must work for host and guest, for somebody who joins later, and for CONTINUE (solved rooms are remembered).
- Models by our own code with worn, varied, stylised looks; at most +25,000 triangles per room, no new real time shadow lights. Colliders on what you can climb. Ports, doors and size of the room stay.
- Handles with Handle.cs as now. Pushing is being changed by Drafts/Round8/push to "hold E", prompts by Drafts/Round8/keys, lines of the friends by Drafts/Round8/talk: use what exists, keep blocks small, do not change those things yourself.
- New spoken lines: only few, with ids as the others, in NEEDS.md as blocks.
- Update the hidden "how to test" way: what TryCastle.cs must do to finish the new steps (give a block for it).
- Take up to 30 minutes. Report in under 200 words: per room what there is to do now, on which floor, and by whom.
