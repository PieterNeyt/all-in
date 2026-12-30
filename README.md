<p align="center"><img src="Plan/Pictures/banner.jpg" alt="All In: four guests stand in the great hall, and the host looks at them" width="100%"></p>

<p align="center">
<b>A co-op horror looting game for one to four players.</b><br>
You only hear each other when you are near. So does he.
</p>

<p align="center">
<a href="https://github.com/PieterNeyt/all-in/releases/latest/download/All.In.zip"><img src="https://img.shields.io/badge/DOWNLOAD-Windows%20%C2%B7%20592%20MB-c01f28?style=for-the-badge" alt="Download for Windows, 592 MB"></a>
<a href="https://github.com/PieterNeyt/all-in/releases"><img src="https://img.shields.io/github/v/release/PieterNeyt/all-in?style=for-the-badge&label=version&color=3a2a24" alt="Newest version"></a>
<img src="https://img.shields.io/badge/players-1%20to%204-3a2a24?style=for-the-badge" alt="1 to 4 players">
<img src="https://img.shields.io/badge/Unity-6000.7-3a2a24?style=for-the-badge" alt="Unity 6000.7">
</p>

<p align="center"><sub>Unzip it completely and start <code>All In.exe</code>. Does Windows warn about an unknown publisher? More info, then Run anyway.</sub></p>

## One night

You are guests in a crooked castle, and you cannot leave. The front door only gives way to a bomb, and its parts are all over the castle. So every night you go out: for loot, and for the bomb.

<table>
<tr>
<td width="33%" valign="top"><img src="Plan/Pictures/walk.gif" alt="The big guest carries a skeleton while the host follows" width="100%"><br><b>1. Loot</b><br>Eight minutes until midnight, six in the first night. Small things fit in your slots, a skeleton takes both arms.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/porter.jpg" alt="The porter, covered in keys, points from behind his desk" width="100%"><br><b>2. Do the tasks</b><br>Ask the porter in the great hall. Bring him the luggage that a task leaves behind, and he gives you a bomb part, coins, a tool or an open door.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/hide.gif" alt="The host stands behind a guest who hides" width="100%"><br><b>3. Hide</b><br>He walks around too. He begins slow and polite, and gets worse with every hour.</td>
</tr>
<tr>
<td width="33%" valign="top"><img src="Plan/Pictures/home.gif" alt="A guest comes home and the door shuts" width="100%"><br><b>4. Be back in time</b><br>Everybody in and the bedroom door shut before midnight. The rooms lie in another order every night.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/sell.gif" alt="A basket with a skeleton goes up to Gerald" width="100%"><br><b>5. Sell</b><br>Gerald, behind your window, buys your loot and sells you tools.</td>
<td width="33%" valign="top"><img src="Plan/Pictures/weld.jpg" alt="A guest burns a welded door open" width="100%"><br><b>6. Go deeper</b><br>Open the rooms that are sealed, welded, boarded up, or that want a tooth.</td>
</tr>
</table>

```mermaid
flowchart LR
    A([Open your door]) --> B[Loot and tasks]
    B --> C{Back before midnight?}
    C -- yes --> D[Sell to Gerald, buy tools]
    C -- caught --> E[On a hook or a cross]
    E -- work loose, or a friend helps --> B
    D --> A
    D -- the bomb is finished --> G([The last day])
```

**Caught?** Then you hang on a hook or a cross. Press left and right in turn, or wait for a friend, who is faster. You have three lives a night. Dead? Your friends can carry your body to the witch room and bring you back.

**The bomb** needs 5 parts alone, 6 with two, and 7 with three or four players. Then comes the last day: get it to the front door.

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

## Who else lives here

<table>
<tr>
<td width="50%" valign="top"><img src="Plan/Pictures/pitboss.jpg" alt="The pit boss laughs behind his table with skulls" width="100%"><br><b>The pit boss</b><br>Dice, skulls or the wheel, for your own coins. He turns the lamp off while he shuffles. Win too much and he rings for the demon.</td>
<td width="50%" valign="top"><img src="Plan/Pictures/bride.jpg" alt="A stone bride stands in a corridor" width="100%"><br><b>The Bride</b><br>Stone, as long as somebody looks at her.</td>
</tr>
<tr>
<td width="50%" valign="top"><img src="Plan/Pictures/teller.jpg" alt="The fortune teller with her many hands and her cards" width="100%"><br><b>Visitors</b><br>Between the nights somebody may knock. The fortune teller has a card for each of you, and not every card is kind.</td>
<td width="50%" valign="top"><img src="Plan/Pictures/glutton.jpg" alt="A huge face in the wall with its mouth open" width="100%"><br><b>The Glutton</b><br>He eats loot. What is behind him, you have to see for yourself.</td>
</tr>
</table>

There is also a cleaning lady with a cart. Do not walk over her wet floor. If you end up in the cart, a friend can pull you out.

## The guests

They are not the same size, so some hiding places only fit one of them. And each can do something that the others cannot.

<table>
<tr>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/driver.jpg" alt="The Driver" width="100%"><br><b>The Driver</b><br>Fits in low places. Once a night his car honks, and the demon goes to look.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/nerd.jpg" alt="The Nerd" width="100%"><br><b>The Nerd</b><br>Slips into narrow gaps. A suitcase gives one slot more.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/tourist.jpg" alt="The Tourist" width="100%"><br><b>The Tourist</b><br>Small. The flash of the camera blinds the demon, three times a night.</td>
<td width="25%" align="center" valign="top"><img src="Plan/Pictures/bro.jpg" alt="The Bro" width="100%"><br><b>The Bro</b><br>Fast with heavy things, and one of them fits in the gym bag.</td>
</tr>
</table>

## Gerald's shop

