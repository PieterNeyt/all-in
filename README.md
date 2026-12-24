# All In

**Loot the castle. Be back before midnight. Do not trust the smile of your host.**

A co-op horror looting game for one to four players, with voices that you only hear when somebody is near. Working title, still being made.

![Four guests stand in the great hall, and the host looks at them](Plan/Pictures/host.jpg)

## Download

**[Download All In 0.8.2 for Windows](https://github.com/PieterNeyt/all-in/releases/latest/download/All.In.zip)** (234 MB, no Unity needed)

1. Unzip it completely and start `All In.exe`.
2. Does Windows warn about an unknown publisher? Choose More info, then Run anyway.

All versions and what changed: [Releases](https://github.com/PieterNeyt/all-in/releases).

## The game

You are guests in a crooked castle, and you cannot leave. The way out is a front door that only gives way to dynamite, and dynamite costs money. So every night you go stealing.

1. **Go out.** A night lasts five minutes. Behind the great hall the rooms lie in another order every night.
2. **Loot.** Small things fit in your slots. A skeleton or a golden clock takes both arms, and you see little behind it.
3. **Hide.** Your host walks around too. He begins slow and polite, and he changes while the clock runs.
4. **Be back in time.** Shut the bedroom door behind you. When the time is up he is no longer your host.
5. **Sell and buy.** Gerald, behind the window of your room, buys everything and asks no questions.

If he catches you, he drags you to your bed and ties you down. A friend can untie you. When everybody is tied, the night is over.

![The big guest carries a skeleton through the corridor, with the host behind them](Plan/Pictures/loot.jpg)

### What Gerald sells

| | Coins | What it does |
|---|---|---|
| Torch | 5 | Light. He sees it too. |
| Broom | 10 | Knocks him down once, and breaks. |
| Horn | 25 | He lets go of anything and runs. Good for two blows. |
| Spell | 30 | To read aloud at the sealed door of the library. |
| Night goggles | 40 | For the dark. They do not last the night. |
| Welder | 70 | Opens the bath house, which is welded shut. |
| Dynamite | 100 | For the front door. |
| Crowbar | 120 | Breaks the planks before the dining hall. |

![Gerald behind his window, with his goods on the table](Plan/Pictures/gerald.jpg)

### The guests

The Driver, the Nerd, the Tourist and the Bro. They are not the same size, and that matters: some hiding places only fit one of them.

![Two guests run through the portrait gallery, with the demon behind them](Plan/Pictures/run.jpg)

## Play together

One player chooses **OPEN FOR THIS NETWORK**. The others choose **KNOCK** and type the address that it shows.

- Everybody needs the same version of the game.
- In the same house: the same network is enough.
- From different houses: everybody needs [Tailscale](https://tailscale.com), and the host shares their computer in it.
- It does not work? `HELP.txt` in the zip (in Dutch) goes through it step by step.

## Keys

| | Keyboard and mouse | Gamepad |
|---|---|---|
| Walk | WASD or arrows | Left stick |
| Run, crouch, jump | Shift, Ctrl, Space | Left trigger, B, A |
| Use | E or left button | X |
| Put down | G | Right trigger |
| Slots | 1, 2, 3 | D-pad left and right |
| Focus | Z or right button | Press left stick |
| Talk | V | Left shoulder |
| Point | T or middle button | Press right stick |

You can change them all in the settings. There is also a calm camera.

## How far it is

Version 0.8.2 can be played from the first night to the front door.

- Tried: alone, and with two players on one computer for three nights.
- Not tried yet: two real computers in different houses.
- With three or four players it starts and plays, but whoever leaves and comes back in the middle of a night may not get in again.

## Open it in Unity

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once, **before** you clone. Without it the models, sounds and film are missing.
2. Clone this repository.
3. Open the folder in Unity **6000.7.1f1**. The first time takes a while, because Unity builds its Library.
4. Open `Assets/Scenes/Menu.unity` and press Play.

Nearly everything is made from code: the models, the rooms, the scenes, the light and most of the sounds.

| Where | What |
|---|---|
| `Assets/Scripts` | The game. `Assets/Scripts/Night` is the game of the nights. |
| `Assets/Editor` | Makes the models, rooms, sounds and scenes |
| `Plan` | `MASTERPLAN.md` and `BESLIST.md` say what the game has to be (Dutch) |
| `CHANGES.md`, `techniques.md` | What was done and when, and how things are made to look good and run fast |
| `AgentScripts` | Tests, builds, the opening film and the trailer |
| `Drafts` | Drafts and trials. Nothing of it is in the game. |

`GAME.md` and `Blueprints` describe the game from before the nights. Blueprints has spoilers.

## Credits

Movement of the demon and the friends: "The 100STYLE Dataset" by Ian Mason, with Sebastian Starke and Taku Komura (https://ianxmason.github.io/100style/, https://doi.org/10.1145/3522618). The friends use the version retargeted by Daniel Holden (https://github.com/orangeduck/100style-retarget). Both are licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Adapted: cut, put on our own bodies and blended.

The demon on four legs: "Wolf" by Quaternius (https://poly.pizza/m/P1gU3Qkr9r), CC0.

Recordings under some of the sounds are CC0, by many makers: see `Assets/Sounds/Real/Credits.txt` and `Assets/Editor/Sounds/Recorded/LICENCES.md`.

Made with Claude Code.
