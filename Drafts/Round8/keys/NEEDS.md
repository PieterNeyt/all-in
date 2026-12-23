# Needs
1. Copy `Drafts/Round8/keys/Assets/Scripts/Prompts.cs` and `KeyLine.cs` to `Assets/Scripts`, then `node AgentScripts/fixes.js Drafts/Round8/keys/FIXES.md really`, then `bash AgentScripts/go.sh`. No scenes, rooms, voices or sounds have to be made again.
2. Push agent: `IUsable.IsHeld` is here. For things of a room (Handle) override `public bool IsHeldAt(int handle)` in the game of the room; IHandled has it as false. EscapeSpot (wheel, gate) needs `public bool IsHeld => What == EscapeWish.Hold;`, that is not in these blocks. Both drafts change lines in CellarRules, BelowState, ShrinkingGame, ArchedGame, DinnerTable: apply this one first and check the other again.
3. Any new thing that says why not: `Prompts.No("...")`, or `Prompts.Other("...")` when only the other body can do it. Everything else gets the Use key by itself.
4. `Hint.text` still holds the plain prompt for the Try scripts; hints with a timer are now in `Player.Told`.
5. To see the larger first hints again: delete the PlayerPrefs that begin with "Learned ".
6. Look at it once in the editor at 1920x1080: hall (keys at the top, prompt, lesson at the right), a thing in the hand, the big one at a chair during dinner, subtitles on Large.
