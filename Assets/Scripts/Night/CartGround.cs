using System;
using System.Collections.Generic;
using UnityEngine;

// A doorway as the cart sees it, in the places of its room: on the floor on the outer face of the wall, degrees out of the room, how wide the hole is, how far into the room the open leaves stand and how much is left between them.
[Serializable]
public struct CartPort
{
    public Vector3 At;
    public float Turn, Wide, Leaves, Between;
}

// How far every place in one room is from what a cart bumps into: walls, furniture, open doors and steps. In places of the room itself. Knows no scene.
public class CartGround
{
    // How far it goes on outside the room, how high the cart is and the highest thing it rolls over.
    public const float Cell = 0.05f, Outside = 1.4f, High = 1.05f, Steps = 0.06f;
    // How far around a doorway it counts as open.
    const float Around = 2.6f, Far = 1e6f;
    // Of Spread: cells in a square, from how far around the end it begins, and what is too narrow.
    const int Square = 4;
    const float Seeds = 2.5f, Narrow = 0.3f;

    // A floor with doors on it. Between two of them are stairs, and there she never goes with it.
    class Level
    {
        public float High;
        // With the doorways open, and with all of them shut.
        public float[] Open, Shut;
    }

    public readonly CartPort[] Ports;
    // Which way is out, by port.
    public readonly Vector3[] Outs;
    readonly List<Level> levels = new List<Level>();
    readonly int wide, deep;
    readonly float left, back;
    readonly Queue<int> line = new Queue<int>();

    public CartGround(CartThings.Floor[] floors, CartPort[] ports)
    {
        (Ports, Outs) = (ports, Array.ConvertAll(ports, p => Quaternion.Euler(0f, p.Turn, 0f) * Vector3.forward));
        (left, back, wide, deep) = (floors[0].Left, floors[0].Back, floors[0].Wide, floors[0].Deep);
        foreach (CartThings.Floor one in floors) levels.Add(Make(one));
    }

    // Which of the floors, or -1.
    public int LevelOf(float high) => levels.FindIndex(l => Mathf.Abs(l.High - high) < 0.5f);
    public float HighOf(int level) => levels[level].High;

    // Metres to the nearest thing. Through is the doorway that she goes through, or -1: the others are walls.
    public float Gap(int level, Vector3 at, int through)
    {
        int x = Mathf.FloorToInt((at.x - left) / Cell), z = Mathf.FloorToInt((at.z - back) / Cell);
        if (x < 0 || z < 0 || x >= wide || z >= deep) return 0f;
        bool isOpen = through >= 0 && (Ports[through].At - at).sqrMagnitude < Around * Around;
        return (isOpen ? levels[level].Open : levels[level].Shut)[z * wide + x];
    }

    // By room, null where there is no room.
    public static CartGround[] Of(CartThings things, int rooms)
    {
        var grounds = new CartGround[rooms];
        for (int i = 0; i < rooms; i++)
        {
            CartThings.Floor[] floors = Array.FindAll(things.Floors, f => f.Room == i);
            if (floors.Length > 0) grounds[i] = new CartGround(floors, things.Doors[i].Ports);
        }
        return grounds;
    }

