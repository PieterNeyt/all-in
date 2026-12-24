# In this order
1. After castle, dining, people, watch and small (all in Assets). Before or after surface: compiled with and without it.
2. `cp -r Drafts/Round10/notes/Assets/. Assets/`. It replaces NoteRules.cs and adds NotePairs, NoteTimes, NoteCounter, NoteWatch, NoteMate, NoteSheet, NotePage, PrivateNotes and Resources/Parts/notes.json.
3. `node AgentScripts/fixes.js Drafts/Round10/notes/FIXES.md`, and again with `really`. 26 blocks, 0 miss.
4. Delete with their .meta: Assets/Scripts/SecretNotes.cs, Assets/Editor/NotesSetup.cs.
5. Rebuild the hall. Otherwise the object "Secret notes" stays in Hall.unity with a missing script. Castle and Dinner need no rebuild for this: PrivateNotes makes itself, like Hud and Guide.
6. `VoiceSound.MakeNew()`: the 23 new lines of the host are silent without it.
7. Check: `bash Drafts/Round10/notes/Check/check.sh`. Pictures again: `node Drafts/Round10/notes/Check/draw.mjs` (needs Chrome).

# For the others
- The state of PrivateNotes goes over the line "notes". Both computers need the same build: the place in NotePair.All is what is sent.
- N (gamepad: the same button) is still the plan in the castle, but now on letting go while a paper is open. Holding it shows the paper to the friend.
- Partner has a new field Ducks. NoteMate uses Errand (stand still, 9 s at most) and Glance.

# To look at by hand (F-menu, Notes: A pair now, The last page)
- Hall: the first paper comes right after he has fled. Does it take away from the scare? `Last` in Story.cs went from 3.5 to 8 s.
- With two computers: hold N. The friend gets it, the host says "That was private." a moment later, and the guest sees the last page as well.
- Nodding, shaking, looking over a shoulder with a mouse and with a stick: are three nods counted as three?
- Alone: tug, crouch, jump, look up, nod, shake, stand still, eat. Can you see that it does something odd, and does it go on walking afterwards?
- Table: the paper is only on the screen ("UNDER YOUR PLATE"). Nothing lies under the plate itself.
- Table: does the longer meal drag? About 7 s for the paper and two more lines of the host.
- A small room with the paper "Step inside": does the doorway count as inside at the right moment?

# Unproven
- Nothing ran in Unity, and no network was tried. Compiled on a copy; the rules, the timing and the counting of nods were played outside Unity with imitated people.
- What a real body looks like to NoteWatch (degrees, metres, seconds) is chosen by reasoning, not measured. The numbers stand in NotePairs.cs.
- Pictures are drawn in a browser with the fonts and the measures of the game. Unity may break a line elsewhere.
- Frame rate not measured. A few angles and distances for two bodies per frame, and only on the deciding computer; one look through walls when somebody faces the host.
