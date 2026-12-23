# Techniques

The full list to check while making the game. Read the chapter of the part you are building first.
Marks: **[in]** already used, **[measure]** only when the Profiler shows it is needed, **[choice]** changes the game, so ask first. No mark: use it when that part is built.

## 1. Meshes
- **[in]** Few triangles, silhouette before detail. Small props 100 to 1,000, furniture 1,000 to 5,000, hero props 5,000 to 15,000, characters 15,000 to 50,000.
- **[in]** Lower detail far away (mesh LODs). No shadows from tiny things.
- **[in]** Flat colours in the vertices, one shared material.
- Remove faces nobody can see. Few hard edges, they double the vertices.
- Mesh compression on, Read/Write off, no vertex data that nothing uses.
- Objects that can be picked up get the detail; walls, ceilings and background stay simple.
- **[measure]** Baked normal maps instead of real small detail.

## 2. Not drawing what is not seen
- Occlusion culling between rooms, occlusion portals on closed doors: the next room is drawn when its door opens.
- Distance per layer for small things; things of a few pixels disappear.
- **[in]** The forest is cut in patches of 60 m; a patch out of sight is not drawn. Ground and road also lie in pieces.

## 3. Textures (we have almost none)
- Compressed, power of two, no larger than needed, mipmaps on for 3D, Read/Write off, modest anisotropic filtering.
- **[measure]** Atlases, channel packing, mipmap streaming, crunch compression.

## 4. Draw calls
- **[in]** SRP Batcher with one material.
- Static batching for what never moves.
- **[in]** Instancing for many copies: trees, grass, rocks and fallen leaves are a list of places, not thousands of objects.
- **[in]** Full trees near the road, trees of about 150 triangles further away.
- `sharedMaterial` in code, never `.material`.

## 5. Light and shadow
- Baked light in sharp quality per room (rooms are small), mixed light for people, light probes for what moves, baked reflection probes.
- Short shadow distance, few cascades. **[measure]** Blob shadows.
- Fog and light beams: they also hide what is far away.
- Light patterns for lamps and torches (IES), cookies on spotlights (bars, broken lens).
- Flickering lamps with a hum. No shadows from a lamp that flickers if that costs too much.

## 6. Shaders and the screen
- Few transparent layers on top of each other: the gas is the risk here. Tight shapes for transparent sprites, little alpha clipping.
- Simple shaders, unused shader variants stripped.
- Render scale with FSR, ambient occlusion and bloom off on Low.

## 7. Code and physics
- Reuse objects that come and go (pooling).
- Box, sphere and capsule colliders; no mesh colliders without need.
- Animation pauses out of sight. **[measure]** Animation on the GPU.
- Input and camera in Update, physics in FixedUpdate.

## 8. Sound
- 3D sound with a natural falloff.
- Muffled behind walls and closed doors (raycast and low pass filter). Also for voice chat.
- Echo per room: hard bathroom, small dull space under the bed.
- Every footstep and door slightly different in pitch and volume (0.9 to 1.1).
- Music in layers that open up when danger comes closer.
- **[in]** Other sounds duck for an important one (a whisper, a scare, the laugh of the clock).
- Random sounds behind walls, above the ceiling and in vents: nails, footsteps.
- Short sounds Decompress on Load, medium Compressed in Memory, music and ambience Streaming.
- At most 32 real voices at the same time.
- **[in]** Babble voices: a buzz through three mouth shapes, one syllable per vowel of the subtitle, a tone per person, up for a question and down at the end.
- **[in]** Sounds calculated in our own code: engine, gravel, wind, leaves, crows, plucked strings, music box, bells.
- **[in]** Inside the van the engine is dull, outside it is open.
- **[in]** Music written per scene, with its own instruments and mood. A stop just before or after what matters.
- **[in]** Unease: notes that stand too close, strings that tremble, low voices without words, a slow heart.
- **[in]** A hinge squeaks because it sticks and slips: irregular little pushes through a few iron tones, faster as it moves faster.
- **[in]** Subtitles with the name of the speaker, at most two lines, dark box behind, growing with the voice.

## 9. Walking
- Weight: a short start and a short slide when stopping.
- Crouching: lower, slower, quieter.
- Footsteps by floor: wood, metal, water, carpet.
- **[choice]** Stamina: sprinting tires, panting, blurred sight.

## 10. Camera
- Soft head bob, stronger when running; can be turned off.
- Slight tilt when moving sideways, leaning around corners.
- View narrows with tension and focus, widens in a panic sprint.
- Shake with smooth noise: heavy footsteps, slamming doors.
- Information in the world (watch, torch), no floating bars.