    // How far it is around everything from every place to this one, in squares of 20 cm: with that the cart does not look for a way in a corner. Off the floor it stays infinite.
    public void Spread(int level, Vector3 to, int through, ref float[] far)
    {
        int across = wide / Square + 1, count = across * (deep / Square + 1);
        if (far == null || far.Length < count) far = new float[count];
        Array.Fill(far, float.PositiveInfinity);
        line.Clear();
        for (int i = 0; i < count; i++)
        {
            float metres = Flat(PlaceOf(i, across) - to);
            if (metres > Seeds || !IsFree(level, i, across, through)) continue;
            far[i] = metres;
            line.Enqueue(i);
        }
        while (line.Count > 0)
        {
            int i = line.Dequeue(), x = i % across, z = i / across;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (x + dx < 0 || z + dz < 0 || x + dx >= across || (z + dz) * across + x + dx >= count) continue;
                    int next = (z + dz) * across + x + dx;
                    float metres = far[i] + Square * Cell * (dx != 0 && dz != 0 ? 1.4142f : 1f);
                    if (metres >= far[next] - 0.001f || !IsFree(level, next, across, through)) continue;
                    far[next] = metres;
                    line.Enqueue(next);
                }
        }
    }

    public float FarOf(float[] far, Vector3 at)
    {
        int x = Mathf.FloorToInt((at.x - left) / Cell / Square), z = Mathf.FloorToInt((at.z - back) / Cell / Square), across = wide / Square + 1;
        return x < 0 || z < 0 || x >= across || z > deep / Square ? float.PositiveInfinity : far[z * across + x];
    }

    static float Flat(Vector3 off) => new Vector2(off.x, off.z).magnitude;
    Vector3 PlaceOf(int square, int across) => new Vector3(left + (square % across + 0.5f) * Square * Cell, 0f, back + (square / across + 0.5f) * Square * Cell);
    bool IsFree(int level, int square, int across, int through)
    {
        Vector3 at = PlaceOf(square, across);
        at.y = levels[level].High;
        return Gap(level, at, through) > Narrow;
    }

    Level Make(CartThings.Floor from)
    {
        float high = from.High;
        var solid = new bool[wide * deep];
        for (int i = 0; i < solid.Length; i++) solid[i] = from[i];
        foreach (CartPort port in Ports) if (Mathf.Abs(port.At.y - high) < 0.5f) Open(port, solid);
        float[] open = Distances(solid);
        foreach (CartPort port in Ports) if (Mathf.Abs(port.At.y - high) < 0.5f) Each(port, 0f, Outside, port.Wide, (i, _) => solid[i] = true);
        return new Level { High = high, Open = open, Shut = Distances(solid) };
    }

    // The hole goes on outside the room as if it had the same leaves there, and those of its own stand on both sides of it.
    void Open(CartPort port, bool[] solid)
    {
        Each(port, 0f, Outside, port.Between / 2f, (i, _) => solid[i] = false);
        Each(port, -port.Leaves, 0f, port.Wide / 2f, (i, aside) => solid[i] |= Mathf.Abs(aside) > port.Between / 2f);
    }

    // The cells from here to there on the way out, and as far aside.
    void Each(CartPort port, float from, float to, float aside, Action<int, float> does)
    {
        Quaternion turn = Quaternion.Euler(0f, port.Turn, 0f);
        for (float ahead = from + Cell / 4f; ahead < to; ahead += Cell / 2f)
            for (float across = -aside; across <= aside; across += Cell / 2f)
            {
                Vector3 at = port.At + turn * new Vector3(across, 0f, ahead);
                int x = Mathf.FloorToInt((at.x - left) / Cell), z = Mathf.FloorToInt((at.z - back) / Cell);
                if (x >= 0 && z >= 0 && x < wide && z < deep) does(z * wide + x, across);
            }
    }

    // To the nearest solid cell: first along every row, then the lowest parabola in every column (Felzenszwalb and Huttenlocher).
    float[] Distances(bool[] solid)
    {
        var far = new float[wide * deep];
        for (int z = 0; z < deep; z++)
        {
            float gone = Far;
            for (int x = 0; x < wide; x++) far[z * wide + x] = gone = solid[z * wide + x] ? 0f : gone + 1f;
            gone = Far;
            for (int x = wide - 1; x >= 0; x--) far[z * wide + x] = Mathf.Min(far[z * wide + x], gone = solid[z * wide + x] ? 0f : gone + 1f);
        }
        var (column, ends, lowest) = (new float[deep], new float[deep + 1], new int[deep]);
        for (int x = 0; x < wide; x++)
        {
            for (int z = 0; z < deep; z++) column[z] = Mathf.Min(far[z * wide + x] * far[z * wide + x], Far);
            int k = 0;
            (lowest[0], ends[0], ends[1]) = (0, -Far, Far);
            for (int z = 1; z < deep; z++)
            {
                float meets = Meets(z, lowest[k]);
                while (meets <= ends[k]) meets = Meets(z, lowest[--k]);
                (lowest[++k], ends[k], ends[k + 1]) = (z, meets, Far);
            }
            k = 0;
            for (int z = 0; z < deep; z++)
            {
                while (ends[k + 1] < z) k++;
                int off = z - lowest[k];
                far[z * wide + x] = Mathf.Max(0f, Mathf.Sqrt(off * off + column[lowest[k]]) - 0.5f) * Cell;
            }
        }
        return far;

        float Meets(int a, int b) => (column[a] + a * a - column[b] - b * b) / (2f * (a - b));
    }
}
