# The guide: what the main session has to do
Four classes and one component (Guide.cs), made at run time like Hud: no blocks, no scene, no room, no sound to make again.

1. After Drafts/Round8/diningdoor, because the words speak about the big red doors. Without it the plan and the words are wrong.
2. Copy Assets/Scripts/{Guide,GuideRules,GuideInk,GuidePaper,DoorRibbon}.cs to Assets/Scripts, then `bash AgentScripts/go.sh`.
3. Copy AgentScripts/TryGuide.cs, play Castle, `unity command --project-path . script run --file AgentScripts/TryGuide.cs --entry TryGuide.Run --timeout 120`. Look at Temp/Shots/guide_1..5: fits the letter on the paper, does the ribbon hang at the handle (Single, Double and High in DoorRibbon.cs), does the corner stay clear of the key lines.
4. Doors made anew (doorways): a leaf needs a BoxCollider on itself with the hinge at its origin, as now, otherwise the ribbon has no place.

To decide: an hour lasts 50 s, so midnight comes after five minutes. The new rooms take 3 to 6 minutes each, and three are needed. With 180 the evening is 18 minutes. It is `CastleRules.HourLength`; also "Castle/Hour lasts (s)" in the menu of the makers.
