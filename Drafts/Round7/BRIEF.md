# Round 7: the version that can be played to the end
Goal: two real players (host + guest over Tailscale) play from the menu to the credits without getting stuck, and it looks and sounds as good as the hall.
Read first: CLAUDE.md, techniques.md, Plan/SCRIPT.md, Drafts/Round2/BRIEF.md (the taste of the players).
Taste: psychological horror with dry humour, polite host; smooth stylised storybook, slightly decayed, not grainy, not all wood, not too white, never so dark that you do not see where to go; varied joints and wear instead of the same dark lines everywhere; short lines, nobody talks over anybody; never long without control; nobody ever without a clue what to do. No gambling, no players losing limbs, nothing sexual, no AI voices. Text in the game: English. All models and sounds made by our own code.

Rules
- Do NOT use the unity command or the Editor (the main session does), do NOT edit Assets, AgentScripts or Build. Read Assets as it is now.
- The user may be playing on this computer: no heavy processes.
- Every component (MonoBehaviour) that is put in a scene or prefab MUST have a file with the name of its class. Otherwise the built game crashes on that scene. No fields under #if in serialized classes.
- New files: Drafts/Round7/<your part>/Assets/... (same path as in the project). Changes in existing files: small exact blocks in Drafts/Round7/<your part>/FIXES.md: a line with the path Assets/..., then OLD and a fenced block, NEW and a fenced block; the old text must occur exactly once in the present file. Check with `node AgentScripts/fixes.js <file>` (without "really" it only checks).
- Stay within your own files as named in your task; a need in the files of others goes into NEEDS.md as a block.
- Compile outside the Editor on a copy (see Drafts/Round6/film/Check or Drafts/Round2/*/Check for how).
- NEEDS.md: what must be run (scenes, rooms, voices, sounds), in order, with the exact commands.
- 15 to 25 minutes. Report in under 180 words: what is done, what is proven and how, what is not.
