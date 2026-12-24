# In this order
1. Castle, reach, dining, portal, people, watch and surface are in Assets already; the blocks fit on that. small may come before or after.
2. `cp -r Drafts/Round10/words/Assets/. Assets/` (Reading.cs, KeyNames.cs) and `cp Drafts/Round10/words/AgentScripts/TryGuide.cs AgentScripts/`
3. `node AgentScripts/fixes.js Drafts/Round10/words/FIXES.md`, and again with `really`
4. `return VoiceSound.Make();` in the editor: lines were changed and removed, and the babble follows the words. MakeNew is not enough.
5. No scene and no model has to be rebuilt.
6. notes after this: its FIXES.md without the blocks of Guide.cs, GuidePaper.cs and Hud.cs, then `FIXES-notes.md` of this folder. Tried on a copy with notes as it was at 01:10: 0 miss, 0 errors. If notes changes after that, try again: `bash Check/check.sh notes`.

# For the others
- One text at a time: whoever has words asks `Reading.May(Claim.X)` every frame as long as it wants to be read, and lets its clock stand still when the answer is no. First to last: Speech, Note, Asked (Focus), News, Prompt, Hint, Plan, Lesson.
- Two of the same rank do not see each other: a notice about the network and one about the microphone can stand there together, at the top and at the bottom left.
- notes: the plan has no room for a letter any more. FIXES-notes.md puts your paper on the left in the castle too, and N brings both. The host lines of notes are long; the longest of the others has 68 letters.
- castle, dining: `Door.Waits` is new, for a door that is not locked but has to wait.
- The four `Try` scripts Scratch, Try, TryFocus and TryEscape did not compile before this either and are left out of the check.

# To look at by hand
- Castle: the plan comes after 5 s for 7 s, and for 4 s when the rooms move for the first time. Is that long enough, and does it go away in time?
- Does somebody who has never played find the way without the notices? The black doors, the candles and Focus have to do it now.
- With speech, the line at a thing shows only its key. Is that clear enough at a door?
- French keyboard: Shift, Space, Ctrl; Z Q S D stay.
- Two on the shoulders: "Slower" only when it wobbles, and once or twice how to get down.
- The hall: is the silence of 4 s after the doors right, and are the friends there not too quiet now that they lift and count without words?

# Unproven
- Nothing ran in Unity. The pictures in Check/Shots are drawn in a browser from the places and drawings of the real scripts, on older pictures of the rooms; the layout itself is copied by hand in screens.html, and the widths of the letters may differ a little in Unity.
- The order of the texts (Reading) was only read and compiled, not played, neither alone nor with two computers.
- The key names were tried with the names of the Input System as text, not on a French keyboard.
- The count of words is what the story always says plus the paper and the fixed notices. Chatter of the friends, remarks and lines at things are not in it, before or after.
- Whether it is funny.

# Not done
- The lines extra.* in lines.json are not said anywhere. Left alone.