## 11. Touching and looking at things
- One ray from the middle of the screen and one interface for everything that can be used.
- Pick up an object, bring it to the camera, turn it all the way around; something can be on the back.
- Drawers, doors and levers are dragged by hand with the mouse (joints), a door can stand ajar.
- Reading: zoom in and blur the background, no pop-up.

## 12. Puzzles
- Each puzzle is Locked, InProgress or Solved. Solved stays solved.
- A solved puzzle sends an event; doors, lights and sounds listen. Puzzles do not know each other.
- Multiplayer: the host decides the state, everybody sees the same.
- Dials and wheels turn on their own axis with a click per step. Not only codes: real physical puzzles.
- Hidden messages that show under a UV torch.
- Pressure rises while solving: lights fail one by one, gas fills the room, ticking speeds up.

## 13. Fear
- Scares that wait until somebody looks, or just turns away. Multiplayer: check the view of every player.
- Paintings or objects that change behind your back, only when nobody is looking.
- Monster sees (cone with raycasts) and hears (radius), also voices.
- Monster walks through halls, breaks doors, crawls through vents (NavMesh and links).
- A director that sends the monster closer, and pulls it back when players had enough.
- **[choice]** Sanity: hallucinations, distorted sound, moving shadows after too long in the dark.

## 14. Outside: big, far and autumn
- **[in]** First glimpse framed by trees, then hidden, then closer. The road decides what you see and when.
- **[in]** Things of a known size next to the castle: a door, stairs, a person, birds. Without them nobody sees how large it is.
- **[in]** Windows get smaller higher up, towers get thinner: they look taller than they are.
- **[in]** Low camera that looks up. Low sun behind the castle: dark shape, bright edges, long shadows towards you.
- **[in]** Fog that lies in the valley and glows towards the sun. The sky starts in the colour of the fog, mountains are only outlines.
- **[in]** Leaves lit as if the crown were one soft ball, sun shining through them, wind in the vertex shader.
- **[in]** Falling leaves: one mesh, moved by the graphics card, repeating in a box around the camera. No particle system.
- **[in]** Show size with a slow camera that rises or pulls back, not with a riding camera that turns to look.
- **[in]** Things that stand around tell the story: old cars, left luggage, graves.
- **[in]** The opening is a recorded film: separate film models (twice as fine, no simplifying), masonry and roof tiles in the material, full trees to the horizon, blur behind the speaker, far and fine shadows. Never use the film models in the game itself.
- **[measure]** Light beams through the trees as a cheap blur from the sun over the screen, instead of real volumetric fog.
- Wet road after rain, puddles that mirror the lit windows.

## 15. Faces and moving bodies
- **[in]** The voice and the mouth follow the same list of syllables (`Plan.Syllables`), the mouth a moment ahead. A few shapes are enough: closed, open, round.
- **[in]** The jaw, the cheeks and the brows move along, not only the lips.
- **[in]** Eyes jump and then rest. They go to the speaker first, the head follows. Friends blink, the host never does.
- **[in]** Who looks where is a fixed table. Never calculate it from live positions: somebody right behind you is as much left as right, and the head flips.
- **[in]** A camera in a vehicle leans along with the vehicle, otherwise everybody inside seems to shiver.
- **[in]** A foot stays where it stands until it is lifted, the knee is calculated, and the hips sink as far as the lowest foot needs. Works on stairs.
- **[in]** Measure motion over the whole film (`Steady.Measure`: degrees a second, shivers, sliding feet), and look at a face from close by at eight moments in a row (`Close.Take`). One still picture shows nothing of this.
- Blend shapes in Unity move once a frame. Fine in the game, not for pictures asked for in between.

## 16. Staging and weight
- **[in]** One action at a time. The next one starts when the last one has landed, everybody else stands still and watches the thing that moves.
- **[in]** Look at the scene from the side where nobody stands in front of whoever does the work.
- **[in]** Weight is in the body, not in the object: first the wind-up away from the target, then the whole body turns, the catcher sinks and steps back.
- **[in]** A gesture belongs to a moment (`Manners`). A loop that never stops looks like a machine.
- **[in]** A hand is aimed with two directions, the fingers and the palm. With angles for the joints alone it ends up backwards.
- **[in]** Iron rings in the ratios of a free bar (1, 2.76, 5.40, 8.93), several bars at once. A gate is a groan, a rattle, a thud, a ring, a bolt, and the walls that answer.
- **[in]** One big thing is revealed once. A second reveal of the same castle makes both smaller.
