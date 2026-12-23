# Needs
In this order. The rooms and their bounced light stay as they are; only the scene is made again.

1. Copy `Drafts/Round8/rooms-a/Assets` over `Assets` (three rules, one new editor file). Then at once
   `node AgentScripts/fixes.js Drafts/Round8/rooms-a/FIXES.md really`. The rules and the blocks do not compile without each other.
   Something does not fit because another draft came first: `bash redo.sh` in `Drafts/Round8/rooms-a/work` makes FIXES.md again from the present Assets and says MISS where a change has to be looked at. Only before the blocks are in, not after.
2. `bash AgentScripts/go.sh`
3. The scene; this makes the new models as well (`RoomThings.Build` is called after `RoomProps.Build`):

       unity command --project-path . script eval --timeout 590 'return CastleSetup.Build();' </dev/null

No voices and no sounds: there are no new spoken lines, everything is on the screen or in the big book.

## How to test
- `AgentScripts/TryCastle.cs` needs no change: it presses "One step further" until a room is done, at most 40 times. The library takes 7, the gallery 7, the clock room 11.
- By hand: Tune menu, `Rooms/<name>/One step further`; `Rooms/<name>/Now` shows the state.
- Rules without Unity: `bash Drafts/Round8/rooms-a/Sim/run.sh`. Compile on a copy: `bash Drafts/Round8/rooms-a/Check/check.sh`.

## Look at it once in the Editor (not possible from here)
- Library, upstairs, with both bodies: is the needle over the rail easy to see for the big one, standing right at it? Can the high red book be touched by the tall one and the low one without crouching?
- Library: the needle must go out within a second when the watcher turns around.
- Gallery: after the first photo the corner of the carpet at the previous door; the photo below it must be free when the corner is up.
- Gallery: do the eyes show clearly enough which portrait they stare at? After three wrong ones it trembles.
- Clock room: at the third hour somebody bends before the dial. He must be hidden by the wall until then.
- The papers: does the writing fit?

## Others
- A castle saved before this shows these three rooms as not done, although their doors stay open.
- Chain: nobody is needed more than 1.3 m from the other. Upstairs one stands at the rail and the other at the shelf behind him, about 0.8 m.
