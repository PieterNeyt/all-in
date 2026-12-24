# Basket: order and what must be made again

1. `FIXES.md` (9 blocks) after `parts3.txt`, `repair1`, `untie`, `polish`. Compiles with and without untie and polish.
2. Make again: Gerald's models (`Hotel/Parts/Gerald models`, only "Gerald night" changes: the wheel) and then the scene Night (place of the basket, "Basket room"). Without both, the rope hangs beside its old wheel.
3. The trailer uses the same places (`TrailerStage.ShowBasket`), and one shot in `plan.json` (line 1709) hangs loot on the basket with scale 0.49. Record first, or check that shot again.

Measure again after that: `node Check/now.js` (the old place, and where there is room), `after.js` (the new place), `pile.js` (each loot), `pairs.js` (several together). They read the real meshes and Night.unity.

To look at in Unity: the arm and wheel above the basket, and TryNightLoop and TryNightTools for selling.
