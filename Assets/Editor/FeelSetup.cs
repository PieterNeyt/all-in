using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Editor: finds in every room what answers when he is near, and puts RoomsFeel in the scene. Called by NightSetup.
public static class FeelSetup
{
    const int MostCeiling = 24;

    // Name of the thing, how far its other end moves in metres, how fast, and whether it is cloth.
    static readonly (string name, float moves, float pace, bool isCloth)[] hanging =
    {
        ("Chandelier", 0.05f, 9f, false), ("Dining hall chandelier", 0.05f, 9f, false), ("BathHouse lantern", 0.02f, 13f, false), ("Bare lamp", 0.05f, 7f, false), ("Lantern", 0.02f, 11f, false),
        ("Cobweb corner", 0.03f, 4f, false), ("Cobweb wide", 0.03f, 4f, false), ("Cobweb strands", 0.12f, 3.4f, false), ("Library web", 0.03f, 4f, false), ("Dining hall cobweb", 0.03f, 4f, false),
        (RitualThings.CenserName, 0.04f, 5.5f, false), (RitualThings.ChimesName, 0.09f, 3.2f, false),
        ("Torn banner", 0.16f, 1.9f, true), ("Half banner", 0.14f, 2.1f, true), ("Dining hall long banner", 0.16f, 1.8f, true), ("Dining hall worn banner", 0.14f, 2.1f, true), ("BathHouse hanging sheet", 0.12f, 1.7f, true),
        (ThroneThings.ChandelierName, 0.06f, 8f, false), (ThroneThings.BannerName, 0.14f, 2f, true),
    };
    static readonly string[] glass = { ThroneThings.WalnutsName, ThroneThings.BaublesName, ThroneThings.BallsName, "Wall lamp", "Library lamp", "Library shelf lamp", "BathHouse mirror box", "BathHouse shelf", "Crypt night light", "Crypt night table teeth", "Dining hall cover", "Dining hall old place", "Vase on cabinet", "Table lamp", "Hideout show case", "Bedroom night table", "Bedroom table", "Drug table", "Drug shelf eyes", "Drug shelf roots" };
    static readonly string[] iron = { ThroneThings.ChandelierName, ThroneThings.TrumpetName, "Chandelier", "Dining hall chandelier", "BathHouse lantern", "BathHouse low pipes", "Bare lamp", "Lantern", "Armour axe", "Armour halberd", "Armour sword", "Dining hall shield", "Key board", "Gibbet", "Drug hooks", "Drug hood", RitualThings.CenserName };

    public static string Add(House house)
    {
        var feel = new GameObject("The rooms feel him").AddComponent<RoomsFeel>();
        (feel.Dust, feel.Clay) = (FeelModels.Mesh(), Model.Clay());
        feel.Rooms = Array.ConvertAll(house.Rooms, room => room == null ? null : AddTo(room));
        return string.Join("\n", feel.Rooms.Where(r => r != null).Select(r => $"{r.name}: {r.Fires.Length} fires with {r.Fires.Sum(f => f.Flicker.Flames.Length)} flames, {r.Lamps.Length} lamps, {r.Hangs.Length} hang, {r.Rings.Count(g => g.IsGlass)} of glass, {r.Rings.Count(g => !g.IsGlass)} of iron, {r.Ceiling.Length} places at the ceiling"));
    }

