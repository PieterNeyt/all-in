# In this order
1. `shadows` and `triangles` first: my blocks hang on `LampShadows` and on `Sculpt.Lighten`.
2. `cp -r Drafts/Round10/culling/Assets/. Assets/`
3. `node AgentScripts/fixes.js Drafts/Round10/culling/FIXES.md` must say 24 fit, 0 miss; then again with `really`; `bash AgentScripts/go.sh`
4. The models have to be made again, not only the rooms, or the large walls stay in one piece: `Interior.Shell()`, then `bash AgentScripts/everything.sh`. `triangles` needs the same, so once for both. `rebuild.sh` alone gives the culling, but not the pieces.
5. Hall, Castle and Dinner get a `Drawn` on the castle. Without it nothing changes.

# What it does
- `Drawn` decides, just before the picture is made, what is off. Of a room behind an open door only what the hole in the wall shows; of what throws a shadow only what can throw it into view. The album and every other camera with its own texture see everything.
- It never touches doorways, or a thing with a script of its own (loose things, doors, puzzles, people, small rooms). A new thing that sets `forceRenderingOff` itself needs a script on it or above it.
- `Room.Openings` says through which ports somebody can look in. Moving and Fixed fill it.
- Behind the cover of `Passage`, `Drawn.Warm` draws every room once, small, so that its first real frame is not the first time.
- `Model.Part` cuts a part larger than 8 m into the loose pieces it is made of. The part keeps its name and place; its pieces hang below it with the same name. Code that asks a large part for its MeshFilter finds none: use GetComponentsInChildren (done in HallPlaces and EscapeSetup).

# To measure
- `unseen parts drawn too` in the PERF tour, three times: in the Hall with doors shut (that is only the shadows), in the Castle with a door open, in Dinner from the entrance with the door open. If the first gives nothing, Unity already leaves those shadows out, and the caster half of `Drawn.Look` can go.
- The Hall before and after step 4: the pieces.
- The longest frame while a castle door opens for the first time, and `Passage.Last` (longest, covered) before and after: Warm makes the cover last longer.

# To look at by hand
- Stand at an open door, lean, walk through it slowly and backwards, look along the wall: nothing at the edge of the doorway may appear late.
- Walk with a chandelier or bars behind you, so that only their shadow is in view.
- An album picture while a door is open.
- Banners and paintings in the Hall still hang against the wall (HallPlaces looks for the wall with the pieces).

# Unproven
- The doorway check is not at 0 yet, see STATE.md: 12,816 rays from the bedroom of the friends in the Hall are not explained. Not to be put in before that.
- Nothing ran in Unity: no milliseconds, and not whether Warm takes the hitches away.
- The check reads the scenes as they stood on 24-12 around 01:10, before `shadows` and `triangles`.
- The figures for the pieces come from the scenes of 0.5.0.

# Not done, and why
- Baked occlusion (Umbra): a third to three quarters of the parts in view are hidden, but they hold only 1 to 11 percent of the triangles in view (Hall 11, Dining hall 6, Shrinking corridor 16). It cannot follow the moving castle, and with holes below its smallest size it hides what is seen through railings.
- GPU Resident Drawer with GPU occlusion: needs m_BrgStripping 2, m_GPUResidentDrawerMode 1, and in Clay.shader `#include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"` with target 4.5 in ForwardLit, ShadowCaster, DepthOnly and DepthNormals. It saves work of the processor, and there everything together takes 1.3 to 1.8 ms on the render thread; the graphics chip is what is slow. Worth trying again when that is no longer so.
- Small things off by size: 0 to 3 parts per view are smaller than 4 pixels, with hardly any triangles. The 4 ms of `no small things` was noise for the larger part: 1 to 3 ms in the repeats, from things that are large enough to see.
- Merging small parts per room: would save calls on the processor, which is not the bottleneck, and undo the culling.
