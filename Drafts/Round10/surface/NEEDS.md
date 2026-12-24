# In this order
1. `cp -r Drafts/Round10/surface/Assets/. Assets/` (Indoors.hlsl, GritCells.cs, Grit.cs)
2. `node AgentScripts/fixes.js Drafts/Round10/surface/FIXES.md`, and again with `really`. 48 blocks, checked against Assets with castle, dining, people, portal and reach in it: 0 miss.
3. Menu `Hotel/Grit of all surfaces` once. Makes Assets/Textures/Grit.asset (1.2 MB) and hangs it in Clay.mat. Without it every surface inside is wrong.
4. Rebuild the models: everything with stone, plaster, wallpaper or bath tiles (all rooms of the castle, corridors, bath house, clock, dining hall, shared parts, great hall). Masonry, wood, cloth, leather, metal and plain change without a rebuild.
5. Rebuild the scenes Hall, Castle and Dinner. Hall first: it writes Hall.asset (bloom, saturation, vignette) and Dinner reads that. Indoors on Air is in the scene, so a scene that was not rebuilt keeps its old look. Bake again where the build does that: the light around is colder.
6. Do NOT rebuild Below: as it is, it keeps its look. If it is ever rebuilt it becomes like the hall, because it uses HallScene.Darkness. Escape and Home stay as they are (Air.Indoors = false in EndingScene).

# For people
- Indoors the shader halves all gloss (metal keeps three quarters). From 0.95 on it stays wet, between 0.9 and 0.95 partly. Eyes, blood, spit and wet teeth need 0.95 or more. Nothing changes in the film and the menu.
- Pattern.Skin is new: pores and dull blotches in the second colour, scale is only used outside. Pattern.Leather now has cracks and pale worn edges, wrong on a face. After both parts are in, change Pattern.Leather to Pattern.Skin in `Hide(Paint skin)` in PersonClothes.cs and `Hide(Person who)` in PersonHead.cs. Not done by me and not drawn on a head.
- Pattern.Cloth gets old spills and bare threads. Too much on somebody: a higher scale makes them smaller.

# Cost
Counted with the shader compiler of Unity (FXC, ps_5_0), Forward+, probe volumes, SSAO, lamp shadows: `bash Check/cost.sh`. These are lines in the program, not time.

The whole shader, all patterns in it: before > inside after (instructions, texture reads).
- High 3251 > 3076, 58 > 69. Medium 3201 > 3076, 44 > 69. Low 3087 > 2962, 34 > 59. More reads stand in it because every pattern has its own; a pixel only does those of one.

One pixel only walks through its own pattern. With only that pattern left in, on High (instructions, texture reads):

| pattern | before | inside, near | past 5.5 m, or on Low | small on the screen |
|---|---|---|---|---|
| plain | 1521, 58 | 1158, 42 | 1133, 41 | 1080, 40 |
| flowers without paper | 1584, 58 | 1170, 40 | 1130, 39 | keeps its pattern |
| masonry | 1898, 58 | 1575, 43 | 1524, 41 | keeps its pattern |
| slates | 1518, 58 | 1221, 42 | 1196, 41 | 1080, 40 |
| wood | 1575, 58 | 1278, 43 | 1223, 41 | 1080, 40 |
| cloth | 1570, 58 | 1243, 42 | 1219, 41 | 1080, 40 |
| leather | 1608, 58 | 1211, 43 | 1162, 41 | 1080, 40 |
| metal | 1542, 58 | 1226, 43 | 1179, 41 | 1080, 40 |
| stone (was metal) | 1542, 58 | 1313, 44 | 1261, 42 | 1087, 40 |
| plaster (was plain) | 1521, 58 | 1353, 44 | 1311, 42 | keeps its pattern |
| wallpaper (was flowers) | 1584, 58 | 1486, 44 | 1436, 42 | keeps its pattern |
| tiles and china (was plain) | 1521, 58 | 1238, 44 | 1187, 42 | 1080, 40 |
| skin (counted as plain) | 1521, 58 | 1181, 43 | 1134, 41 | 1080, 40 |

Medium before has 14 reads fewer than High before, Low before 24 fewer. Inside, Medium is the same as High, and Low has 10 reads fewer than the columns here.
So per pixel: fewer instructions everywhere, and fewer reads on High and Medium. On Low the reads stay about equal (34 before, 29 to 33 now).

