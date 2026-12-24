# net: needs
## In this order
1. Copy `net/Assets` over the project (Crew, RoomBody, FarBody, Roster, CrewSetup), then `node AgentScripts/fixes.js Drafts/Round11/net/FIXES.md really`.
2. Needs night (`NightSave` in Lobby and Menu) and castle (`Ring.Deal` for night) at the same time, or it does not compile.
3. No prefab has to be made again: Person, World and Net keep their components. A new exe for everybody, because the line changed: raise the version (`Application.version`), so that an old exe is refused with words.
4. No models, sounds or old scenes to rebuild.

## What the scene builder (castle) places and connects
- `CrewSetup.Add(player, starts)` makes everything: the four bodies, face, voice, the one camera. `player` is `HallScene.Me()` with its `Hint` set. `starts`: four points 0.9 m apart on the bedroom floor, children of the bedroom room, z the way they look, free for a body 0.34 wide.
- `Pause` and the Mixer as in the other scenes. NO NetStage, Partner, Chain, Arrive, Stage, Story, Hurt or Shoulders.
- The scene is called "Night" and stands in the build settings.
- `House.SpotOf` may never give room -1, also not in a doorway (castle does this).

## For everybody who uses Crew
- `StateOf(body)`: Place, Turn, Speed and Wish are those IN THE ROOM of `At(body)`. The length of Speed is the same everywhere.
- `Loudness` is the voice only. Steps follow from the length of `StateOf(body).Speed`, `Crouched` and `InAir`.
- `Bodies[i]` of somebody else is switched off when his room does not stand here. Never read the transform of another body for a decision: use `At`.
- Whoever leaves: `Bags.DropAll(body)` is called once on the host and he is out of `Playing`. night and hunter look at `Playing` (loot in his hands, prey, tied).
- `Judge(ask, body)` of a Post gets the number of the real sender. Somebody who still waits is not heard.
- Me is fixed for the whole scene. `Post.Stage` and `Post.IsAlone` are only for the old scenes: Stage is null here.
- For the rooms: a thing 10 cm high on a shelf is only seen by Pip (eye 1.25) when it lies within 0.44 m of the edge at 1.6 m, 0.24 m at 2.0 m, 0.17 m at 2.3 m. Every height up to 2.9 m can be touched standing by all four.

## CHOICES
- Alone from the menu you are the Driver. Whoever wants to play alone as somebody else opens the lobby and goes in alone.
- Taking somebody's body in the lobby swaps the two, as it did; not when one of them is ready.
- Coming late or back: you stand in the bedroom, cannot walk, nobody sees or hears you, and you come in at Home. Also at Locked, because then the door is still shut and nobody has been outside.
- Your own body waits when you leave during the night. A stranger first gets a body that nobody had, then that of whoever is away longest.
- Players walk through each other, as before.
- Pip: tall 1.45, crouched 0.95, 0.22 wide. Bro: tall 1.75, crouched 1.05, 0.32 wide. Pip does not fit below 0.8 m, so the Low places stay for the Driver.
- Pointing (key), the magnifier (hold: see what you can touch), the chain and the private papers do not work in the night: the plan does not ask for them. Their pages are still in HOW TO PLAY.
- Somebody in a room that does not stand on this computer is not heard. `House.Hear` could give him a doorway later.

## WANTS
None open. The menu for whoever plays alone is in night/FIXES.md; its blocks and those of net fit together.

## Code that assumes two, and what the night still meets
Met, and changed here: Session, NetPlayer, Lobby, Post, TalkNet, Hud, `Session.Travel` (Passage waits for the furthest).
Met, harmless without a NetStage: Player.Place (Crew lets bodies pass through each other), Player.Touch, Pause, Threshold, Pointing, Focus, Guide, PrivateNotes, HuntNet, the doors, chain and friends in NetWorld, DevTools. They look for NetStage and do nothing.
Met, wrong if somebody uses it: `Heard` hangs on every Mixer and only knows two bodies of a NetStage. In the night `Heard.Listen` hears no players: the hunter must use Crew.
Not met, all old scenes: Partner, Chain, Shoulders, Hurt, Carrying, CarryRules, Guestbook, BookRules, BookWatch, Album, Evening, Moving, Dinner*, Cellar*, Below*, Escape*, Home, Stay, ComputerBody, HuntGame, HuntRules, HuntScreen, Note*, LateCatch, the RoomGames (Arched, Bath, Chair, Clock, Gallery, Library, Shrinking), RemoteBody, NetStage, NetFriend.

## NOT proven
- Nothing ran in Unity and nothing over a real network: no lobby seen, no two computers, let alone four. The simulation proves the rules of Roster with a copy of the gate of Session, the way of a body from room to room, and the angles of reach.
- Codes (Unity Cloud): the card now carries the id of the service, so that the right one is removed. Only read in the code of the package, not tried.
- The sheet of the lobby was laid out with numbers and not looked at.
- Testing on one computer: every exe there has the same Person, so a second guest exe pushes the first one out as "back again". One host exe, one guest exe and the editor as second guest do work, because the editor has its own number.
- The size of Pip and Bro is calculated from People.cs, not walked through doors, stairs or furniture.

## To run again
`bash Drafts/Round11/check.sh castle night net` and `bash Drafts/Round11/net/Check/sim.sh`. Last result: all game scripts of the three together 0 errors; the editor scripts stop at `LootSetup`, which loot has still to make for castle/NightSetup.cs. The editor scripts of net (CrewSetup) compiled earlier with 0 errors. `Check/stub` is no longer needed.
