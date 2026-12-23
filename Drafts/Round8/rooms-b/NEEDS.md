# Needs
In this order, from the project folder.

1. Copy `Drafts/Round8/rooms-b/Assets` over `Assets` (Remark.cs, ShrinkingShoes.cs, BathProps.cs) and `AgentScripts/TryRooms.cs` to `AgentScripts`. Then at once
   `node AgentScripts/fixes.js Drafts/Round8/rooms-b/FIXES.md really`
   Something does not fit because another draft came first: `bash Drafts/Round8/rooms-b/work/redo.sh` makes FIXES.md again from the present Assets and says BAD where a change has to be looked at. Only before the blocks are in.
2. The one new line: `node AgentScripts/fixes.js Drafts/Round8/rooms-b/NEEDS.md really`

Assets/Resources/Parts/rooms2.json

OLD
```
    {"id":"rooms.bent.host.1",
```
NEW
```
    {"id":"rooms.bath.now.1","speaker":"Driver","scene":"rooms","trigger":"","text":"Now! Flush it now!","variants":["Now!","It swells. Now!"]},
    {"id":"rooms.bent.host.1",
```
3. `bash AgentScripts/go.sh`
4. `unity command --project-path . script eval --timeout 580 'return VoiceSound.Make();' </dev/null`
5. The bath house again, because the chain of its last cistern is shorter: `bash AgentScripts/room.sh BathHouse`
6. The scene; it makes the new models as well (BathProps after RoomProps):
   `unity command --project-path . script eval --timeout 590 'return CastleSetup.Build();' </dev/null`

No new sounds. Both computers need the same build. The crate of the Shrinking corridor is not touched.

## How to test
- `AgentScripts/TryRooms.cs`, new: alone in the castle in Play Mode, entry `TryRooms.Run`. It plays the bath house, the chair room, Arched and Bent with the asks of both bodies, wrong ones too, and writes ok or WRONG. Pictures in `Temp/Shots/roomsb_*.png`. Never run yet, only compiled.
- `AgentScripts/TryCastle.cs` needs no change: its steps go through the new ones too, within its 40.
- Outside the Editor: `bash Drafts/Round8/rooms-b/Check/check.sh` (compiles a copy), then `bash Drafts/Round8/rooms-b/Check/try.sh <folder>` (rules, reach, pictures).

## Look at it once
- Bath: hold E on the red wheel, bring the pin; the wheel must stay shut after that.
- Bath, over the network: is there time enough between "now" and the flush? The swell stays 3.2 s, after three mistakes 5 s (`SwellFor`, `KindSwellFor` in BathRules).
- Chairs: can the one who sees the turned chair say which one it is? The other sees nothing special.
- Bent: back to back on the inner corner, both look three seconds.
- Alone, once as the tall one and once as the big one.

## Others
- A castle saved before: a bath that was done stays done, one halfway has its tap shut. A chair room with only its three cords asks for the new steps; its candle stays.
- The shoes in the Shrinking corridor are not kept by CONTINUE.
- Chain: the pin beside the wheel and the flush beside whoever watches the water can both be done about 0.7 m apart. The two on the corner of Bent stand about 1 m apart.
