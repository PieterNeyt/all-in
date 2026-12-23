# Round 2: what the first two real players said (23 Dec, played film + Hall until tied, over the network)

Unity 6000.7.1f1 project, URP 17 Forward+. Co-op horror comedy, two players (thin nerd, big one), a polite very wrong host, two computer friends (gym bro and Pip the tourist). Read `CLAUDE.md`, `techniques.md` (parts you need) and the files you own before you change anything. Photos are in `Drafts/Round2/photos` (look at them with Read).

## Feedback, literally (Dutch, translated)
FILM: at the start you can see past the picture at the sides; quality of the intro video is bad; going through the gate to the entrance is glitchy; textures glitch when the door shuts.
HALL: glitchy textures while walking in, and make sure you already see the hall there; upstairs is strange and empty; put some kind of windows here (blind-arches.png); layout of the lower hall is odd, bring more logic in it; things go through each other (rugs.png); stair post looks odd (stair-post.png, our guess).
STORY: far too much talking at the start, let the host come sooner; far too much talking upstairs: say something small in front of the clock, then straight to the rooms, let the rest talk while walking; the friends stand still too long and talk too much about things we cannot see; friends talk through each other, hard to understand; he mentions many names, who are they; when he puts you in your room it must go much faster: welcome to your room, then immediately tie. After tying: he runs away backwards, mega creepy and mega fast (500 percent), the door flies open, he keeps looking at you while he runs, with sudden tense music.
FRIENDS: the computer friends look very strangely and do not go on with the story fast enough; go into the room faster; when standing at a room, we must not be able to get into the room of the two others; when one player goes to the next room and the other stays behind, push that one along to the room, and turn them the right way.
ROOMS AND DOORS: doors have too much black around them (black-doorway.png); after the door of the room shuts it is suddenly completely dark (dark-room.png); behind the upper door you can see through the walls into the hall (through-the-wall.png); the bedroom is too perfect, make it more random.
FIGURES: the nerd holds the suitcase strangely; hat is invisible from below; underside of the big one is naked; the chain must connect your arms, not the waists.
HANDS AND SCREEN: carrying somebody is bad for the one on top or below; text of the secret note is see-through and hard to read; an inventory of 3 slots plus the time on screen; a focus mode that lights up everything you can use, so nobody gets stuck on a puzzle.
SOUND: other player's voice must be louder by default and adjustable; the gibberish of the computer characters softer by default and adjustable; every character a clearly different tone; some sighing or rubbing sound is too loud; tense music when he runs away.
GOAL of this build: everything until the scare where you are fetched to the dining hall (Hall, Castle, start of Dinner) good and playable.

## How we work
- You own only the files in your task. Copy them to `Drafts/Round2/<your name>/` with the same path below it (`Drafts/Round2/<name>/Assets/Scripts/X.cs`), change the copies, never anything in `Assets`. New files go there too. Need one or two lines in somebody else's file: put them in `NEEDS.md` in your folder, exact old and new text.
- Never drive the Unity editor (no `unity command`, no play, no builds): only the main session does. Never bake light. No packages.
- Compile outside the editor before you report: all of `Assets/Scripts` (and `Assets/Editor` in a second assembly) with your copies in place of the originals, against the Unity DLLs and `Library/ScriptAssemblies`. A csproj in a `Check/` folder of your own; look how earlier agents did it in `Drafts/Play/*/Sim`. 0 errors.
- Both computers must see the same: the host decides, state goes over `Post<,>`, `NetStage`, `NetWorld`. Whoever joins later sees the truth.
- Game text English, short, simple, funny in a dry way. No AI voices. Code: English, simple, boring, no speculative options, at most one comment line of why. Fix the cause, not the symptom, and check in the code that your explanation is right.
- No gambling, no players losing body parts, nothing sexual. All models own-made in code in the existing style (flat colours, enough detail). Frame rate must not drop.
- Speed counts: about 25 minutes. Do the feedback first, no extras. Finish with something that works.
- Report in at most 250 words: files, what the main session has to run (which Setup/Make), what was tested, what was not.

## Who owns what
1 pace: Story.cs Teller.cs HostActor.cs StoryLinks.cs Stage.cs, Resources/lines.json, StorySetup.cs
2 friends: Npc*.cs Partner.cs NetFriend.cs NpcSetup.cs FriendSetup.cs
3 figures: Editor/Models/People.cs Host.cs Visitor.cs Reviewer.cs, Gait.cs OwnBody.cs Face.cs Chain.cs RemoteBody.cs, Carry pose of the suitcase in Friend.cs/Carrying.cs only through NEEDS.md
4 hall: Editor/HallScene.cs, Editor/Models/Hall.cs HallFurniture.cs HallDecay.cs Castle.cs CastleDress.cs Furniture.cs GreatClock.cs
5 doors: Door.cs ShutDoor.cs Fixed.cs Room.cs RoomLight.cs Rooms.cs, Editor/Models/Stonework.cs Bedroom.cs Corridors.cs RoomMaker.cs
6 film: Intro.cs Opening.cs Plan.cs Walk.cs Passage.cs, Editor/Arrival.cs, Editor/Models/Yard.cs Van.cs Land.cs, AgentScripts/Film.cs film.sh opening.sh
7 sound: Mixer.cs Settings.cs SettingsPage.cs Voice.cs Talk*.cs Ways.cs Ears.cs, Editor/MixerSetup.cs, Editor/Sounds/*
8 hands: Carrying.cs CarryRules.cs Shoulders.cs Friend.cs SecretNotes.cs NoteRules.cs, new Hud*.cs, Editor/CarrySetup.cs NotesSetup.cs CarryModels.cs
9 focus: Keys.cs KeysTab.cs HowPages.cs HowPage.cs Player.cs Pointing.cs PointRules.cs, new Focus*.cs, new shader
