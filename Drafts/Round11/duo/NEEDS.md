# duo: the first test with two copies
Nothing was run in Unity. All three compile with 0 errors: editor, test build (ALLIN_TOUR) and players' exe. night-exe.sh was tried with a fake exe: right, wrong with an exception, port taken.

## Commands, from the project root
1. Add `duo` as the last word of `Drafts/Round11/parts.txt`, then `node Drafts/Round11/merge.js $(cat Drafts/Round11/parts.txt)`
2. `cp Drafts/Round11/duo/AgentScripts/night-exe.sh AgentScripts/`
3. `bash AgentScripts/go.sh`: no errors. No models, sounds or scenes to rebuild for this part.
4. In the background: `bash AgentScripts/exe.sh build release && bash AgentScripts/night-exe.sh`
Only the test again, without a build: `bash AgentScripts/night-exe.sh`. It ends by itself within ten minutes; only the last line `NIGHT EXE OK` is right. Pictures and logs: `Temp/Shots/nightexe_host_*`, `nightexe_guest_*`.
While it runs, two windows open and take the keyboard. Whoever plays All In on this computer notices that. Keep hands off the two windows: a key moves the player.

## Why it had to change
- 24-12, about 13.05: Build/All In was open and had port 7777. The old test host cannot host then; after 120 s the old script started the guest all the same, and that one knocked at 127.0.0.1:7777, the castle of whoever is playing. Now the test build has port 7787 (Session.cs, only with ALLIN_TOUR), and the guest only starts when the host is on the network.
- Waited 3 s for leaves that can take 5.5 s; two players at one door shut it for each other; one failed step stopped everything; exceptions in the logs were not searched for.

## Steps (39 lines for each of the two)
Night 1: network, key, stare, loot by both, home, each other's body and hand, shut, both sell into one purse. Night 2: the demon takes the guest (real Hunter, put beside him by the trial), things fall, the host picks them up and unties him, the guest leaves with loot, comes back, waits, plays along after the door is shut. Night 3: guest unties host, both caught, kept game. Compared 12 times.
A wrong step gives WRONG with what was seen, a STATE line and a picture; then MENDED, and it goes on.

## CHOICES
- The demon is off except for that one catch: Hunter.rules and HunterRules.Grab are private and called by name. The host is tied with Night.Tie.
- Not tried: hiding, tools, locks, the end of the clock, voice, three or four players.
