# Building the rest of the game: rules for every part

The game: co-op horror comedy for 2 people over the network (the thin IT nerd, eye 1.76 m, and the big one, eye 1.40 m, fits under tables). Alone, the computer plays the other body (`Partner`). The gym bro and the tiny tourist (Pip) are played by the computer (`Npc`). One polite, very wrong host.
Read first: `CLAUDE.md`, `Plan/PLAN.md`, `Plan/KAMERS.md`, your chapters in `Plan/SCRIPT.md` (the lines marked with a light bulb are approved: use them), `Drafts/Rooms/BRIEF.md`. Then the code that already works: `Assets/Scripts/Teller.cs`, `Story.cs`, `Stage.cs`, `StoryLinks.cs`, `HostActor.cs`, `Sight.cs`, `Net/NetStage.cs`, `Net/Session.cs`, `Door.cs`, `Fixed.cs`, `Room.cs`, `Assets/Editor/StorySetup.cs`, `Assets/Editor/HallScene.cs`, `Drafts/Play/Common/*`.

## The parts, each its own scene
1. `Hall` (works): arrival to tied together. Its end calls the next scene.
2. `Castle`: walking around from six to midnight, the ring turns every hour.
3. `Dinner`: midnight, the table, "Set the table", the way back, drugged.
4. `Cellar`: getting loose, the guest book, the junctions, Gerald.
5. `Below`: the kitchen and the Guest Comfort Room (gore, torture machines), between the cellar and the last corridor.
6. `Escape`: Pip, the bro, the gate. Then `Home`: the drive, and the menu after the credits.
Going on: only on the machine that decides, `Session.Go("Name")`.

## How a part is made
- One class that inherits `Teller` (like `Story`): the story of your part as coroutines, `State.Step` says how far. `Stage` and `HostActor` show State on both machines; `NetStage` sends it. `Begin()` is called when everybody can walk.
- Things that both computers must agree on: `Post<TState, TAsk>` in `Drafts/Play/Common/Post.cs`. The host decides, the guest asks and shows. Someone can come in late or leave at any moment: State must always hold the whole truth.
- An editor class `<Part>Setup` that builds the whole scene by code, reusing `StorySetup`, `PlaySetup`, `FriendSetup`, `NetSetup`, `MixerSetup`, `NpcSetup` and the room prefabs in `Assets/Rooms`. Change nothing in those files; need something made public or changed, put it in `<Part>.patch` (`patch -p1`, as small as possible) and say so.
- Your lines in `<part>.json`, same form as `Assets/Resources/lines.json`, with ids that start with your part's name. Lines of the nerd and the big one marked with headphones in the script are only said when the computer plays that body.
- Sounds: use what is in `Assets/Sounds` through `Mixer.Here`; list what is missing with a short description, do not make them.
- `Tune` sliders for whatever needs tuning, `Tune.Button` to jump to each step.

## What makes it good
- Every puzzle needs both players, uses that one is tall and thin and the other low and strong, and can never get stuck: hints come by themselves, a lost object returns, whoever plays alone can finish it (the computer body does its half).
- Being late or caught always means something happens to you that is fun or scary, never a dead screen.
- Scary comes from silence, from what changed when nobody looked, and from sound that comes from the right place. Few jump scares, never on a fixed beat.
- On screen only the dot, a hint of a few words and subtitles. English in the game. Keyboard: AZERTY and QWERTY both work through the existing `Press` and `Player` input.
- No gambling. Players never lose body parts. Nothing sexual.
- 60 frames a second on an integrated Intel GPU: shadows are the dearest thing. At most 2 lamps with shadow lit at once, no per-frame allocation, no physics rays in bulk.

## Working rules
- Write only in your own folder. Never touch `Assets`, no Play Mode, no light baking, no builds, no packages, no git; delete nothing of others. The lead installs and tests in the editor.
- Compile outside the editor against the project's DLLs (see `Drafts/Play/Hunt/HuntSim` and `Drafts/Play/Talk/TalkSim` for how others did it). The editor is shared: at most one dry run at the very end.
- Put the rules in plain C# without Unity where that is natural, and play them through with a small simulation (stuck states, both roles, alone, someone leaves).
- Simple, boring, explicit code. No flags for the future, no fallbacks, hardly any comments: at most one line that says why.
- Save in steps; the computer has crashed before. Report in at most 15 lines: files, exact wiring steps, what is tested and how, what is not, missing sounds, open questions.
