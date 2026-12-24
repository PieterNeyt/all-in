# loot: to put it in
1. Order: net, night, castle, then loot (`FIXES.md`: Player, Gait, Hud, Keys), then rooms and gerald.
2. In the editor, before the scene is built: `LootModels.All()`, `LootSound.Make()`, then the clips of the mixer again.
3. Castle calls `LootSetup.Add(house, crew)` (it does already). All six rooms must have their Stashes by then, see STATE.md.
4. In the scene: Night, House, Crew, Hunter, Mixer, an OwnBody on every body, `Night.Bedroom` set.
5. Hunter has to call `Bags.Now.DropAll(body)` where it is decided when somebody is caught, and refuse the cupboard when `Bags.Now.IsLaden(body)`. Neither is in its files yet.

# CHOICES
- Table "rooms", five additions, nothing taken away: Chair room + suitcase + music box, BathHouse + doll, Dining hall + eye jar + golden frame. Average coins a night, simulated:

| room | kinds before | after | coins before | after |
|---|---|---|---|---|
| Arched corridor | 5 | 5 | 19.4 | 19.4 |
| Portrait gallery | 5 | 5 | 45.5 | 45.5 |
| Chair room | 3 | 5 | 32.6 | 33.9 |
| BathHouse | 4 | 5 | 26.6 | 28.2 |
| Library | 5 | 5 | 48.1 | 48.1 |
| Dining hall | 7 | 9 | 35.6 | 51.9 |

- The first 3 places are open ones, the rest any place. Rare is 15 coins or more, so heavy pieces count as rare.
- Slower: in the hand above 2 kg 15%, above 8 kg 35%, and 5% for every medium piece in the slots, the one in the hand too. Suitcase alone 20%, bust with suitcase and helmet 45%.
- With full arms the slots keep their things but cannot be used.
- Looking at something flat within 2.2 m lays a thing down silently, otherwise it falls and is heard 8 m.
- A large thing knocks on a door post: heard by players, no noise for the hunter. Breathing every 3 s, heard 5 m.
- The music box plays every 40 to 110 s for 7 s, heard 5 m, also in a pocket and in the bedroom.
- Closing a place makes no noise for the hunter. Large things hang with their top just below the eyes; the suitcase hangs from the left hand.
- The slots stand bottom right, where they already were. "Put down, throw" is now "Put down", in the old scenes too.
- Of CarryRules only the number of slots is used: the rest is made for two bodies and for throwing.

# WANTS
Nothing.

# NOT PROVEN
- Nothing ran in Unity: not the scene, picking up, holding, bumping, the slots on the screen, the sounds, or two computers.
- Not compiled with hunter and rooms-b. Castle waits for `HunterSetup` and `NightScares`.
- Proven outside Unity: a million random acts of four people on the rules, 40,000 nights a room with the places of the plan (not the real ones), and the models drawn and looked at.
- Doll, crow, candelabrum, helmet and eye jar have 1,072 to 1,159 triangles, just over 1,000. Skeleton 4,702.
- techniques.md: used one mesh per thing with vertex colours (the clock three), and no drawing in rooms not seen or places shut; no detail levels and no extra lights, the pieces are too small for it.