Outside: 3251 > 3285 instructions, reads the same.
Loops count once here, so what is not in the numbers: URP read the shadow of every lamp in the cluster, now only of a lamp that brings this pixel at least a thousandth of light. With several lamps in a room that should be the largest gain, but that is a reading of the code, not a measurement. Also gone inside: the two reflections of the sky, the procedural noise, 7 of the 16 reads per shadow on High, and looking on in other rooms when one covers the pixel.

# Switches to compare with
Run them in the game on a still picture, one at a time:
- `Shader.DisableKeyword("_INDOORS")`: the old patterns, but with the new lamp loop. `Shader.EnableKeyword("_INDOORS")`: back.
- `Shader.SetGlobalFloat("_Plain", 1f)`: no fine detail. 0.5: half the reach (Medium). 0: all (High). `Settings.SetLevel` sets it with the level.
- In Indoors.hlsl: `REACH` (metres that the fine detail goes, 5.5), `SMALL` and `SMALLEST` (metres in one pixel where a pattern begins to go and is skipped). They count pixels, so a lower render scale skips sooner by itself.
- The `#undef _SHADOWS_SOFT_HIGH` in Clay.shader: without it High reads 16 times per shadow again.
- The old lamp loop: put Clay.shader back from git.
- Outside this shader, not changed by me, worth measuring for 120 frames: SSAO in PC_Renderer is at full size with the best blur (Downsample off, Blur Quality High); Soft Shadow Quality of PC_RPAsset still is High for outside; Opaque Texture is on; the number of lamps with shadows per room; Render Scale is 1 on High.

I cannot say whether this reaches 120 frames. The shader alone probably does not explain 30.

# To look at by hand
- Brightness. In the drawings masonry went from 10 percent darker to 25 percent lighter, stone, wood and cloth mostly 10 to 30 percent darker, plaster and skin up to 40 percent. The drawings still use the old light around. With the colder and dimmer one and the vignette on top the way must stay readable, above all in Castle. Too dark: ambient colours in HallScene.Darkness and DinnerLook.Darkness, or `occlusion *= occlusion` in Clay.shader.
- The place where patterns go, 8 to 13 m away on 1080 lines (`Pictures/far.jpg`: 7, 10 and 14 m). Stone keeps its stains; wood grain, chips in tiles and rust go. Stone repeats every 2 m, which shows on a large bare wall from afar.
- Shimmer while walking slowly along plaster, wallpaper, masonry and wood, on High and on Low (render scale 0.6). See below.
- The worn path on the floor assumes that a room has its door at x = 0 and runs along z. In rooms with a bend or a side door it may lie wrong.
- Dirt at the floor, soot and hands on wood use the height in the model itself. Loose furniture that was modelled around its middle gets its dirt in another place.
- Ceilings of plaster: there it peels too.
- The black doors of portal have to stay far darker than the wall.
- The faces in stains and the high scratches: once per about 17 pieces of wall of 2.3 m. More or fewer: 0.47 in Wrong.

# Unproven
- people says in its NEEDS that leather, cloth and flowers were never seen under this shader. Neither did I.
- Nothing was seen in Unity, no frame time was measured, and Unity itself has not compiled the shader. Checked: the fragment of ForwardLit with FXC for D3D11, High, Medium and Low inside, and High outside. Not checked: ShaderLab around it, the SRP batcher and instancing with the new property, Vulkan, Metal and DXC, and the stripping of a build.
- _INDOORS doubles the variants of ForwardLit: longer builds and a longer first compile.
- The pictures (Pictures/, above or left as it was, below or right as it becomes) are drawn with the real shader files on the processor, not with a copy in node as was asked: one lamp, no shadows, no SSAO, no bloom, no probe light. The worn edges on corners are not in them.
- Motion: with the eye a third of a pixel aside, one pixel changes 0.0 to 1.2 of 255 on average, it was 0.0 to 1.0. Most patterns move more than before because they show more (plaster 0.04 > 1.2 at 2 m and 0.2 > 1.0 at 12 m, masonry 0.6 > 1.1 at 12 m; wood goes down there, 0.5 > 0.25). That is an average: a thin edge can still flicker.
- C#: compiled on a copy of Assets as it is now with this part in it, 0 errors.
