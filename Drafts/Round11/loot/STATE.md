# loot: state (full plan again, 1 to 4 players)
Done: Goods, Stash, Bags, BagRules, LootSpawn, LootThing, Embrace, LootInk, BackwardHands, LootSetup, LootSound, the 19 models, FIXES. Next: only what comes out of the first try in Unity. See NEEDS.md.

## For the rooms (Stash)
- All six rooms: Arched corridor 7 pieces a night, Portrait gallery 8, Chair room 8, BathHouse 8, Library 9, Dining hall 10. `LootSetup.Add` throws when a room has fewer places than pieces, or fewer than 3 of kind Open.
- `Number` unique in the room. The Stash stands where the underside of the loot comes; its y turn is the turn of the loot.
- `Lid` null: the loot simply lies there. With a Lid: a click opens, a click closes; loot can only be taken while it is open. `IsDrawer`: the loot comes along.
- The Lid needs a parent and a collider, and either stands under the Stash or has a `Grip` (rooms-a).
- `Heard`: Bags makes the noise, the room does nothing.

## For gerald and hunter
- Prefab names of Gerald's things: Torch, Dynamite, Night goggles, Horn, Broom, Spell, Welder, Crowbar. They take a slot and do not slow down. Without a prefab of that name `Bags.Lay` throws.
- `Bags.Now.IsLaden(body)`: both arms full, so no cupboard and no torch. `Bags.Now.DropAll(body)`: when somebody is taken.
