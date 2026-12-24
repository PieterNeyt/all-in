# sound2: what it needs

1. Copy the five wav files of `Assets/Sounds` here into the project **before** the code runs: without "Lid falls shut" in the list of the mixer every lid that shuts throws an error.
2. Make "Seal hums" again (Unity free): `ShopSound.Make("Seal hums")`. Until then only the old tick stays.
3. Make the Night scene again: `bash AgentScripts/night.sh scene`. The doors get their new sounds there, and the mixer its list.

- The wav files are cut from sounds that are in the game already: "Door shuts", "Lid shuts" and "Real/Old door creaks" (CC0, w.forster.1). Credits.txt needs no new name.
- Compiled on a copy of the present Assets, alone and after walk, walk2 and walk3. `check.sh sound2` does not fit: its Base is of before the merging. doors2 had no FIXES.md yet; sound2 does not touch Door.cs.
- **walk3 is needed as well**: without it nobody hears the steps of a friend.

## Listen to
- Open and shut a door from both sides, and walk through while it still creaks.
- Pull at a locked door in a room you just came into.
- A drawer. The start of night 2 with drawers left open in the bedroom and the hall.

## Left as it is
- When he opens a door between two rooms that both stand next to yours, the two leaves are at different places and both are heard.
- A cut of the hinge from "Door shuts" is also used by the old rooms (Library, small rooms, passage): same 0.62 s, not changed.
