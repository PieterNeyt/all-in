# Round 10: everything up to the dining hall has to be right first
Read `Plan/FEEDBACK-24-12.md` (the two players, literally, Dutch), `CLAUDE.md` and `techniques.md` first. Where that feedback contradicts older plans, the feedback wins. Nothing is built past the end of the dining hall. What exists there stays as it is.

## What the evening becomes
- Before dinner: no puzzles at all. The two walk around, look, get lost and get uneasy, for about 2.5 minutes, 3 at most, until midnight. Things to discover, now and then something to open. Never a task, a code, or a reason to stop.
- Moving through the castle is quick: no waiting at doors.
- Two rooms less: Chair room and Bent corridor go out of the castle. Not every door is a giant one: small doors with tiny rooms behind them.
- The host is seen often, from far, sitting or standing somewhere. The two computer friends are not heard unless they are really there to be seen.
- The first and only escape room is the dining hall. There both players can do everything: nobody is left out or has to wait for the only one who can. Less confusing. Nothing asks for an exact height or for crouching to reach a button.
- The look: more detail in every surface, darker, grimmer and matte, uneasy instead of shiny toys. Still our own style, still readable, no grain, not too much wood.
- With one player the computer plays the other one, and everything has to work then as well.

## How to work
- The Unity project is C:\Users\neytp\UnityProjects\Hotel. READ ONLY for you, except your own folder `Drafts/Round10/<name>`. No Unity Editor, no Play Mode, no builds, no GPU-heavy work, no git commands that change anything. Several agents work at the same time, each with their own part: stay in yours, and note in NEEDS.md what another part has to know.
- New files go in `Drafts/Round10/<name>/Assets/...` at the path they get. Changes to existing files go in `FIXES.md` as old/new blocks in the exact format that `AgentScripts/fixes.js` reads (see the script and Drafts/Round9/*/FIXES.md). A dry run has to give 0 miss. Each block as small as possible, because the blocks of all parts have to fit together.
- Compile on a copy: see Drafts/Round9/*/Check/check.sh. 0 errors. Check rules outside Unity in a small simulation where that proves something. Models can be drawn outside Unity: see AgentScripts/trailer/world.mjs, stage.mjs and Blueprints/bron.
- Every MonoBehaviour has its own file. Every struct sent with Ask is [Serializable]. All models from code, triangle ranges of the existing ones. Text in the game is English. No voices made with AI. No loss of body parts of players, no gambling.
- Code: simple, no fallbacks, no flags for old behaviour. What nothing uses any more goes, except the puzzle scripts of the rooms: those stay in the project, unused, for later.
- NEEDS.md: order of steps to put it in, what has to be rebuilt, what to look at by hand, what is unproven.
- Final report: at most 12 lines, honest about what is not proven.
