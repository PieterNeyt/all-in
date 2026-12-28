using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The room of the Glutton: one piece of bare stone that grew open around him, from a low throat behind the door to the wall he is in.
// Origin on the floor of the door, in the middle. Before him the floor lies Deep lower.
public static class GluttonRoom
{
    public const string Name = "Glutton room";
    public const float Half = 3.5f, Deep = 1f, High = 5f;
    const float Outer = RoomPlan.WallThick, DoorHalf = 1.48f, DoorHigh = 3.78f, Porch = -2.65f, Throat = -2.25f, Opens = -2.1f, Flat = 1.2f, ThroatHalf = 1.1f, ThroatHigh = 2.2f, Worth = 0.35f;

    public static readonly RoomPlan Plan = new RoomPlan
    {
        Name = Name,
        Size = V(2f * (Half + Outer), High + 0.2f, 2f * (Half + Outer)),
        Ports = new[] { new RoomPlan.Port("Previous", V(0f, 0f, -Half - Outer), 180f) },
        Solid = Solids().ToArray(),
        Lamps = new[]
        {
            // From the way in, so that he throws his own shadow up the wall.
            new RoomPlan.Lamp("From the throat", "#ffa766", V(0f, 1.95f, -1.9f), 9f, 15f, true, 80f, V(0f, 1.6f, Half)),
            new RoomPlan.Lamp("His bile", "#9aa84a", V(0f, -0.55f, 1.9f), 4.5f, 3f),
        },
        Things = new[] { new RoomPlan.Spot(Glutton.Name, V(0f, -Deep, Half), 180f) },
    };

    static float Soft(float from, float to, float z) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, z));
    static float Between(float z, float door, float throat, float back)
    {
        float t = Mathf.InverseLerp(Opens, Half, z);
        return Mathf.Lerp(Mathf.Lerp(door, throat, Soft(Porch, Throat, z)), back, (t + Soft(Opens, Half, z)) / 2f);
    }

    static float WideAt(float z) => Between(z, DoorHalf, ThroatHalf, Half);
    static float TopAt(float z) => Between(z, DoorHigh, ThroatHigh, High);
    // Half straight and half soft: never steeper than 21 degrees.
    public static float FloorAt(float z) => -Deep * (Mathf.InverseLerp(Opens, Flat, z) + Soft(Opens, Flat, z)) / 2f;

    // ---- Collision

    static IEnumerable<RoomPlan.Box> Solids()
    {
        const float wide = 2f * (Half + Outer), thick = 0.4f, tall = High + Deep + 1f, middle = (High - Deep) / 2f;
        foreach (RoomPlan.Box box in SolidWall("Door wall", V(-Half - Outer, 0f, -Half), V(Half + Outer, 0f, -Half), High, Half + Outer)) yield return box;
        yield return new RoomPlan.Box("Back wall", V(0f, middle, Half + Outer / 2f), V(wide, tall, Outer));
        yield return new RoomPlan.Box("Face", V(0f, 1f, Half - 0.65f), V(2.3f, 4.4f, 1.3f));
        foreach ((float a, float b) in Pairs(-Half - Outer, Opens, -1.3f, -0.45f, 0.4f, Flat, Half + Outer)) yield return Slab("Floor", a, b, FloorAt(a), FloorAt(b), -0.25f, wide);
        foreach ((float a, float b) in Pairs(-Half, Porch, Throat, Opens, -0.9f, 0.4f, 1.9f, Half)) yield return Slab("Ceiling", a, b, TopAt(a), TopAt(b), 0.25f, wide);
        foreach ((float a, float b) in Pairs(-Half, Porch, Throat, Opens, -0.9f, 0.4f, 1.9f, Half))
            foreach (float side in Sides)
            {
                Vector3 from = V(side * WideAt(a), middle, a), to = V(side * WideAt(b), middle, b), way = to - from, out_ = V(way.z, 0f, -way.x).normalized * side;
                yield return new RoomPlan.Box("Side", (from + to) / 2f + out_ * (thick / 2f), V(thick, tall, way.magnitude), V(0f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 0f));
            }
    }

    static IEnumerable<(float a, float b)> Pairs(params float[] z) => Enumerable.Range(1, z.Length - 1).Select(i => (z[i - 1], z[i]));

    // Off: half as thick, above or below the line.
    static RoomPlan.Box Slab(string name, float z0, float z1, float y0, float y1, float off, float wide)
    {
        Vector3 way = V(0f, y1 - y0, z1 - z0), up = V(0f, way.z, -way.y).normalized;
        return new RoomPlan.Box(name, V(0f, (y0 + y1) / 2f, (z0 + z1) / 2f) + up * off, V(wide, 2f * Mathf.Abs(off), way.magnitude), V(Mathf.Atan2(-way.y, way.z) * Mathf.Rad2Deg, 0f, 0f));
    }

    // ---- Shell

    public static GameObject[] Things() => new[] { Glutton.Build() };

    public static GameObject Build()
    {
        var model = new Model(Name);
        var stone = new Sculpt();
        stone.Hide(Glutton.Stone, 61, 73, Skin, (p, n, r, c) => Glutton.Rock(Glutton.FromRoom(p), n, Glutton.Stone.Color));
        Sculpt.Lighten(Worth, stone);
        model.Part("Stone", null, Vector3.zero, stone);
        return model.Save();
    }

    // Along from the doorway to a little behind his wall, around from the right over the ceiling and back below the feet.
    static Vector3 Skin(float along, float around)
    {
        float z = Mathf.Lerp(-Half - 0.1f, Half + 0.1f, along), low = FloorAt(z), top = TopAt(z), middle = (low + top) / 2f, wide = WideAt(z);
        // Evenly over the edge of a square, and that square blown round.
        float edge = Mathf.Repeat(around, 1f) * 8f;
        Vector2 at = edge < 1f ? H(1f, edge) : edge < 3f ? H(2f - edge, 1f) : edge < 5f ? H(-1f, 4f - edge) : edge < 7f ? H(edge - 6f, -1f) : H(1f, edge - 8f);
        float round = Mathf.Lerp(12f, at.y > 0f ? 4f : 8f, Soft(Porch, Throat, z));
        at /= Mathf.Pow(Mathf.Pow(Mathf.Abs(at.x), round) + Mathf.Pow(Mathf.Abs(at.y), round), 1f / round);
        // Round into his wall, without a corner.
        float turns = Mathf.InverseLerp(Half - 0.6f, Half - 0.06f, z), closes = 1f - 0.18f * (1f - Mathf.Sqrt(1f - turns * turns));
        at *= closes;
        Vector3 p = V(at.x * wide, middle + at.y * (top - low) / 2f, z);
        // Rings like those of a throat, that he pulled towards himself. Feet want an even floor.
        float much = Soft(Porch, -0.5f, z) * Soft(Half, Half - 0.6f, z) * Mathf.Lerp(1f, 0.12f, Flesh.Step(-0.55f, -0.9f, at.y));
        float rough = 0.2f * (Flesh.Noise(p, 0.9f) - 0.5f) + 0.05f * (Flesh.Noise(p, 3.7f) - 0.5f) + 0.06f * Mathf.Sin(z * 6.5f + 3f * Flesh.Noise(p, 0.7f));
        Vector2 inwards = -H(at.x, at.y).normalized;
        return p + V(inwards.x, inwards.y, 0f) * (rough * much);
    }
}
