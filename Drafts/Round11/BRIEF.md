# Round 11: the new game loop
Read first, in this order: `Plan/BESLIST.md` (wins), `Plan/MASTERPLAN.md` (Dutch, leading), `CLAUDE.md`, the chapters of `techniques.md` for your part, `Contract/`. Old story, puzzles, chain, computer players, dinner and Plan/HORROR.md are off: reuse their models, sounds and techniques, never their rules. Old scripts and scenes stay in the project and must keep compiling. They need not play.

## Rules
- Do what the plan says and nothing extra: no own rooms, enemies, items, story. When the plan is silent on something you need, take the simplest choice and list it under CHOICES in NEEDS.md.
- Everything outside `Drafts/Round11/<your part>/` is READ ONLY. Unity is open and rebuilding: never call `unity`, never start Play Mode, a build or a browser window on the screen, never stop a process you did not start, no git commands that change anything.
- New files at the path they get, in `<part>/Assets/...`. Changes to existing files as OLD/NEW blocks in `<part>/FIXES.md` (format: AgentScripts/fixes.js; examples Drafts/Round10/words/FIXES.md). Blocks as small as possible: other parts touch the same files.
- `Contract/` holds the shared types. The owner puts the real file at the same path and KEEPS every public signature; extra public members are fine. Others only call it. Something missing? Write it under WANTS in NEEDS.md with the exact signature and the owner, and work around it locally; do not change the contract.
- Compile: `bash Drafts/Round11/check.sh <part>` until 0 errors. It is a heavy build: run it when it says something, not after every edit. Rules (clock, hearing, spawning) in plain C# apart from the scene, and proven in a small simulation outside Unity where that says something (examples Drafts/Round10/partner, Drafts/Round9/*/Check). Models: draw them outside Unity and LOOK at the picture (Drafts/Round10/triangles/Check, AgentScripts/trailer/world.mjs, Blueprints/bron).
- Style: simple C#, no namespaces, few comments, no fallbacks, no flags, fail fast. Every MonoBehaviour its own file, every struct on the line [Serializable]. Game text English, short. No AI voices. Own models from code with the existing kit (Sculpt, Model, Paint, Furniture), own sounds from code (Assets/Editor/Sounds).
- Picture must stay cheap: 120 fps on an Intel Arc 140T is the aim and the hall takes 35 ms now. Small props 100 to 1,000 triangles, furniture 1,000 to 5,000, the demon at most 25,000. No new shadow lamps without need.
- Mood: dark, dirty, matte, wrong. Nothing cheerful. No interaction needs crouching except places of the kind Below.
- Multiplayer from the first line: the host computer decides, everything on the line is in room places (RoomSpot), because rooms stand elsewhere on every computer.

## Hand in
`<part>/STATE.md` kept up to date while you work (done, half, next), so somebody else can go on when you are stopped. `<part>/NEEDS.md`: order to put it in, what the scene builder (castle) must place and connect, what to rebuild, CHOICES, WANTS, what is NOT proven. Final report at most 12 lines, honest.

## Parts
net, castle, night, loot, rooms-a (corridor, gallery, chairs), rooms-b (library, bath, dining), gerald (with shop, tools and front door), demon (looks, scare, sound), hunter (mind, hiding, catching), triangles (Drafts/Round10/triangles, lighter models).
