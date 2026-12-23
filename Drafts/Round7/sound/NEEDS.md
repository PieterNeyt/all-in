# Sound after dinner: what to run, in this order

    cp Drafts/Round7/sound/Assets/Editor/Sounds/NightSound.cs Assets/Editor/Sounds/
    node AgentScripts/fixes.js Drafts/Round7/sound/FIXES.md        # 52 fit, 0 miss
    node AgentScripts/fixes.js Drafts/Round7/sound/SETUP.md        # 8 fit, 0 miss (files of others: setups, HuntGame)
    # both again with "really" behind them, then
    bash AgentScripts/go.sh
    unity command --project-path . script eval --timeout 590 'return NightSound.Make();' </dev/null
    unity command --project-path . script eval --timeout 590 'return MixerSetup.Refresh();' </dev/null
    unity command --project-path . script eval --timeout 590 'return EscapeSetup.Build();' </dev/null
    unity command --project-path . script eval --timeout 590 'return HomeSetup.Build();' </dev/null
    node Drafts/Round7/sound/Check/names.mjs . Assets/Sounds       # "N names asked", no names listed

- **The scenes hold the list of sounds.** Without Refresh the Mixer throws on the first new name (Below, Cellar, Escape, Home). Refresh opens every scene of the build, puts all sounds in it and saves it. Before any other scene is built: Cellar, Hunt, Escape and Home take the Mixer of an older scene, and the check in CellarSetup stops on a missing name.
- In a full rebuild (`everything.sh`): NightSound.Make and MixerSetup.Refresh before the first scene.
- FIXES.md without SETUP.md works too; Escape and Home then keep two old airs that do not stop in a silence.
- FIXES.md and SETUP.md are written by `make.mjs`. If somebody else changed the same lines of EscapeShow, HomeShow or HomeScreen, fixes.js says MISS and writes nothing.

## Listen to in the game (nobody has heard these yet)
- Below: the blade is heard before it passes; the maiden and the press land when they are shut. Silence as he sees you, then the blow.
- Escape: wheel and gate for as long as they move. Breakfast: seven strokes in silence, then the sweet tune with the sun.
- Home: engine against voices (0.7 in `HomeShow.Hear`), paper in the silence, the waltz of the host under the names.
