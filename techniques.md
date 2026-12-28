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
- **[in]** Colour that runs through a name: per letter corner in the mesh of the text, no shader (`NameRainbow`).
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
- **[in]** Flickering lamps, warm ones only (`RoomsFeel`). A lamp is dimmer only while the picture is made and gets its own strength back after it, so the clock and other parts notice nothing. No extra shadows. The hum was left out.

## 6. Shaders and the screen
- Few transparent layers on top of each other: the gas is the risk here. Tight shapes for transparent sprites, little alpha clipping.
- Simple shaders, unused shader variants stripped.
- Render scale with FSR, ambient occlusion and bloom off on Low.

## 7. Code and physics
- **[in]** Reuse objects that come and go: ten rat bodies for the whole castle, a small fixed number of dust trickles for each room, no garbage per frame.
- Box, sphere and capsule colliders; no mesh colliders without need.
- Animation pauses out of sight. **[measure]** Animation on the GPU.
- Input and camera in Update, physics in FixedUpdate.

## 8. Sound
- 3D sound with a natural falloff.
- Muffled behind walls and closed doors (raycast and low pass filter). Also for voice chat.
- Echo per room: hard bathroom, small dull space under the bed.
- **[in]** Every footstep and door slightly different in pitch and volume (0.9 to 1.1), also glass and iron that tremble, and rats.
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
- **[in]** The room knows him before you see him: flames bow, glass and iron answer his steps, dust falls, rats run past you, 6 to 9 m before the door he is behind (`FeelRules`, `RatNest`). It says that he is near, never where he goes, and never happens without him. Gusts and a little luck in the distance keep it from being a radar.
- **[in]** What warns of danger warns again when the danger comes from another side.
- **[in]** The hunter guesses instead of knowing: the last place and direction somebody had, the door they ran to, clues per room that fade, and a small score per room and per cupboard (`HunterRules`). Left out: behaviour trees, influence maps, NavMesh.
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
- **[in]** The demon: the eyes jump at once, the head follows after 0.3 s, the shoulders later (`HunterActs`, `DemonPoses`).
- **[in]** Models made as loose programs that one open editor runs in turns of ten seconds: a dozen makers at once with one Unity, and no recompile of the project between two looks.
- Left out for the demon: a fixed table of who looks where (he looks at one thing), and blend shapes for a new smile (his model smiles all the time).
- Blend shapes in Unity move once a frame. Fine in the game, not for pictures asked for in between.

## 16. Staging and weight
- **[in]** One action at a time. The next one starts when the last one has landed, everybody else stands still and watches the thing that moves.
- **[in]** Look at the scene from the side where nobody stands in front of whoever does the work.
- **[in]** Weight is in the body, not in the object: first the wind-up away from the target, then the whole body turns, the catcher sinks and steps back.
- **[in]** A gesture belongs to a moment (`Manners`). A loop that never stops looks like a machine.
- **[in]** A gesture follows only from what every computer already knows (mood, place, door), with a chance worked out from the spot itself. Nothing is sent for it.
- **[in]** A drag through the castle is one list of points and one time: the host decides it, every computer draws it and lets the body trail behind by itself (`Minions`, `DragPose`). The head only follows when the leg is straight, so it goes around corners.
- **[in]** A body with a long neck is drawn further from what is before it. The rules keep his real place.
- **[in]** A hand is aimed with two directions, the fingers and the palm. With angles for the joints alone it ends up backwards.
- **[in]** Iron rings in the ratios of a free bar (1, 2.76, 5.40, 8.93), several bars at once. A gate is a groan, a rattle, a thud, a ring, a bolt, and the walls that answer.
- **[in]** One big thing is revealed once. A second reveal of the same castle makes both smaller.

## 17. The trip: everything goes strange, live
- **[in]** Bend the room in the vertex stage, around the eye (`Trip.hlsl`, `TripFold.hlsl`, `TripWorld.hlsl`). Within 0.6 m nothing bends, from 2.4 m everything does; floors and boxes for the feet stay as they are, so walking still works.
- **[in]** A state of the picture has one line in time (`TripMood`): colour first, bending second, trails and split last. The acts only add to it.
- **[in]** Melt with blend shapes on a copy, never on the friend: one skinned mesh for a whole person, two levels, made at the start.
- **[in]** One face forty times: one mesh whose mouth is worked out once, drawn with `Graphics.RenderMesh` only for the camera of whoever trips. A mirror or a second camera costs a whole picture more: left out.
- **[in]** Folding a room: the walls turn around their own hinge in the shader, as in origami with stiff panels (Origami Simulator, erikdemaine.org/papers/OrigamiSimulator_Origami7). What has turned past the eye is cut with a clip distance.
- **[in]** Something huge is small things close by with a small lens: the giant hands stand at scale 60, his face at 480 far away. One shadow cascade and few triangles there: four cascades over 2.6 million triangles made the driver give up.
- **[in]** Rise and silence: quiet for eight seconds, louder and stranger to the end, then everything off for the reveal.
- **[measure]** The first frame of an act makes its meshes and compiles its shaders. Prepare in the quiet seconds.
- An asset that several scenes use must be filled again, not deleted and made again: the other scene keeps pointing at the old one.
- In the editor: after changing a big shader first one tiny picture and a wait, then the real ones.

## 18. Small life
- **[in]** A rat is a point on a line; chest, waist, rump and tail are pulled along behind it, the feet stay where they are put down (`RatBody`).
- **[in]** The line along the walls, the holes and the ways over open floor are found once by the scene builder with ray casts (`LifePlaces`). No NavMesh.
- **[in]** Two on the same line: whoever is in the way of another goes past on the side of the open floor, in lanes of one rat wide. Whoever sits stays.
- **[in]** Moths and the spider follow from the time alone, and are drawn with instancing.
- **[in]** At true size and colour nobody saw the rats in the dark: a third larger, paler, a shine in the eyes.
- Left out: animation on the graphics card (ten bodies at most, 0.09 ms), flocking (the line is enough), physics for rats, chandeliers and dust, a particle system for dust (the doorways cannot cut it), sway in Clay.shader (the transforms are enough).
