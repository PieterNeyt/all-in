# All In

A co-op horror looting game for one to four players in a crooked castle with a very polite host. Working title.

Find loot, be back in your room before the time is up, sell it to Gerald and open more rooms. When the time is up, your host is something else.

## Play it

No Unity needed, only Windows. The newest version is 0.8.2.

1. Download [All.In.zip](https://github.com/PieterNeyt/all-in/releases/latest/download/All.In.zip) (234 MB).
2. Unzip it completely and start `All In.exe`. If Windows warns about an unknown publisher: More info, Run anyway.
3. Play alone, or with up to four: one chooses OPEN FOR THIS NETWORK, the others type the address it shows and choose KNOCK. From different houses you all need [Tailscale](https://tailscale.com). Everybody needs the same version of the game.

Joining does not work? `HELP.txt` in the zip (Dutch) goes through it step by step.

Walk with WASD or the arrows, run with Shift, crouch with Ctrl, jump with Space, use with E, put down with G, focus with Z, talk with V. All other keys are in the settings.

## Open it in Unity

The source code here is older than the version you download: it does not have the new game yet.

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once, before you clone. Without it the models, sounds and film are missing.
2. Clone this repository.
3. Open the folder in Unity 6000.7.1f1. The first time takes a while, because Unity builds its Library.
4. Open `Assets/Scenes/Menu.unity` and press Play.

## Where is what

- `Assets/Scripts`: the game. `Assets/Editor`: makes the models, rooms and scenes from code.
- `GAME.md`: how the game is now. `Plan`: script, rooms and multiplayer. `Blueprints`: every room on paper, with spoilers.
- `AgentScripts`: tests, builds, the opening film and the trailer. `Drafts`: drafts, nothing of it is in the game.

## Credits
Movement of the demon and the friends: "The 100STYLE Dataset" by Ian Mason, with Sebastian Starke and Taku Komura (https://ianxmason.github.io/100style/, https://doi.org/10.1145/3522618). The friends use the version retargeted by Daniel Holden (https://github.com/orangeduck/100style-retarget). Both are licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Adapted: cut, put on our own bodies and blended.

The demon on four legs: "Wolf" by Quaternius (https://poly.pizza/m/P1gU3Qkr9r), CC0.
