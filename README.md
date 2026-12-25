<p align="center"><img src="Plan/Pictures/banner.jpg" alt="All In: four guests stand in the great hall, and the host looks at them" width="100%"></p>

<p align="center">
<b>A co-op horror looting game for one to four players.</b><br>
You only hear each other when you are near. So does he.
</p>

<p align="center">
<a href="https://github.com/PieterNeyt/all-in/releases/latest/download/All.In.zip"><img src="https://img.shields.io/badge/DOWNLOAD-Windows-c01f28?style=for-the-badge" alt="Download for Windows"></a>
<a href="https://github.com/PieterNeyt/all-in/releases"><img src="https://img.shields.io/github/v/release/PieterNeyt/all-in?style=for-the-badge&label=version&color=3a2a24" alt="Newest version"></a>
<img src="https://img.shields.io/badge/players-1%20to%204-3a2a24?style=for-the-badge" alt="1 to 4 players">
<img src="https://img.shields.io/badge/Unity-6000.7-3a2a24?style=for-the-badge" alt="Unity 6000.7">
</p>

<p align="center"><sub>Unzip it completely and start <code>All In.exe</code>. Does Windows warn about an unknown publisher? More info, then Run anyway.</sub></p>

## One night

You are guests in a crooked castle, and you cannot leave. The front door only gives way to dynamite. Gerald has it, but it costs money, and first he wants back what is his. So every night you go looting.

<table>
<tr>
<td width="33%" valign="top"><img src="Plan/Pictures/walk.gif" alt="The big guest carries a skeleton while the host follows" width="100%"><br><b>1. Loot</b><br>Five minutes. Small things fit in your slots, a skeleton takes both arms. Some of it stirs in your hand, and some of it does not want to come along.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/hide.gif" alt="The host stands behind a guest who hides" width="100%"><br><b>2. Hide</b><br>He walks around too. He begins slow and polite, and changes while the clock runs.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/home.gif" alt="A guest comes home and the door shuts" width="100%"><br><b>3. Be back in time</b><br>Shut the bedroom door behind you. The rooms lie in another order every night.</td>
</tr>
<tr>
<td width="33%" valign="top"><img src="Plan/Pictures/sell.gif" alt="Loot goes to Gerald" width="100%"><br><b>4. Sell</b><br>Shut the door, and Gerald, behind your window, buys all your loot.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/weld.jpg" alt="A guest burns a welded door open" width="100%"><br><b>5. Go deeper</b><br>Buy tools and open the rooms that are sealed, welded and boarded up.</td>
<td width="33%" valign="top"><b>Caught?</b><br>His minion drags you to your room and binds you to a cross on the wall. A horn, a broom or a flash on the way sets you free. On the cross: work yourself loose, or wait for a friend. All on a cross: the night is over.</td>
</tr>
</table>

```mermaid
flowchart LR
    A([Open your door]) --> B[Loot the rooms]
    B --> C{Back in time?}
    C -- yes --> D[Sell to Gerald]
    C -- caught --> E[On a cross in your room]
    E -- you or a friend gets you loose --> B
    D --> F[Buy tools and dynamite]
    F --> A
    F --> G([Blow up the front door])
```

## Time is up

<table>
<tr>
<td width="50%"><img src="Plan/Pictures/smile.jpg" alt="The host smiles too widely" width="100%"></td>
<td width="50%"><img src="Plan/Pictures/turn.gif" alt="The host changes into a demon" width="100%"></td>
</tr>
<tr>
<td align="center"><b>Your host.</b> Very polite.</td>
<td align="center"><b>Your host after midnight.</b> Run.</td>
</tr>
</table>

<p align="center"><img src="Plan/Pictures/run.gif" alt="Two guests run through the portrait gallery with the demon behind them" width="80%"></p>

## The guests

They are not the same size, and that matters: some hiding places only fit one of them.

<table>
<tr>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/driver.jpg" alt="The Driver" width="100%"><br><b>The Driver</b><br>Lies down in low places where nobody else fits.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/nerd.jpg" alt="The Nerd" width="100%"><br><b>The Nerd</b><br>Slips into gaps that are too narrow for the others.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/tourist.jpg" alt="The Tourist" width="100%"><br><b>The Tourist</b><br>Small, and did not book this.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/bro.jpg" alt="The Bro" width="100%"><br><b>The Bro</b><br>Would rather take the chair along.</td>
</tr>
</table>

Each of them can also do one thing that the others cannot. Handy, but never needed: every team can get everywhere.

| | Ability | What it does | How often |
|---|---|---|---|
| The Driver | Car key | The car outside honks for 15 seconds, and he goes to look. Not when he is right behind somebody. | Once a night |
| The Nerd | Suitcase | A fourth slot, for everything that is not heavy. | Always |
| The Tourist | Camera | The flash blinds him for 3 seconds. A photo of his minion makes it let go. Be close, and have them in the picture. | 3 photos a night |
| The Bro | Gym bag | Heavy things slow him down less, and one fits in his bag. No running with a full bag. | Always |

## Gerald's shop

<p align="center"><img src="Plan/Pictures/gerald.jpg" alt="Gerald behind his window, with his goods on the table" width="100%"></p>

| | Coins | What it does |
|---|---|---|
| Torch | 5 | Light. He sees it too. |
| Broom | 10 | Knocks him down once, and breaks. Works on his minion too. |
| Bell | 12 | Two of them. Shake one, and the other one rings. |
| Rope | 15 | Two ends. Hold it tight with a friend, and he falls over it. |
| Horn | 25 | He runs, and his minion lets go of your friend. Good for two blows. |
| Spell | 30 | To read aloud at the sealed door of the library. |
| Night goggles | 40 | For the dark. They do not last the night. |
| Welder | 70 | Opens the bath house, which is welded shut. |
| Crowbar | 80 | Breaks the planks before the dining hall. |
| Dynamite | 100 | For the front door. He only sells it when he has back what is his. |

## Play together

One player chooses **MAKE A LOBBY**. The others type the address that it shows and choose **JOIN**.

In the lobby you choose who you are and the colour of your name: white, red, green, blue, yellow, pink, purple or rainbow. Everybody sees it in the game.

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
| Slots | 1, 2, 3, and 4 for the suitcase of the Nerd | D-pad left and right |
| Your ability | Q | D-pad up |
| Get loose from the cross | A and D in turn | Left and right trigger in turn |
| Focus | Z or right button | Press left stick |
| Talk | V | Left shoulder |
| Point | T or middle button | Press right stick |

You can change them all in the settings. There is also a calm camera.

## How far it is

Version 0.9.5 goes from the first night to the front door.

- Tried: alone for three nights, and with two players on one computer for two nights.
- Not tried yet: two real computers in different houses.
- The code in this repository is still that of 0.8.2. The download is newer.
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
