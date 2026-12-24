# stalk: state on 24-12 (stopped early, only this file exists)
Part: make the 150 s in the castle (lightly the hall before it) frightening, give Barnaby (0, Bro) and Pip (1, Tourist) a real part, the Copy, late at midnight.
**Finished:** reading, web research, design below. **Not begun:** any code, compile, simulation, FIXES, pictures. Nothing below is tried; numbers are chosen by reasoning.
Read first: Plan/HORROR.md, Round10/BRIEF.md, CLAUDE.md, techniques.md, INTERFACE.md of stayed / headcount / dread, culling/NEEDS.md. Rules: write only in this folder, never run Unity.

## Next steps
1. DESIGN.md (from "The evening"). 2. Assets/Scripts: `Haunting` (pure rules with delegates, like Watching), `HauntSpots` (table per room), `Haunt : Post<HauntState,HauntAsk>` on the Castle object, `Trail`/`Tagalong` (pure walker). 3. Assets/Editor/HauntSetup, called in CastleSetup.Build after `CatchSetup.Add`, before `NetSetup.AddStage`. 4. Assets/Resources/Parts/stalk.json (short lines, ids `stalk.*`, not `npc.*`). 5. FIXES.md, dry run 0 miss: `node AgentScripts/fixes.js Drafts/Round10/stalk/FIXES.md`. 6. AgentScripts/TryHaunt.cs (pattern: TryCastle.cs) + Tune buttons per moment. 7. Check/: copy watch/Check/check.sh; add Fear.cs + Stub/Dread.cs (dread), Fate + FateLine (headcount), the stubs of stayed; deliver none of those. Simulation: copy watch/Check/Sim (real rooms, walks of 150 s). 8. NEEDS.md, report of at most 12 lines.
Still unread: NetFriend, NetStage, NpcPose/NpcAct (is there a wave?), CastleLamps, HostChair, FriendSetup, NetSetup, CatchSetup, Teller/StoryLinks (subtitles).

## The evening (seconds since the start; use (Clock-18)*25, so that Continue works)
0-30 ordinary, 30-70 wrong, 70-105 doubt, 105-120 one great fright, 120-135 silence, 135-150 the clock. About six slots: 18-26 friend found, 38-46, 55-65, 72-82, 88-98 the knock, 106-118 fright; sometimes one quiet moment in the clock part. 5 to 7 in all.
One director decides everything: one thing at a time, no trick twice, order and variants differ per seed. Every moment has a time limit; not seen = withdrawn, another trick takes the slot. It counts when seen or heard. While busy, in a fright or in the silence the host may not appear (`may` of `Watching.Step`). Clear sightings of host + Copy at most 4: host 2 (now `mostClear = chance.Next(3, 5)` in Watching.cs), mine 2.

## The moments (what you SEE)
- **Found**: a friend stands or sits somewhere in a room, looks up, walks along. After about 10 s WalkedAlong; also FoundInRoom.
- **Hides**: something bangs on a shut door; the friend slips behind you and looks past you. HidBehindYou.
- **Photo**: Pip takes a picture; only in that single flash (0.14 s) a Stayed stands at the dark end.
- **Missing**: the friend behind you is no longer there; on the floor lies a folded napkin (model "Ending napkin"). WentMissing.
- **The chair** (show it clean first): the same dining chair near the door of successive rooms: empty; then with your coat and name card; then a Stayed under a napkin sits in it, gone when you look again. This is also "room as before, one thing wrong" and "Stayed among the furniture".
- **The other one**: at the end of a long corridor (Arched, Gallery, Shrinking; 10 m or more) your partner waves while your partner is on your chain. Each screen shows the body of the OTHER player: the one allowed different picture. Candles out for a moment (Evening `State.Blinks++`) when somebody comes within 8 m. SawOther.
- **Late step**: `Dread.Copies` behind you, and the friend beside you stops, stares past you at an empty spot and backs away. HeardStep. Needs a friend along.
- **Follower**: the copied friend comes from behind, repeats your stops, head and crouch 0.9 s later, never blinks (CopyBody.Wrong about 0.3), gone when unseen. Only while the real one is not along.
- **Mirror**: shows the room and your partner, but not you. Idea: small camera (256x384, no shadows, every other frame, at most 8 s, only near and visible) that leaves out your own body. Cost not measured; stayed offers no mirror.
- **The knock**: at a shut, unlocked door of the current room that does not lead to Stone a friend begs, while that friend stands beside you or was just seen elsewhere; two feet in the strip of light, the handle moves. KnockWasReal is random. Opened = Moving's State.Port is that port: real one stands at `PortOf(room,port).TransformPoint(0,0,1.3)` and joins, the one beside you is gone when unseen; Copy: empty and dark. Ignored for 14 s or left by another door = not opened. The door works as always, so nobody is blocked. Set KnockHeard, KnockWasReal, KnockOpened together at the end.
- **Great fright** (one of three): lamps go out one by one with a figure closer each time; the seated Stayed stands up before you; the follower unfolds. First `Dread.Hush`, then `Dread.Fright` (false = used up, count on it). None when `Settings.JumpScares` is off: a quiet moment instead.
- **Late at midnight**: from about the eighth stroke a Stayed sits in the chair of the body that is not at the table; set `Fate.LateChair` to that body.
- **Hall**: at most one light touch, for example the existing Unease figure.

