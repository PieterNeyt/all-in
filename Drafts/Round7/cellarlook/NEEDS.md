# Needs of cellar look
In this order, from the folder of the project.

    cp Drafts/Round7/cellarlook/Assets/Editor/Models/CellarDress.cs Assets/Editor/Models/
    node AgentScripts/fixes.js Drafts/Round7/cellarlook/FIXES.md really        # 22 fit, 0 miss
    bash AgentScripts/go.sh
    unity command --project-path . script eval --timeout 590 'return CellarSetup.Rooms();' </dev/null
    unity command --project-path . script eval --timeout 590 'return RoomMaker.Make("Kitchen", false) + RoomMaker.Make("TortureRoom", false);' </dev/null
    unity command --project-path . script eval --timeout 590 'CellarSetup.Build(); return 1;' </dev/null
    unity command --project-path . script eval --timeout 590 'BelowSetup.Build(); return 1;' </dev/null
    bash AgentScripts/trial.sh Cellar TryCellar TryCellar.Run "" 280
    bash AgentScripts/trial.sh Below TryBelow TryBelow.Run "" 280

- The two scenes make the dress models themselves. The prefab "Skull" has to be there (it is).
- New solid thing: the box "Luggage" in the cellar, x 0.95..3.15, z -2.55..-1.95, 1.2 m high.
- No new voices, sounds or components.

## Look at in the game (nobody has seen it there)
- The skulls under the hats (tunnel 2, and the guest in the barrels): not drawn outside Unity, only their places are set.
- The walls that breathe behind the luggage.
