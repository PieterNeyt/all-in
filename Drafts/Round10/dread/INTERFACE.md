# Dread: how to make somebody afraid (interface, first version, names are fixed)
Copy `Assets/Scripts/Fear.cs` and `Stub/Dread.cs` into your Check copy to compile. Do NOT deliver either: `dread` delivers the real ones under the same names.
All calls are static, cheap, never null, and safe before the scene is ready. **They play on this computer only.** What both must hear is called on both, from shared state, like Mixer.Play.

| Call | When |
|---|---|
| `Dread.Say(Fear.X, place)` / `Say(Fear.X, transform)` | Once. Place in the world; walls, doors and distance are done for you. With a transform it moves along. |
| `Dread.Keep(Fear.X, transform, 0..1)` | EVERY FRAME for as long as it goes on; stops by itself, without a click, when you stop asking. For GlassRim, OtherHeart, UnderNapkin. |
| `Dread.Level(0..1)` | How bad it is now. Set it when it changes, or every frame. 0 = ordinary, 0.5 = something is wrong, 1 = it is next to you. Sound and picture follow slowly by themselves. |
| `Dread.Hush(seconds)` | Clock, wind, music, candles fall away, steps get dull. Call it 1.5 to 4 s BEFORE something. Silence is the strongest one: use it more than sounds. |
| `Dread.Fright(place, silence)` | The loud one. First silence, then it. At most two in the evening, one with Gentle: returns false when they are used up, and then does nothing. Count on false. |
| `Dread.Watched(place, 0..1)` | EVERY FRAME while something looks at you: the edges darken away from it. |
| `Dread.Napkin(0..1)` | EVERY FRAME while you sit under a napkin: cloth over the view, own breath. |
| `Dread.Copies(player.transform, metres)` | EVERY FRAME while steps copy that walker behind their back; stops one step later than they do. |
| `Dread.Limb(place)` | Gives OnWood or OnStone for the floor there; on the table use OnCloth yourself. |
| `Dread.OwnWords(place, Speaker whose)` | Something `whose` really said tonight, too slow and far away. False when there is nothing (no microphone, switched off): then nothing plays, use a subtitle line. |
| `Dread.Remember(entry, variant)` | Nothing to do: Voice calls this itself. |

Rules: one sound at a time, then wait. Never two of the same kind within 20 s, except limbs. Nothing louder than Fright.

**Name clash:** `Teller` and everything made from it (Evening, ...) has a property called `Dread`. Inside those classes write `global::Dread.Say(...)`, like NpcCast does with `global::Talk`.