## Friends walking along
Own walker: follow the crumbs of a player (2.4 m behind, the second 3.4 m), so it never needs a path. Closer (1.2 m) and running while a door is open. Step aside below 0.55 m if `Sight.IsFree`. Use Gait + NpcBody for the body.
NO CharacterController: `Door.IsSomebodyIn` counts any, and would keep doors open. NetFriend (20 Hz, `NetStage.Friends`) reads one in Awake/PassThrough: small fix needed, or an own sync.
A door shuts 0.4 s after both players passed (swing 0.7 s) and the old room is parked at y -1000. A friend left behind: place it inside the new door when unseen and 2 m or more from players; not possible within 6 s = missing. Speak only when visible, except the knock. Each needs its own `Voice` (castle has only Host and Guest).

## Learned from the code
- Only the current room and the one behind the open door are shown; ask for figures only there. Dining hall never moves. Rooms 6, 7 are gone; 10 is only a locked door.
- Post: `Judge` on the deciding machine; `Heard(before)`, before == null = late join; `Changed()` sends; State and Ask must be [Serializable].
- `Sight.Floor` allocates (RaycastAll): only at a choice, not per frame. `Sees`, `SeesFace`, `IsFree` do not. The computer's eyes do not count (`NetStage.Now.Partner.enabled && player == NetStage.Now.Other`).
- Evening writes `Now.LampsOut` every frame (0 when anybody moves): lamps for the fright need a block there. In Evening write `global::Dread.`.
- Keep spots away from the places in HostSpots.cs and the small doors (small/NEEDS.md). Maps and places: watch/Check/Shots/map *.png, `node watch/Check/where.mjs`.
- partner replaces Partner.cs, culling and partner have FIXES too: check overlap.

## Learned from other games (principles, from articles)
Exit 8 / P.T.: show the clean version a few times first, change one thing, no music. Lethal Company: a mimic copies movement and has no obvious tell, so you doubt your friend. Amnesia: not in full light, come close and withdraw, repetition kills fear, sound does most. Little found on Visage and Phasmophobia.
Sources: adrianhon.substack.com/p/the-exit-8, popmatters.com/the-exit-8-kotake-create, itemlevel.net/lethal-company-masked-mimic-guide, gamedeveloper.com/design/four-ways-to-design-for-horror-from-i-amnesia-i-dev-frictional-games

## What the others must provide
- **stayed**: real StayedBody, CopyBody, UnfoldedBody (now stubs) and StayedSetup.cs (named in INTERFACE.md, did not exist yet); Guest(which, floor, turn), MakeCopy, CopyModel for Nerd and Belly from 8 m, Unfolded.
- **headcount**: Fate + FateLine in Assets first; shows LateChair and uses Shared and the knock at dinner.
- **dread**: real Dread.cs; Copies, Hush, Fright, Watched, Level; Knock at the door, BreathIn at the seated one.
- **culling**: things that set forceRenderingOff need their own script. **partner**: `Startle(place)` for the computer at a moment. **Editor**: babble clips for `stalk.*` (VoiceSound.MakeNew), CastleSetup.Build again.
