# ends: needs
## To put in
`ends` last in parts.txt, after review-rooms. Only code: no model, sound or scene has to be made again.

## Solved
1. Buying: `Bags.Give(body, good)` gives true or false, not void: false when all slots are full, and then the shop lays it on the plank. The host decides.
2. The game is kept after every purchase, when something goes into the basket and when all of it is paid. What is not paid yet goes along in the save ("shop"); after CONTINUE it lies in the basket again and is paid. Old saves still work.
3. `Session.Decides` stays false on a guest who lost the host, until the scene of that game is gone. Without this a guest could also write over his own kept night, now that the shop keeps after every trade. `Post.Ask` sends nothing without a line.
4. Left out: review-rooms has it. See below.
5. When the host walks out of the front door it gets dark for everybody and all go to the menu, without "Your friend's castle is gone". The host waits at most 3 s for the others.

## CHOICES
- The plan only says: whoever walks out gets a black screen and goes to the menu [VOORSTEL]. So a guest who walks out leaves alone and the others play on; only the host ends it for all. To let the others play on without him, the game would need another host: not small. Ask the team.
- The good stays for sale after buying, as it did. So clicking twice buys two.

## For review-rooms
`Bags.Spill` takes what lies 0.3 to 0.8 m above the floor. In the Chair room the solid of a loose chair is one box up to the top of its back: 0.95 m, 1.05 m for a child's chair (ChairRoom.cs 272). Loot is laid on top of that box, so it is above 0.8 and still hangs in the air. From the code, not seen. In Bags.Spill `off.y > 0.8f` should be `off.y > 1.1f`. Not in my blocks.

## NOT proven
- Nothing ran in Unity and nothing on two computers. 3 and 5 are only read and compiled.
- `Check/trade.sh` (after check.sh with `ends/none` as first part) runs the real BagRules, BasketRules and Goods. The few lines of Shop, Bags and NightSave around them are copied by hand, because they need a scene.
- How long one save takes in the full scene was not measured: it looks through all scripts of the scene. It happens at most three times a trade.
