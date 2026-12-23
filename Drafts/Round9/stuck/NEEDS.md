# In this order

1. `node AgentScripts/fixes.js Drafts/Round9/stuck/FIXES.md really` from the project folder: Dinner, Teller, DinnerRules, DinnerTable, RoomGame. No new files.
2. Compile. No scene, model or sound has to be made again.
3. Both players need the same build: `DinnerState` has one field more (`IsBoardBlocked`).
4. `TryDinner` once, up to the fifth place.

`bash Drafts/Round9/stuck/Check/check.sh` plays the rules outside Unity before and after the blocks, and compiles a copy.

# To look at with two

- After dinner: one at the hall door, the other one runs there in the dark moment. Both have to be inside when it slams, at most 7 s later.
- One in the doorway when he slams the door: after 7 s they stand in the hall.
- The sideboard with somebody at the far end: "Push. Somebody stands in its way".
- Midnight on the ladder of the library or on a chair: he takes you along, and you do not hang there.
