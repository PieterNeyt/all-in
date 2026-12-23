using System.Collections.Generic;
using UnityEngine;

// Where everything is in the cellar and the three tunnels, in the world. The cellar stands in the origin. CellarSetup checks it against the rooms.
public static class CellarMap
{
    public const int Big = 0, Nerd = 1;
    public const int Bed = 0, CrateFront = 1, GapIn = 2, GapOut = 3, DoorIn = 4, DoorOut = 5, Lever = 6, Nave = 7, Lamp = 8, SecondOut = 9, SecondIn = 10, Turn = 11, Reader = 12, Passage = 13;

    public static readonly Vector3[] Places =
    {
        V(-6.9f, -4.5f), V(-7.1f, -5.2f), V(-8.05f, -3.5f), V(-8.05f, -2.1f), V(-6.63f, -3.5f), V(-6.63f, -2f), V(-4.95f, -1.8f), V(-6.4f, 0.2f), V(-2.4f, -0.35f), V(-3.27f, -2.1f), V(-3.27f, -3.5f), V(-1.35f, -3.5f), V(-1.4f, -4.4f), V(-9f, 0.65f),
    };

    public static readonly (int a, int b)[] Ways =
    {
        (Bed, CrateFront), (Bed, GapIn), (Bed, DoorIn), (GapIn, GapOut), (DoorIn, DoorOut), (GapOut, Nave), (DoorOut, Nave), (DoorOut, Lever), (GapOut, DoorOut), (Nave, Passage), (Nave, Lamp), (Lever, Lamp), (Lamp, SecondOut), (SecondOut, SecondIn), (SecondIn, Turn), (Turn, Reader),
    };

    public const float CrateFrom = -5.6f, CrateTo = -7.3f, CrateZ = -6.02f, CrateHalfX = 0.46f, CrateHalfZ = 0.32f, CrateHigh = 0.72f;

    static readonly float[] cost = new float[14];
    static readonly int[] next = new int[14];

    static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

    public static float CrateX(float share) => Mathf.Lerp(CrateFrom, CrateTo, share);

    public static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    static bool IsOpen(int a, int b, int body, bool isDoorOpen) =>
        a == GapIn && b == GapOut || a == SecondOut && b == SecondIn ? body == Nerd : !(a == DoorIn && b == DoorOut) || isDoorOpen;

    // The shortest way for this body, point by point. False when there is none.
    public static bool Find(Vector3 from, int to, int body, bool isDoorOpen, List<Vector3> way)
    {
        way.Clear();
        int at = Begin(from, to, body, isDoorOpen);
        if (at < 0) return false;
        for (; at != to; at = next[at]) way.Add(Places[at]);
        way.Add(Places[to]);
        return true;
    }

    // Where to walk to first. Afterwards next leads the rest of the way.
    static int Begin(Vector3 from, int to, int body, bool isDoorOpen)
    {
        for (int i = 0; i < cost.Length; i++) (cost[i], next[i]) = (float.PositiveInfinity, -1);
        cost[to] = 0f;
        for (bool isBetter = true; isBetter;)
        {
            isBetter = false;
            foreach ((int a, int b) in Ways)
            {
                if (!IsOpen(a, b, body, isDoorOpen)) continue;
                float length = Flat(Places[a], Places[b]);
                isBetter |= IsCheaper(a, b, length) | IsCheaper(b, a, length);
            }
        }
        int best = -1;
        float least = float.PositiveInfinity;
        for (int i = 0; i < Places.Length; i++)
        {
            // Not through a wall to a place that happens to be close.
            if (SpaceOf(Places[i]) != SpaceOf(from) || float.IsInfinity(cost[i])) continue;
            float all = cost[i] + Flat(from, Places[i]);
            if (all < least) (least, best) = (all, i);
        }
        return best;
    }

    static bool IsCheaper(int from, int over, float length)
    {
        if (cost[over] + length >= cost[from] - 0.001f) return false;
        (cost[from], next[from]) = (cost[over] + length, over);
        return true;
    }

    // 0 the vault, 1 and 2 the cells.
    public static int SpaceOf(Vector3 place) => place.z > -2.85f ? 0 : place.x < -4.75f ? 1 : 2;

    // The place closest to somebody that this body can get to from where it is.
    public static int Closest(Vector3 to, Vector3 from, int body, bool isDoorOpen)
    {
        int best = -1;
        float least = float.PositiveInfinity;
        for (int i = 0; i < Places.Length; i++)
        {
            float far = Flat(to, Places[i]) + (SpaceOf(to) == SpaceOf(Places[i]) ? 0f : 3f);
            if (far >= least || Begin(from, i, body, isDoorOpen) < 0) continue;
            (least, best) = (far, i);
        }
        return best;
    }

    // ---- The tunnels: three times the same, each in its own x and z (CellarTunnel)

    public const int Tunnels = 3;
    public const float MouthX = 2.3f, MiddleZ = 0.2f, InX = 3.9f, OutX = 8.5f, HalfWide = 0.95f, Deepest = 12.5f;
    // Whoever has been this deep and turns around, is put back a whole number of pieces of the corridor.
    public const float Deep = 10f, TurnsFrom = 8.7f, Back = 7.5f;
    static readonly Vector3 First = new Vector3(-16f, 0f, -3.25f), Further = new Vector3(-12f, 0f, 4.6f);

    public static Vector3 Origin(int tunnel) => First + Further * tunnel;

    // How far a tunnel is turned.
    public const float Turned = -90f;

    public static Vector3 World(int tunnel, Vector3 own) => Origin(tunnel) + new Vector3(-own.z, own.y, own.x);

    // -1 is the cellar.
    public static int TunnelOf(Vector3 place) => place.x > -10f ? -1 : Mathf.Min(Tunnels - 1, (int)((-10f - place.x) / 12f));

    public static Vector3 Own(int tunnel, Vector3 place)
    {
        Vector3 off = place - Origin(tunnel);
        return new Vector3(off.z, off.y, -off.x);
    }

    // How far into the left corridor, below 0 for whoever is not in it.
    public static float LeftDepth(Vector3 own) => Mathf.Abs(own.z - MiddleZ) > HalfWide + 0.1f ? -10f : MouthX - own.x;

    // Around the corner on the right, where no lamp comes.
    public static bool IsInDark(Vector3 own) => own.x > OutX - 1.2f && Mathf.Abs(own.z - MiddleZ) < 1.2f;

    // Close enough to the last door, also for whoever walks behind.
    public static bool IsOut(Vector3 own) => own.x > OutX - 1.7f && own.z > 3f;
}
