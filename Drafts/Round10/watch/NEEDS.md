# In this order
1. Castle, reach, dining, portal and people are in Assets already; the blocks here fit on that. small may come before or after.
2. `cp -r Drafts/Round10/watch/Assets/. Assets/` (HostSpots, Watching, HostPoses, HostChair)
3. Delete `Assets/Scripts/Chats.cs` and its .meta.
4. `node AgentScripts/fixes.js Drafts/Round10/watch/FIXES.md`, and again with `really`
5. Rebuild the castle: `return CastleSetup.Build();`. The hall and the dining hall need no rebuild.
6. The voices in `Assets/Resources/Voices` of castle.vent*, count, right, three, room*, solved*, failed*, slow*, loud, slam, carried, false, real, set, hour20*, hour22* have no line any more and may go.

# For the others
- castle: a new or moved thing at a place of the host needs a look at HostSpots.cs. The water of the bath has to stay at -0.9: he sits in it up to his chin.
- people: HostPoses works with the joints Hips, Head, arms and legs as they are now. Other lengths: run `bash Check/sim.sh 0` and `node Check/spots.mjs <TEMP>/watchsim/spots.json Check/Shots <numbers>` again.
- reach: AgentScripts/TryEscape.cs line 168 still asks for Physique.High, which is gone.
- Gesture has new values at the end, so nothing else changes. HostSpots: only add at the end, the number is what is kept.
- HostSpeed is 1.9 instead of 1.3 m/s, for every part in which he walks ahead, so also in parts after the dinner that use Teller.Walk.

# To look at by hand
- F-menu: Time/Castle/The host watches. He comes as soon as nobody looks at a place. Every pose once, above all lying under the bed, in the bath and above the cubicle door.
- Does somebody who looks straight at him see him slip away (0.4 s) or the candles go out, and is that not too often?
- The hall: he appears after 18 s (after 6 s for whoever rings or goes upstairs), and tells the rules on the way up. Does that still sound right on the stairs, and do the friends stop in the middle of something?
- A friend who talks with a clear line to one of the two is heard, also behind their back. Through a wall or a shut door he is not said at all.

# Unproven
- Nothing ran in Unity. The poses and the choice of places are the real scripts outside Unity, on the models and boxes of Castle.unity as it was before this round, so without the tiny rooms, the new looks of the host and without the lighting: how well he can be seen in the dark is not known.
- The simulated players walk past random things and look around at random. Not computed: the network, and the hall with the friends.
- "Behind a window or vent" is not there: every pane and every wall behind a vent is solid.

# The computer player (Partner.cs), not changed here
The user says that how the computer plays is really bad. What the code shows, by reading only:
- It starts only 1.25 m behind and after 0.8 s without progress it stands still for 1 s, so it runs, stops and runs.
- OutOfDoorway only works when the leader nearly stands still (below 0.5 m/s). Until then it can stay in the opening, and a castle door does not shut while somebody is in it.
- Left behind it catches up only after 7 m, for 2.5 s, and unseen.
- It never does anything by itself: no looking at things, no walking ahead, no answer to the host.
Somebody has to own this. First: also step out of a doorway while the leader walks on, and one short pause instead of the full second. After that looking around and touching things by itself.
