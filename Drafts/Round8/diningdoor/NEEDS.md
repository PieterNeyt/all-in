# In this order
1. Copy Assets/ of this folder over Assets/, then `node AgentScripts/fixes.js Drafts/Round8/diningdoor/FIXES.md really` and `bash AgentScripts/go.sh`.
2. `unity command --project-path . script eval --timeout 590 'return DinnerSound.Make();'` (the murmur; HallScene.Build stops without it)
3. `unity command --project-path . script eval --timeout 590 'VoiceSound.Make(); return "ok";'` (four new lines of the host)
4. `bash AgentScripts/hall.sh models` (Hall.Build also makes "Dining doors" and "Dining doors sign", then the hall scene)
5. `return CastleSetup.Build();` and `DinnerSetup.Build(); return "ok";`
6. TryCastle.Doors, TryCastle.Midnight, TryLate.Run, and one look at the right wall of the hall.

# For others
- Drafts/Round8/guide says "Shut until ... more candles burn", "the dining hall opens" and "The dining hall is open: follow the flames". The hall now opens at midnight for everybody; candles make the clock hurry for who waits at the red doors. In GuideRules.cs those words have to become so: line 56/64 "The dining hall. It opens at midnight.", line 70 "...and the table is set.", line 71 "That was the last candle. Wait at the big red doors in the great hall: the clock hurries there.", line 82 "The dining hall. Dinner is served.", line 87 "The table is set. Wait at the big red doors in the great hall.", line 94 "The dining hall opens at midnight, behind the big red doors in the great hall. The clock hurries for who waits there when N candles burn."
- Its plan (GuideInk) has to draw the dining hall fixed at the right door, not in the ring.
- Doorways: leave the right door of the great hall ("Side door R") alone.
