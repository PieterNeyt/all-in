# four: three and four players
NOT run with three or four yet: the test build of 13.15 does not have this part in it, and a build needs Unity. Compiled with 0 errors: editor and test build (ALLIN_TOUR). night-four.sh was tried with a fake exe: right, an exception, one that hangs.

## Commands, from the project root
1. `four` after `duo` in `Drafts/Round11/parts.txt`, then merge. It needs the NightTour of duo.
2. `cp Drafts/Round11/four/AgentScripts/night-four.sh AgentScripts/`
3. `bash AgentScripts/go.sh`: no errors. No models, sounds or scenes to rebuild.
4. `bash AgentScripts/exe.sh build release && bash AgentScripts/night-four.sh 3`, then `night-four.sh 4`. Not at the same time as night-exe.sh: same port. Only the last line `NIGHT FOUR OK` is right.
Block 1 changes what goes over the line: everybody needs the same new version.

## Steps
Lobby where all take the same person at once; bedroom, everybody apart and seen; key; stare side by side; all talk at once (a tone, no microphone); all take one thing at the same moment; each a thing of his own; each in another room; the first guest caught by the real hunter; the second leaves, his things fall, he comes back and waits; untied, night over, he plays again; next night; all caught. Compared with the host 8 times. Everybody is put in his place, nobody walks: walking, doors and selling are in night-exe.sh.

## Traffic, upload of the host (calculated by traffic.mjs, not measured)
Bodies 20 and voices 50 times a second, the hunter 20 times, heads of the packets included.
| players | silent | all talking |
| 2 | 0.10 Mbit/s | 0.19 |
| 3 | 0.22 | 0.60 |
| 4 | 0.36 | 1.23, at most 630 packets/s |
On top of that the bags, all at once at every change: 61 KB for three guests, 31 KB with block 1.

## Looked for and NOT found
- Two with the same person: Roster swaps, one after the other, also when all ask at once.
- Arrays of two, "the other one", host 0 and guest 1: only in the old scenes (NetStage, NetWorld, ExeTour, RemoteBody) and in NightTour. The night has no NetStage.
- Bedroom, stare, beside the bed: four places each, free of the solid boxes of the room, he is in sight from all four (boxes of hunter/Check/rooms.txt). Heads and ropes: four, 0.44 m apart in the middle.
- Whoever is tied cannot untie the one next to him. Lines for the seal and for the first words exist for all four.
- Voices and bodies from guest to guest go through the host with the real sender in them (read in Netcode 3.2.1).
- Order: everything of Post goes over one reliable line, in order.

## Seen, not changed
- Three who shout within 4 m: each voice may reach 0.6, so together 1.8, and above 1 it cracks. Calculated, not heard. For voice.
- Everybody waits for the slowest computer between lobby and castle. A computer that stands still for 15 s is dropped (m_DisconnectTimeoutMS in Net.prefab).
- The lobby says "a friend" for all three: nobody sees which friend is who.

## CHOICES
- In this test a computer is only dropped after 60 s, because four copies share one laptop.
- Every copy gets a Person of its own in its settings ("four 0" and so on); the test build keeps the last one, night-exe.sh does not mind.
