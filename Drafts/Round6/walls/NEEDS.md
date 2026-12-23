# Walls: joints, corners, wear

Copy `Assets/` over the project. `Hall.cs` and `Clay.shader` go in together: the relief of the hall follows the stones that the shader draws. `Check/` stays here, it is only the renderer.

## Make again
- Models: Hall, Doorway, the four corridors, Dining hall, Kitchen, Torture room, Portrait gallery, Chair room, Clock room, Bedroom, Library, Bath house, Ending.
- Bake: the hall (second uv set through `Model.ForBake`, not changed), and the bounced light of every room above.
- Furniture, ports, colliders: nothing. No positions changed.

## Look at in the Editor
- `Clay.shader` could not be compiled outside the Editor: check it for errors first.
- The shader also changes the masonry outside of the castle, and so the film. `Castle.cs` and `CastleDress.cs` are not touched. Render the film after this is in.
- Door sills lie 6 mm higher, so that they no longer share a plane with the floor.
- Torture room, free walls: thin slivers in the corner joints share a plane (0.08 m2 in all, was 0.01).

## Not changed
- Cellar: its walls and floor have their own rough stones.
