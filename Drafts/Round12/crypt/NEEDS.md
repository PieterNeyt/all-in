# The crypt: what it needs

## Order
1. After everything of `Drafts/Round11/parts2.txt`, `../events` and `../loot2`: `FIXES.md`, then copy `Assets`. The whole order: `../together/NEEDS.md`.
2. `CryptSound.Make()`, `RoomMaker.Make("Crypt", true)`, `NightSetup.Build()`.

`AgentScripts/night.sh`: add `CryptSound.Make()` and the room `"Crypt"`. `AgentScripts/NightLook.cs`: add `NightRing.Crypt` to `Rooms`.

## CHOICES
- Open from the first night. Later perhaps a lock that asks for Room keys.
- 8 pieces, about 47 coins a night, one large at most, like the other rooms. It was 12 (71 coins): as much as the dining hall behind its lock, and twice what any other free room pays for a minute (`../together/Check/sim.sh`).
- A bell carries 22 m (chair 5, welder 12). `Bounced (8, 0.9)`: with less the sleepers cannot be seen from the door.

## Techniques used (techniques.md)
Few triangles (1), one short shadow (5), boxes only (7), sound from its place and silence before the scare (8), things that change and a monster that hears (13). Left out: baked light and new shaders, as in the other rooms.

## NOT PROVEN
- Nothing ran in Unity, alone or with two computers. Bells, snoring, moving heads and the signs only compile.
- Nobody listened to the sounds. The movement of lids and drawers was not drawn.
- A game saved before this room gets the crypt opened (`NightSave.GiveTo`); read, not tried.
- Pictures are from our own drawing tool. In `guest-turned.png` and `leaning.png` his head was put by hand where the code should bring it.
