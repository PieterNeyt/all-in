# headcount: state when the session was stopped (24-12)
Task: replace the puzzle of the dining hall by THE HEADCOUNT. Read Plan/HORROR.md, Drafts/Round10/BRIEF.md, CLAUDE.md, techniques.md, Plan/FEEDBACK-24-12.md, then DESIGN.md here.

## Finished (written, NEVER compiled or run)
- Assets/Scripts/Fate.cs, FateLine.cs : the shared evening state, line "fate", PlayerPrefs, dev menu "Fate/...".
- DESIGN.md : the evening moment by moment. INTERFACE.md : for stayed, stalk, dread.
## Not started
Everything of the play: rules, simulation, show, mirror, hunt, screen, mate, setup, texts, FIXES.md, NEEDS.md, Check/, AgentScripts. Folders are empty. Live Assets untouched, so the old card puzzle is still in the game.
Fate does nothing yet without the Chapters.cs blocks below. No process of mine is running.

## Next steps
1. Check/check.sh after the example Drafts/Round10/dining/Check/check.sh: copies Assets to TEMP, applies FIXES.md, lays my Assets over it, builds Editor.csproj (Drafts/Round6/film/Check) with Unity's own dotnet. Add dread's Fear.cs + Stub/Dread.cs and stayed's stubs to the COPY only. Compile Fate first.
2. FIXES.md for Chapters.cs: Choose -> FateLine.GoBack(Next); where Enter calls PrivateNotes.Remember(scene.name) -> also FateLine.Remember(scene.name); Continue: keep the fate only if that part kept something (KeptKey not empty), otherwise GoBack.
3. CountRules.cs + CountGround.cs: plain C# without UnityEngine, like DinnerRules (state, wishes, News queue, Step(delta, senses)); senses per tick = who sees which Stayed / double / Copy, given by Unity or by the sim. Then Check/Sim: thousands of evenings (alone, two, one passive, both clumsy, one leaves). Goal: caught about once, 90% out by the second try, 6-9 min, never stuck.
4. Unity side: Headcount.cs (own Post line "headcount"), CountShow, CountLid (mirror), CountScreen, CountThing (IUsable), CountTalk, DinnerMate anew, editor CountLay.
5. Trim: Dinner.cs (step Puzzle -> Headcount, Fifth out, Reward -> way out), DinnerRules, DinnerTable, DinnerShow, DinnerNight, DinnerLay, DinnerSetup, DinnerNightSetup, dinner.json; DiningHall.cs: boards "Guest 1..8", signs and lit signs out, 3 chairs in. Parked night steps (WayBack..Drugged) stay.
6. TryDinner.cs, TryTwo.cs, NEEDS.md, dry run `node AgentScripts/fixes.js <FIXES.md>` with 0 miss (from the project root).

## Things found out
- Dinner.Dreads, dinner.Starts (DinnerSetup) and the numbers in Jump are indexed by DinnerStep: 12 entries, change all together.
- Also use dinner things: Ending/Stay.cs CountCards, Ending/Bill.cs "Wrong cards at dinner", PrivateNotes.cs, NoteMate.cs, NoteWatch.cs, MixerSetup.cs (DinnerNight.Sounds), CheapShadows.cs, TrailerActor.cs, AgentScripts ChainReach/TryLate/TryNight/TryDinner/TryTwo.
- DinnerSetup checks its lists Groups and Sounds at build: remove what goes, add what comes. New lines need their voices generated again.
- Voice.Of(speaker) gives the FIRST voice with that name: the Copy has the same Speaker, so it needs its own voice, called directly, from shared state on both computers.
- DinnerTable.GetUp stands you up as soon as you push the stick: it may not do so under the napkin. DinnerBodies puts the body on the chair in DinnerState.Seats; use that for being caught.
- Struggling under the napkin has no thing to aim at: read Keys.Held(Do.X) yourself and Ask every 0.4 s. Player.More fires once and is no progress, so "Serve" needs IsHeld.
- The old bell cord hangs behind the sideboard (-8.05, z 1), out of reach: hang the rope of the chandelier elsewhere (post at x -5.3 near z 1). Lowest point of the lamp is 3.2 m, ring 0.6 m higher; about 2.15 m down is just above the table.
- Mirror plan: small camera (about 512), at the eye, looking back, picture flipped, own culling mask, far clip 7 m, no shadows, only while a lid is carried, every 3rd frame. Hide the Copy and raise the heads just before the render, put back after.
- Inside Teller classes write global::Dread (a property has that name).
- fixes.js does not match files below AgentScripts: deliver those whole.
- Player.Haste and the new Partner come from Drafts/Round10/partner; Errand (list of points) still exists there.
- No setting "Gentle" in live Assets; dread counts on one.
## Tried and failed
Nothing: no code of the play was tried. Time went into reading.