    static FeelPlaces AddTo(Room room)
    {
        Transform inside = room.transform;
        Transform[] things = inside.GetComponentsInChildren<Transform>(true);
        var places = room.gameObject.AddComponent<FeelPlaces>();
        places.Fires = room.GetComponentsInChildren<Flicker>(true).Where(f => f.Flames.Length > 0)
            .Select(f => new FeelPlaces.Fire { Flicker = f, At = inside.InverseTransformPoint(f.Flames.Aggregate(Vector3.zero, (sum, flame) => sum + flame.position) / f.Flames.Length) }).ToArray();
        // What burns is warm; the moon does not shiver.
        places.Lamps = room.Lamps.Where(l => l.color.r > l.color.b * 1.2f).Select(l => new FeelPlaces.Flame { Lamp = l, At = inside.InverseTransformPoint(l.transform.position) }).ToArray();
        places.Hangs = hanging.SelectMany(h => things.Where(t => t.name == h.name && !HasSame(t)).Select(t => Hang(inside, t, h.moves, h.pace, h.isCloth))).ToArray();
        places.Rings = things.Where(t => glass.Contains(t.name) && !HasSame(t)).Select(t => new FeelPlaces.Ringing { At = Whole(inside, t).center, IsGlass = true })
            .Concat(things.Where(t => iron.Contains(t.name) && !HasSame(t)).Select(t => new FeelPlaces.Ringing { At = Whole(inside, t).center })).ToArray();
        places.Ceiling = CeilingOf(room);
        if (places.Ceiling.Length == 0) throw new InvalidOperationException($"{room.Name}: no places at the ceiling.");
        return places;
    }

    // Some models have a part of the same name.
    static bool HasSame(Transform thing) => thing.parent != null && thing.parent.name == thing.name || thing.GetComponentsInChildren<Renderer>(true).Length == 0;

    static Bounds Whole(Transform inside, Transform thing)
    {
        Bounds? all = null;
        foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>(true))
        {
            // A rope or a thread gets its mesh only when the game plays.
            if (part.sharedMesh == null) continue;
            Matrix4x4 into = inside.worldToLocalMatrix * part.transform.localToWorldMatrix;
            Bounds own = part.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = into.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, new Vector3(i & 1, i >> 1 & 1, i >> 2) * 2f - Vector3.one));
                if (all is Bounds before)
                {
                    before.Encapsulate(corner);
                    all = before;
                }
                else all = new Bounds(corner, Vector3.zero);
            }
        }
        return all.Value;
    }

    static FeelPlaces.Hanging Hang(Transform inside, Transform thing, float moves, float pace, bool isCloth)
    {
        Bounds whole = Whole(inside, thing);
        // It turns around its own origin, where it hangs.
        float length = Mathf.Max(0.8f, inside.InverseTransformPoint(thing.position).y - whole.min.y);
        return new FeelPlaces.Hanging { On = thing, Rest = thing.localRotation, At = whole.center, Swing = Mathf.Atan(moves / length) * Mathf.Rad2Deg, Pace = pace, IsCloth = isCloth };
    }

    static Vector4[] CeilingOf(Room room)
    {
        RoomRays rays = RoomRays.Of(room.transform);
        float floor = Mathf.Min(0f, room.Ports.Min(p => room.transform.InverseTransformPoint(p.At.position).y));
        var chance = new System.Random(room.Name.Length);
        var found = new List<Vector4>();
        for (int k = 0; k < 3000 && found.Count < MostCeiling; k++)
        {
            Light lamp = room.Lamps[chance.Next(room.Lamps.Length)];
            float turn = (float)chance.NextDouble() * 360f, far = Mathf.Lerp(0.5f, 2.6f, (float)chance.NextDouble());
            Vector3 from = room.transform.InverseTransformPoint(lamp.transform.position) + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * far;
            from.y = floor + 1.9f;
            if (!room.Bounds.Contains(from) || !rays.Shoot(from, Vector3.up, 16f, out RoomRays.Hit roof) || roof.IsBack || roof.Far < 0.5f || rays.Normal[roof.Side].y > -0.5f) continue;
            if (!rays.Shoot(from, Vector3.down, 3f, out RoomRays.Hit below) || below.IsBack || below.Far < 0.6f) continue;
            Vector3 top = from + Vector3.up * (roof.Far - 0.02f);
            if (found.Any(f => (new Vector2(f.x, f.z) - new Vector2(top.x, top.z)).magnitude < 0.6f)) continue;
            found.Add(new Vector4(top.x, top.y, top.z, roof.Far + below.Far));
        }
        return found.ToArray();
    }
}
