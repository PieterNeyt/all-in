# All In

A co-op horror comedy for two in a crooked castle with a very polite host. Working title.

## Play it

No Unity needed, only Windows.

1. Download [All.In.zip](https://github.com/PieterNeyt/all-in/releases/latest/download/All.In.zip) (434 MB). This repository is private, so log in to GitHub with an account that has access.
2. Unzip it completely and start `All In.exe`. If Windows warns about an unknown publisher: More info, Run anyway.
3. Alone, the computer plays your friend. For two, use the BRING A FRIEND screen: one chooses OPEN FOR THIS NETWORK, the other types the address it shows and chooses KNOCK. From two houses you both need [Tailscale](https://tailscale.com). You need the same version of the game.

Walk with WASD or the arrows, run with Shift, crouch with Ctrl, use with E, focus with Z, talk with V. All other keys are in the settings.

## Open it in Unity

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once, before you clone. Without it the models, sounds and film are missing.
2. Clone this repository.
3. Open the folder in Unity 6000.7.1f1. The first time takes a while, because Unity builds its Library.
4. Open `Assets/Scenes/Menu.unity` and press Play.

## Where is what

- `Assets/Scripts`: the game. `Assets/Editor`: makes the models, rooms and scenes from code.
- `GAME.md`: how the game is now. `Plan`: script, rooms and multiplayer. `Blueprints`: every room on paper, with spoilers.
- `AgentScripts`: tests, builds, the opening film and the trailer. `Drafts`: drafts, nothing of it is in the game.
