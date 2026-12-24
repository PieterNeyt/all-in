# gerald: needs
## In this order
1. Copy `gerald/Assets` over the project, then `node AgentScripts/fixes.js Drafts/Round11/gerald/FIXES.md really` (BedroomThings: the middle window of the bay becomes wide enough for him; Voice.Hush; Player.Stagger).
2. Make the bedroom again. Without it he hangs behind a wall.
3. `GeraldSetup.Models()` (menu Hotel/Parts/Gerald models) BEFORE `LootSetup.Add`: Bags takes the prefabs of the eight tools when it is made.
4. `ShopSound.Make()` (Hotel/Parts/Gerald sounds) and `VoiceSound.MakeNew()` before the scene, so that MixerSetup finds the sounds: an unknown name makes `Mixer.Play` throw.
5. `GeraldSetup.Add(house, crew)`, as NightSetup already calls it, after `LootSetup.Add`. It makes the shop, Tools, Locks, a lock on every door that can have one, and the front door (it removes the old block "Front door" of the hall).

## Asked of others
- castle: `house.Rooms` has no library (3), bath house (5) and dining hall (12) now. Without them nothing is ever locked and Spell, Welder and Crowbar are sold for nothing. `Night.Free` must not hold these three.
- castle: the old "Side door" block in front of the red doors of the hall has to go once the dining hall is opened (`Night.IsOpened(12)`), and `NightRing.ring` keeps 3 and 5.
- castle: RoomLock writes `Door.Waits` ("Sealed", "Welded shut", "Boarded up"); nobody else should.
- hunter: `Tools.Now.IsLit(body)` says whose torch can be seen. Used here: `Noise`, `Scare(15)`, `Daze(2)`, `State.Mood/At/Prey`.

## WANTS
- loot: `public void Give(int body, Good good)` in Bags, so that what is bought comes into the hand.

## CHOICES
- Buying: pay, then the thing on the plank is yours and a second click takes it.
- The basket: click it with loot in the hand, or lay the loot in it. It goes up 1.2 s after the last piece and he pays one piece every 0.7 s. Big things are shown smaller in it.
- Trading only while the bedroom door is shut (BESLIST).
- Spell, Welder and Crowbar are used up when the room opens and are not sold again. Letting go of the key starts that lock over.
- The seal makes no noise for the hunter; the plan gives none.
- Horn: two blows for every horn, whoever blew; out of reach nothing happens. Whoever is dragged cannot free himself.
- Goggles: 90 s a night for every pair, all pairs together. They stay on while another thing is in the hand.
- The front door is shut again when the game goes on from a save. When the host walks out, the session ends for everybody.

## NOT proven
- Nothing ran in Unity and nothing on two computers. Proven outside it: the basket pays every piece once (20,000 baskets), and whom the broom hits.
- Not seen: the new window in the bay, the reach to plank and basket over the window seat, how the tools sit in the hand, the walk out of the front door. No sound was heard.
- The strength of every light is a guess: lantern 1.6, torch 14, goggles; sliders under "Gerald/".
- Triangles: he is 36,000 (goal for furniture is 5,000), the ties of the front door 38,000 in 130 pieces, Broom 2,300, Welder 2,100. All need a round of making lighter; no frame time was measured.
