# hiding: a trial of hiding, tools, locks and the front door

## To put it in
1. `hiding` last in `Drafts/Round11/parts.txt` (only FIXES.md, no scene or model to rebuild).
2. `cp Drafts/Round11/hiding/AgentScripts/TryNightTools.cs Drafts/Round11/hiding/AgentScripts/night-tools.sh AgentScripts/`
3. Merge and compile as always: `node Drafts/Round11/merge.js $(cat Drafts/Round11/parts.txt)` and `bash AgentScripts/go.sh`

## To run it, with the editor open and nobody at keyboard or mouse
`bash AgentScripts/night-tools.sh`

Log `Temp/Shots/night_tools.txt`, pictures `Temp/Shots/night_tools_*.png`. The trial stops itself after 440 s; start and end come on top. The kept game of the player is given back, also after a trial that was broken off (the same backup as night-loop.sh, so never both at once).

## Compile outside Unity
`bash Drafts/Round11/check.sh hidingcheck $(cat Drafts/Round11/parts.txt) hiding`

## CHOICES
- He is put before doors and in rooms with `House.Bring`; walking the castle is for night-loop.sh. Through every opened door he really walks.
- All five steps of hiding are in the portrait gallery, which has every kind: both cupboards (one is a curtain), one low place and the gap.
- The hunter is real, but held still between steps by reaching into HunterRules (private: calm, turnsTo, across, pause, untilGlance, chance, Wander, HearHidden). A renamed one is told by name.
- "He goes on" is forced: his one in five is switched off for that moment. "He saw him go in" is his own doing, without any help.
- The last 1.5 s of the battery of the goggles is played, not the 88 before it.
- When buying or opening fails, the trial gives the tool or opens the room, so that the later steps still say something.
- Keys are real key states (use, 1 2 3, put down); the click on a thing is still `Use`, as in night-loop.sh.

## Not in the trial
- The nerd in the gap by his own click: alone the player is always the big one. The trial puts him in.
- The horn or broom that frees a friend, somebody else in the same place, a full bag at the shop: they need more players or another round.
- `finale` writes a new GreatDoor and an end page. This trial fits both: with the sheet it presses MAIN MENU (as a button, not with the mouse), without it the menu comes by itself. AGAIN is not tried. With `finale` the bang makes it midnight; the hunter lies still in this trial, so walking out while he comes is not tried.

## NOT proven
Nothing of this has run in Unity: not the key states without focus, not one step, not the total time (estimate six to seven minutes).
