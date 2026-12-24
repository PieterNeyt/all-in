# In this order
1. `surface`, `small` and `triangles` may go in before or after this one: both orders fit and compile. `picture` and `notes` were not finished when this was checked.
2. `cp -r Drafts/Round10/shadows/Assets/. Assets/` and `cp Drafts/Round10/shadows/AgentScripts/ShadowQuality.cs AgentScripts/`
3. `node AgentScripts/fixes.js Drafts/Round10/shadows/FIXES.md`, and again with `really`; `bash AgentScripts/go.sh`
4. Run `ShadowQuality.Make()` once. It sets High and Auto to Medium soft shadows (nine reads instead of sixteen).
5. `bash AgentScripts/rebuild.sh`: all rooms, Hall, Castle, Dinner. Then Hunt, Cellar, Below and Escape, which are made from the hall or from the rooms. Do not leave Hunt out: without its LampShadows five lamps throw at once and URP halves every map.

# Rules
- A lamp with a shadow belongs in Room.Lamps of a room that LampShadows knows. At most one point lamp and two spots throw at a time.
- Prefer a spot (`wide` and `to` of RoomPlan.Lamp): one side to draw instead of six.
- A thing smaller than 0.3 m throws none. Called Painting, Banner, Rug, Floor, Ceiling, Threshold or Place: none either.

# To measure (the tour has the switches)
- `no shadows`: what all of it still costs. `nothing throws a shadow`: the drawing of the maps alone. The difference is the reading per pixel.
- `no shadow all around` and `no shadow of spots`: which kind is left to cut.
- `soft shadows high`: what step 4 gained. `lamps reach half`: whether the ranges can go further.

# To look at by hand
- Hall: walk from the door to the cloakroom and up the stairs. The shadow goes over from chandelier to cloak lamp to clock in 0.8 s; between them there is a moment with only the moons.
- Dining hall: the shadow of the host over the table. The moon behind him now shines only forward, so the wall and window behind him are darker.
- Library, portrait gallery, bath house: the ceiling and the tops of the walls get no direct light from the moon any more.
- Bedroom: bars and chair ears over floor and bed, and whether the edge of the moonlight shows.
- Look down at yourself, look in a mirror, and take an album photo: head there, head shadow there, no double head.
- Banners and paintings without a shadow; the dimmer spots between the wall lamps of the hall.

# Unproven
- Nothing ran in Unity. Triangles are counted from the saved scenes with whole meshes per side, so they are upper bounds. For people without a fixed level the full mesh is counted.
- The milliseconds are an estimate.
- Keeping the maps from one frame to the next: URP can only do that for the whole atlas and keeps it internal. Not done.
