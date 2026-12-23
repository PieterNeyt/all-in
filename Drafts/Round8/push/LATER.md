# Not done, after the dining hall
- Cellar crate: still six separate presses. Hold like the sideboard (Effort, LetGo at the end of CellarUse), sound of CellarShow on a timer.
- Cold door: one press holds it as long as you stand there; it only does not say so. BelowState, Cold: "It stays open while you stand here".
- Ending: gate and wheel already work by holding. EscapeSpot needs `public bool IsHeld => What == EscapeWish.Hold;`. EscapeGame.IsTouching has its own exact ray, the hands of Player are more forgiving now.
- The body that the other one sees does not lean while it pushes (only the own view does): needs a field in BodyState and in Gait.
- All castle rooms walked through every door with both bodies: only read, not walked.
