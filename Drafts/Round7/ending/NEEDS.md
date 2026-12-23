# Needs of ending
In this order, from the folder of the project. After the sound and rejoin blocks, which are in already.

    cp Drafts/Round7/ending/Assets/Scripts/Ending/*.cs Assets/Scripts/Ending/
    cp Drafts/Round7/ending/Assets/Editor/Ending/EndingSound.cs Assets/Editor/Ending/
    node AgentScripts/fixes.js Drafts/Round7/ending/FIXES.md        # 49 fit, 0 miss
    node AgentScripts/fixes.js Drafts/Round7/ending/NEEDS.md        # 1 fits
    # both again with "really" behind them, then
    bash AgentScripts/go.sh
    unity command --project-path . script eval --timeout 590 'return EndingSound.Make();' </dev/null
    unity command --project-path . script eval --timeout 590 'return MixerSetup.Refresh();' </dev/null
    unity command --project-path . script eval --timeout 590 'return EscapeSetup.Build();' </dev/null
    unity command --project-path . script eval --timeout 590 'return HomeSetup.Build();' </dev/null
    bash AgentScripts/trial.sh Escape TryEscape TryEscape.Run "" 240
    bash AgentScripts/trial.sh Home TryHome TryHome.Run "" 240

- Refresh before the scenes: without "Van coughs" in the Mixer the drive throws at 438 m.
- NightSound.Make has to be done before this (engine, paper, chewing, waltz).
- No new voices. HostHands, HomeShow and HomeScreen have new fields, so Home must be built again, otherwise it throws at once.
- In a full rebuild: EndingSound.Make next to NightSound.Make.

## Look at in the game (nobody has seen it move)
- Home, 380 to 510 m: is he clear in the lights through the mist, and is the black short enough? The numbers stand at the top of HomeShow.
- Home, from 638 m: the mirror turns to him while he eats.
- Escape, after the wave: he comes closer when nobody looks, down the stairs too.
- The bill counts from the scene as it was opened. After a rejoin or CONTINUE the time and the hanging before it in that part are not in it.

## Assets/Scripts/Ending/EscapeGame.cs
The van says nothing while the gate is shut, and nothing at the door of the other one.
OLD
```
            case EscapeWish.Sit: return Rules.CanSit(Me, spot.Which) ? State.Step == EscapeStep.Breakfast ? "Sit down" : "Get in" : "";
```
NEW
```
            case EscapeWish.Sit: return Rules.CanSit(Me, spot.Which) ? State.Step == EscapeStep.Breakfast ? "Sit down" : "Get in" : State.Step != EscapeStep.Yard || State.Seats[Me] >= 0 ? "" : State.IsGateOpen ? "The other door is yours" : "First the gate";
```
