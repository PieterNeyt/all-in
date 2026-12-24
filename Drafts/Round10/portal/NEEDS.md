# In this order
1. `cp -r Drafts/Round10/portal/Assets/. Assets/`
2. `node AgentScripts/fixes.js Drafts/Round10/portal/FIXES.md`, and again with `really`; `bash AgentScripts/go.sh`
3. After the texts of all other parts are in: `grep -rlE "red (doors|ones)" Assets/Scripts Assets/Editor | xargs sed -i -E 's/\bred (doors|ones)/black \1/g'` (Evening, GuideRules, HowPages: the doors are black now). Look at the diff.
4. Rebuild: `bash AgentScripts/hall.sh models`, then `return CastleSetup.Build();` and `DinnerSetup.Build(); return "ok";` (the sign on the other side is new too).

# For others
- surface: this uses Pattern.Metal (stone, iron) and Pattern.Wood (the leaves). The stone has to stay far darker than the walls around it: that is how the door is found from afar.
- Whoever changes HallPlaces: the two lanterns, their light and the red carpet are gone. The dark around the door is meant. Two lamps "Dining light" instead (1.4 and 1), 4 times as strong at midnight.
- The three candles above every door stand on the table of the host here (DiningPortal.ShelfHigh, ShelfOut). If the candles go out of the game nothing here breaks.
- Trailer: shot 27 shows these doors and has to be recorded again; the shot list still says red.

# To look at by hand
- Embers and midnight in the real light of the game, with its bloom: the window must not turn white, the grin of the host has to stay readable. Strength: the glow in DiningPortal.Doors (0.55 and 1.7), Face (2.2).
- The feet that walk past behind the gap: speed and stops (DiningDoors.Update).
- The light in the gap goes off as soon as the left leaf turns 2 degrees. In the trailer nothing does that, so there a line stays on the threshold.
- The sign in the corridor behind the dinner, at 3.9 m above the pointed door.

# Unproven
Not seen in Unity. The pictures come from Check/run.sh: own lamps, estimated bloom, the masonry pattern of the walls and their dark joints not drawn, and nothing behind the open doors. Compiled on a copy: 0 errors. Swing: every point of both leaves, degree by degree up to 84.