These are the prices for three or four players. Alone you pay half, with two you pay three quarters.

| Tool | Coins | What it does |
|---|---|---|
| Torch | 5 | Light. The demon sees it too. |
| Chalk | 5 | Draw arrows and signs on walls, doors and floors. |
| Broom | 10 | Knocks him down for 2 seconds. Works once. |
| Rope | 15 | Tie it in a doorway: he trips and lies there for 5 seconds. Works once. |
| Wind-up mouse | 15 | Its noise lures him away for 10 seconds. |
| Homesick yarn | 15 | Rolls to your bedroom. Follow the red thread. |
| Soul wick | 15 | Brings a dead friend back, at the kettle in the witch room. |
| Door wedge | 20 | Keeps one door shut for 15 seconds, for you as well. |
| Nosebleed tonic | 20 | A trail of blood leads you to the nearest open task. |
| Horn | 25 | He drops you and runs off. Works twice. |
| Lonely heart | 30 | Leave it in a room, ring the bell and hear the way back. Lasts 2 nights. |
| Night goggles | 40 | Show friends, the demon and fresh footprints. Last 160 seconds a night. |
| Compass | 90 | Points the way to what Gerald has lost. |

| For a door | Coins | Opens |
|---|---|---|
| Spell | 30 | The library. Read it aloud. |
| Welder | 70 | The bath house. |
| Crowbar | 80 | The dining hall. |
| Golden tooth | 90 | The throne room. |

You can also throw what you hold. The heavier it is, the less far it goes, and a hit knocks the demon down for a moment.

<p align="center"><img src="Plan/Pictures/throw.jpg" alt="A helmet is about to be thrown: dots show where it will land" width="80%"></p>

## Play together

Everybody chooses **WITH FRIENDS**. One player takes **NEW NIGHT** or **CONTINUE YOUR NIGHT** and gets an address. The others type that address and choose **JOIN**.

- Everybody needs the same version of the game.
- In the same house: the same network is enough.
- From different houses: everybody needs [Tailscale](https://tailscale.com), and the host shares their computer in it.
- It does not work? `HELP.txt` in the zip (in Dutch) goes through it step by step.

## Keys

| | Keyboard and mouse | Gamepad |
|---|---|---|
| Walk | WASD or arrows | Left stick |
| Run, crouch, jump | Shift, Ctrl or C, Space | Left trigger, B, A |
| Open, take, touch | E | X |
| Use what you hold | Left button or R | Right shoulder |
| Put down (tap) or throw (hold) | G | Right trigger |
| What only your guest can do | Q | D-pad up |
| Tools | 1, 2 | D-pad left and right |
| Loot | 3, 4, 5, and 6 for the Nerd | D-pad left and right |
| Light up loot (hold) | Right button or F | Press left stick |
| Talk | V | Left shoulder |
| Whistle for your friends | H | |
| Act something out (hold) | B | Select |
| Logbook | L | D-pad down |

You can change them all in the settings. Few flashes and a calm camera are there as well.

## How far it is

Version 0.9.11 can be played from the first night to the way out.

- Tried: alone, and with two players on one computer, one night and the last day.
- Not tried in this version: three or four players, and computers in different houses.
- Saved games of older versions do not work, and everybody needs the same version.
- Did you choose other keys for "Use" or the slots before? Choose them again.

## The code

This repository holds the source: the code, the shaders, the recordings, the tests and the plans. Nearly everything else is made from that code with the tools in `Assets/Editor`: the models, the rooms, most of the sounds, and the scene of the night. Those files are more than 4 GB together, too much for git, so they are in a separate zip. Only want to play? Take the [download](https://github.com/PieterNeyt/all-in/releases/latest).

### Open the whole game in Unity

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once, before you clone.
2. Run `git clone --branch v0.9.11 https://github.com/PieterNeyt/all-in.git`.
3. Download **[All.In.assets.zip](https://github.com/PieterNeyt/all-in/releases/download/v0.9.11/All.In.assets.zip)** (1.8 GB) and unpack it in the folder of the clone, so that its `Assets` folder merges with the one that is there.
4. Open the folder in Unity **6000.7.1f1**. The first time takes a while, because Unity builds its Library.
5. Open `Assets/Scenes/Menu.unity` and press Play.

The zip belongs to the code of 0.9.11. The code of 0.9.12 is not in this repository yet.

| Where | What |
|---|---|
| `Assets/Scripts` | The game. `Assets/Scripts/Night` is the game of the nights. |
| `Assets/Editor` | Makes the models, rooms, sounds and scenes |
| `Plan` | `MASTERPLAN.md` and `BESLIST.md` say what the game has to be (Dutch) |
| `CHANGES.md`, `techniques.md` | What was done and when, and how things are made to look good and run fast |
| `AgentScripts` | Tests, builds and tools |

## Credits

Movement of the demon and the friends: "The 100STYLE Dataset" by Ian Mason, with Sebastian Starke and Taku Komura (https://ianxmason.github.io/100style/, https://doi.org/10.1145/3522618). The friends use the version retargeted by Daniel Holden (https://github.com/orangeduck/100style-retarget). Both are licensed under CC BY 4.0 (https://creativecommons.org/licenses/by/4.0/). Adapted: cut, put on our own bodies and blended.

The demon on four legs: "Wolf" by Quaternius (https://poly.pizza/m/P1gU3Qkr9r), CC0.

Recordings under some of the sounds are CC0, by many makers: see `Assets/Sounds/Real/Credits.txt` and `Assets/Editor/Sounds/Recorded/LICENCES.md`. A few models in the last part of the castle began as CC0 models of Poly Haven and OpenGameArt: see `Assets/Editor/Models/Free/LICENCES.md`.

Made with Claude Code.
