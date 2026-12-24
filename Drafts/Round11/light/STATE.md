# light: state
Takes over (whole files, at the same path in light/Assets; owners: change these here from now on):
- gerald: `Assets/Editor/Models/GeraldShop.cs` (only the prisoner), `GreatLock.cs` (only `Ties`), `ShopTools.cs` (only Broom and Welder)
- night: `Assets/Editor/Models/BedroomNight.cs` (only `Ropes`)
- loot: `Assets/Editor/Models/LootLarge.cs` (only `Skeleton`), `LootModels.cs` (only `Long`, that nothing else uses)
New: `Lean.cs`, shapes with few triangles. One block in FIXES.md: `Sculpt.Move`.
## Done
All models asked for. Compiles with castle net night loot rooms-a demon gerald StandIn light.
`bash Check/draw.sh <folder> before after ties tools gerald ropes skeleton` counts and draws; above = before, below = after. The last ones: Pictures.
## Next
See it in Unity. Not asked and still heavy: see NEEDS.md.
