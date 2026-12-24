# warm: what it needs and what is not proven

## Order
1. `FIXES.md` after all other parts, also after `seamless`. New: `Assets/Scripts/Night/Warmup.cs`. No room, model or scene has to be made again.
2. `AgentScripts/NightHitch.cs` replaces the one of `frame`: `Walk` now has a second argument. `NightCost.cs` of `fast` did not have to change.

## For seamless
One method: `Warmup.Run(most)`, one step each MoveNext, over after `most` seconds. Passage calls it with 4 s, right after the new scene is there and before this computer says that it stands in it: together the others wait for the slowest. If the night is ever loaded in another way, that place has to call it too.

## Left out, and why
- GraphicsStateCollection. The manual (6000.3; the page of 6000.7 was not found) says "Tracing with the GraphicsStateCollection API is only supported on development builds, not release builds". Somebody would have to play a development build for each level and graphics interface after every change of a shader. Whether a finished game may load and warm it is not written there. Drawing needs no recording. https://docs.unity.com/en-us/engine/6000.3/manual/materials-and-shaders/shaders/shader-troubleshooting/shader-reduce-stalling/shader-prevent-stutter/shader-pso-trace-warming/shader-pso-trace
- Shader.WarmupAllShaders and ShaderVariantCollection: the manual advises against them on DirectX 12, "because they can create the wrong PSOs due to missing graphics states".
- Shadows of lamps that stand still. URP 17.7 can keep a shadow map, but only for a headset (`useCachedShadowMap ... isQuadView`, UniversalRenderPipeline.cs line 1222). In this game it draws them every frame, and LampShadows already allows only three lamps.
- Rooms behind shut doors: already off (HousePlan.IsShown). Only who stood in them was still drawn, that is block 3.

## Choices for the owner
- Whoever never touched Quality goes from High to Medium with this version. Whoever chose it once keeps it.
- What AutoQuality found is kept for each graphics card. It never goes up by itself; the player can.
- With a level chosen by hand only that level is warmed up. Choosing another one during the night gives a hitch.

## Not proven
- Nothing ran in Unity: not that the warm-up takes the hitches away, how long it takes, nor how a slow computer behaves.
- The bodies of friends, the glow around what can be touched (Focus) and Sparks are not drawn in it.
- Hitches that are not of the graphics card (sounds unpacked, garbage, the placing of rooms) do not get shorter by this. The last column of NightHitch tells them apart.
- The 12 ms of fixed graphics cost is still not explained: the row "camera off" of NightCost has to say how much of it is the Editor.
