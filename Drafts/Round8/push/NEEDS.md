# In this order
1. `cp Drafts/Round8/push/Assets/Scripts/*.cs Assets/Scripts/`, then `node AgentScripts/fixes.js Drafts/Round8/push/FIXES.md really`, then `bash AgentScripts/go.sh`. Before rooms-a and rooms-b (their blocks still fit after these). No scenes, voices or sounds have to be made again.
2. In the Editor, the proof of the cause: `return JsonUtility.ToJson(new ShrinkingAsk { IsPushing = true });` and the log of a game with two: no "needs [Serializable]".
3. TryDinner, TryCastle, TryTwo.
4. With two computers, the GUEST as the big one: crate, sideboard, ladder. Then the guest as the thin one: ladder, chair room, bath, clock, gallery, book.
5. By hand: stand in the place of a tipped chair until it wants to come back; `Place` a body in the middle of the dining table and wait a second.

# For others
- Keys: a chair has two things on one key. `IUsable.More` is what holding does; the prompt already carries it as "hold: ...".
- Rooms: things to hold override `IsHeldAt` and `LetGo` of RoomGame. `Use` comes again every 0.4 s while the key is down, so it may not switch something on and off.
- Every new `...Ask` struct needs [Serializable].
