# What the main session has to do, in this order (from the project folder)

FIXES.md and Chats.cs are in Assets already (checked with `node Drafts/Round8/talk/Check/state.mjs FIXES.md`). Do not apply FIXES.md again. The parked parts went in with it.

1. `node AgentScripts/fixes.js Drafts/Round8/talk/BACK.md really` takes the parked parts out: hunt screen, way back after dinner, cellar, below.
2. `bash AgentScripts/go.sh`
3. `unity command --project-path . script eval --timeout 580 'return VoiceSound.Make();'` All voices, not only the new ones: in the game everybody speaks a little slower.
4. No scene has to be made again. Both computers need the same build.

Later, when those parts are worked on: `LATER.md` with `really`, then the voices again.
The reading time is in shared code (Plan, Teller, Stage), so the parked parts also show their old lines longer, and a line with several ways of saying it does not repeat one before all were used.

To try, because nothing of this was played:
- Castle: after the first talk through the vent a room gets its own chat, 15 s apart at the soonest. It has to stop as soon as somebody takes a ladder, a rope or a photo.
- Library and bath with the computer: "Left", "Right", "Here" and "Behind me! Let go!" come at once, also through a chat.
- `TryDinner` waits fixed times and the dinner talks longer; give its waits more when a step is not reached.
- Hall: the way upstairs now has about 37 s of words for a walk of 26 s.
