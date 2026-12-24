# In this order
1. Castle first (files and blocks). It takes the old game out of the library; without that the old game and LibraryThings both own the ladder and the secret case.
2. `cp -r Drafts/Round10/reach/Assets/. Assets/`
3. `node AgentScripts/fixes.js Drafts/Round10/reach/FIXES.md`, and again with `really`; `bash AgentScripts/go.sh`
4. Rebuild the castle: `return CastleSetup.Build();`. The rule for touching needs no rebuild and holds in every scene, also in the ones after the dinner.

# The rule, for everybody who makes something to touch (TouchRules.cs)
- The same for both bodies: 2.2 m on the plan from the body, from 0.7 m below to 3.0 m above the feet, at most 25 degrees from the middle of the view. Physique.High and "Too high" are gone.
- The box may lie at most 0.15 m behind something solid. Better: let it stick out in front.
- Only Door and ShutDoor always stop the hand. `small`: a thing within 0.15 m behind a SmallDoor can be touched through it while that is shut; keep more room, or give it no Prompt until the door is open.
- `dining`: the guests on the chandelier (3.26 to 3.80 m) are for both, but only from a chair or the table. The lens cap under the table stays 0% (tall) and 13% (big) standing: it has to lie further out. Seats go from 31-93% to 83-100%.
- `castle`: old game texts with Prompts.Other are only left in the puzzle scripts that nothing uses any more. The crate of the Shrinking corridor shuts the way to Next for whoever is alone there; it has to go with its puzzle.

# To look at by hand
- The line under the thing: does it glide calmly, also with subtitles on their largest and three lines long.
- Library: four red books (two on each floor), each comes out once and stays on the floor. The ladder rolls away from whoever pushes it and nobody climbs it. The secret case opens once, to the nook.
- Stand in the way of the case and of the ladder while they move: what stops moving gets its collider back, also when somebody is in it.
- Chain: one goes up the stairs of the library, the other one stays below against the side of the stairs.

# Unproven
- Nothing ran in Unity. Computed with Check/*.mjs on the colliders of the scenes as they were on 24-12, so without the new rooms of `small` and `dining`. PhysX is a wasm build of 5.x, not the one of Unity. Player.Move and Chain are ported by hand.
- Places are 0.3 m apart; crouching is not in the walk through the rooms. The thresholds were crossed with the leaves away.
- Not computed: the place of the line on the screen, LibraryThings in motion, the network, the cost of looking at everything within reach each frame.
