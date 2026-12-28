using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The cart with her behind the handle, in places of a room: the floor between the two big wheels, and which way she is from there, in parts of a full turn.
public struct CartPose
{
    // From the big wheels to between her feet.
    public const float Arm = 1.58f;
    public const int Turns = 24;

    public Vector3 Axle;
    public int Heading;

    public CartPose(Vector3 axle, int heading) => (Axle, Heading) = (axle, (heading % Turns + Turns) % Turns);
    public static int HeadingOf(float degrees) => Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) * Turns / 360f) % Turns;
    public float Turn => Heading * 360f / Turns;
    public Vector3 Her => On(Axle, Turn, Arm);
    // Half through a doorway.
    public static CartPose In(CartPort door, bool isHerOut)
    {
        int heading = HeadingOf(door.Turn + (isHerOut ? 0f : 180f));
        return new CartPose(On(door.At, heading * 360f / Turns, -Arm * 0.45f), heading);
    }
    public static Vector3 On(Vector3 axle, float turn, float far) => axle + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * far;
}

// One piece of her way: to where, and whether she pushes the cart before her or pulls it behind her.
public struct CartStep
{
    public CartPose To;
    public bool IsPushed;
}

// Finds a way for her and the cart together. The big wheels only roll or turn on the spot, as those of a wheelchair, so the cart never slides aside; every place in between is looked at.
// Piece by piece, because a long way takes more than one frame.
public class CartWay
{
    // The cart is so wide from its middle, and these are the balls that cover it, from the big wheels on; the last one is she herself.
    public const float Wide = 0.4f;
    const float Herself = 0.36f, Sign = 0.2f;
    static readonly float[] Balls = { CartPose.Arm, 1.1f, 0.9f, 0.7f, 0.5f, 0.3f, 0.1f, -0.14f };
    const float Rolls = 0.25f, Finest = 0.09f, Bucket = 0.2f, Backwards = 2.5f, Changes = 1.5f, Close = 0.2f, CloseCosts = 1.5f;
    // Above 1 the way is found sooner, and is a little longer.
    const float Towards = 1.4f;
    // Metres before a doorway where the cart waits, so that the leaves come past; how far from there and from the middle is right too, and how much of its length goes to the door.
    const float BeforeDoor = 0.08f, DoorDeep = 0.45f, DoorAside = 0.45f, Straight = 1.1f, OutOfDoor = 0.7f;
    // The last ball behind the big wheels.
    const float Nose = 0.14f;
    // After so many places she gives up.
    public int Most = 150000;

    struct Node
    {
        public CartPose At;
        public float Cost;
        public int From;
        // 1 when she pulls, -1 when she pushes, 0 when the cart only turns.
        public sbyte Rolled;
    }

    readonly IHunterWorld world;
    readonly CartGround[] grounds;
    readonly List<Node> nodes = new List<Node>();
    readonly Dictionary<int, int> known = new Dictionary<int, int>();
    readonly List<(float worth, int node)> heap = new List<(float, int)>();
    readonly HashSet<int> done = new HashSet<int>();
    int room, level, through;
    Func<CartPose, bool> isThere;
    Vector3? goal;
    float[] far;
    bool isLoaded;

    // Signs that stand on the floor of this room.
    public readonly List<Vector3> Signs = new List<Vector3>();
    public readonly List<CartStep> Found = new List<CartStep>();

    // Everywhere it can come from where it began, once the search is over.
    public IReadOnlyCollection<int> Seen => done;
    public IEnumerable<CartPose> Places => known.Values.Select(i => nodes[i].At);

    // Without a world there is only the piece of doorway behind every door.
    public CartWay(IHunterWorld world, CartGround[] grounds) => (this.world, this.grounds) = (world, grounds);

    // ---- Where the cart can stand

    // The same place seen from the room behind this door.
    public Vector3 Behind(int room, int port, Vector3 at, out int next, out int own, out float turned)
    {
        next = world.Behind(room, port, out own);
        CartPort here = grounds[room].Ports[port], there = grounds[next].Ports[own];
        turned = there.Turn + 180f - here.Turn;
        return there.At + Quaternion.Euler(0f, turned, 0f) * (at - here.At);
    }

    // Metres past the outer face of the wall, below 0 inside.
    public float Past(int room, int port, Vector3 at) => Vector3.Dot(at - grounds[room].Ports[port].At, grounds[room].Outs[port]);

    // Through is the doorway it stands in, or -1.
    public bool Fits(int room, int level, int through, Vector3 axle, float turn, out float left)
    {
        left = float.PositiveInfinity;
        Vector3 ahead = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
        for (int i = 0; i < Balls.Length; i++)
        {
            Vector3 at = axle + ahead * Balls[i];
            float gap = Gap(room, level, through, at) - (i == 0 ? Herself : Wide);
            if (gap < 0f) return false;
            left = Mathf.Min(left, gap);
            for (int k = 0; k < Signs.Count; k++) if ((Signs[k] - at).sqrMagnitude < (Wide + Sign) * (Wide + Sign)) return false;
        }
        return true;
    }

    float Gap(int room, int level, int through, Vector3 at)
    {
        if (through < 0 || world == null || Past(room, through, at) <= 0f) return grounds[room].Gap(level, at, through);
        Vector3 there = Behind(room, through, at, out int next, out int own, out _);
        return grounds[next].Gap(grounds[next].LevelOf(there.y), there, own);
    }

    // One end of it before the hole, and all of it out of the way of the leaves. It need not stand straight: the way through is looked for from there.
    public static bool IsBefore(CartPose pose, CartPort door, bool isHerFirst, bool isNoseFirst)
    {
        Quaternion back = Quaternion.Euler(0f, -door.Turn, 0f);
        Vector3 her = back * (pose.Her - door.At), nose = back * (CartPose.On(pose.Axle, pose.Turn, -Nose) - door.At);
        float first = -Mathf.Max(her.z, nose.z), from = door.Leaves + BeforeDoor + Wide, aside = Mathf.Abs(her.z > nose.z ? her.x : nose.x);
        return first > from && first < from + DoorDeep && aside < DoorAside && Mathf.Abs(her.z - nose.z) > Straight && (her.z > nose.z ? isHerFirst : isNoseFirst);
    }

    public bool IsOut(int room, int through, CartPose pose) => Past(room, through, pose.Axle) < -OutOfDoor && Past(room, through, pose.Her) < -OutOfDoor;

    // ---- The search

    public bool IsBusy { get; private set; }

    // It looks towards the goal, isThere has the last word.
    public void Begin(int room, int through, CartPose from, bool isLoaded, Vector3? goal, Func<CartPose, bool> isThere)
    {
        (this.room, this.through, this.isLoaded, this.goal, this.isThere) = (room, through, isLoaded, goal, isThere);
        level = grounds[room].LevelOf(from.Axle.y);
        if (goal is Vector3 to) grounds[room].Spread(level, to, through, ref far);
        nodes.Clear();
        known.Clear();
        heap.Clear();
        done.Clear();
        Found.Clear();
        IsBusy = true;
        Add(from, 0f, -1, 0);
    }

    // Looks on. True when it is over: then the way is in Found, or there is none.
    public bool Step(int most, out bool isFound)
    {
        isFound = false;
        for (int k = 0; k < most; k++)
        {
            if (heap.Count == 0 || nodes.Count > Most) return Ends();
            int i = Pop();
            Node node = nodes[i];
            if (!done.Add(KeyOf(node.At))) continue;
            if (isThere(node.At))
            {
                Trace(i);
                isFound = true;
                return Ends();
            }
            for (int roll = -1; roll <= 1; roll++)
                for (int turn = -1; turn <= 1; turn++)
                    if (roll != 0 || turn != 0) Try(i, node, roll, turn);
        }
        return false;
    }

    bool Ends()
    {
        IsBusy = false;
        return true;
    }

    void Try(int from, Node node, int roll, int turn)
    {
        float was = node.At.Turn, goes = turn * 360f / CartPose.Turns;
        Vector3 axle = node.At.Axle + Quaternion.Euler(0f, was + goes / 2f, 0f) * Vector3.forward * (roll * Rolls);
        var to = new CartPose(axle, node.At.Heading + turn);
        int key = KeyOf(to);
        if (done.Contains(key)) return;
        float hers = (to.Her - node.At.Her).magnitude, left = float.PositiveInfinity;
        int parts = Mathf.CeilToInt(Mathf.Max(hers, Rolls * Mathf.Abs(roll)) / Finest);
        for (int i = parts; i > 0; i--)
        {
            if (!Fits(room, level, through, Vector3.Lerp(node.At.Axle, axle, i / (float)parts), was + goes * i / parts, out float gap)) return;
            left = Mathf.Min(left, gap);
        }
        // Loaded she would rather have him before her, empty she would rather pull.
        bool isWrong = roll != 0 && roll > 0 == isLoaded;
        float cost = Mathf.Max(hers, Rolls * Mathf.Abs(roll)) * (isWrong ? Backwards : 1f) + (roll * node.Rolled < 0 ? Changes : 0f) + Mathf.Max(0f, Close - left) * CloseCosts;
        Add(to, node.Cost + cost, from, roll == 0 ? node.Rolled : (sbyte)roll);
    }

    public static int KeyOf(CartPose at) => ((Mathf.RoundToInt(at.Axle.x / Bucket) + 512) * 1024 + Mathf.RoundToInt(at.Axle.z / Bucket) + 512) * CartPose.Turns + at.Heading;

    void Add(CartPose at, float cost, int from, sbyte rolled)
    {
        int key = KeyOf(at);
        if (known.TryGetValue(key, out int old) && nodes[old].Cost <= cost) return;
        known[key] = nodes.Count;
        nodes.Add(new Node { At = at, Cost = cost, From = from, Rolled = rolled });
        Push(cost + (goal == null ? 0f : Towards * Left(at)), nodes.Count - 1);
    }

    // Of the big wheels. In a doorway the straight line.
    float Left(CartPose at)
    {
        float metres = grounds[room].FarOf(far, at.Axle);
        return float.IsInfinity(metres) ? (at.Axle - goal.Value).magnitude : metres;
    }

    void Trace(int last)
    {
        for (int i = last; nodes[i].From >= 0; i = nodes[i].From) Found.Add(new CartStep { To = nodes[i].At, IsPushed = nodes[i].Rolled < 0 });
        Found.Reverse();
        // A turn on the spot before the first roll belongs to that roll.
        for (int i = Found.Count - 2; i >= 0; i--)
            if ((Found[i].To.Axle - (i == 0 ? nodes[0].At : Found[i - 1].To).Axle).sqrMagnitude < 1e-6f) Found[i] = new CartStep { To = Found[i].To, IsPushed = Found[i + 1].IsPushed };
    }

    void Push(float worth, int node)
    {
        heap.Add((worth, node));
        for (int i = heap.Count - 1; i > 0 && heap[(i - 1) / 2].worth > heap[i].worth; i = (i - 1) / 2) (heap[i], heap[(i - 1) / 2]) = (heap[(i - 1) / 2], heap[i]);
    }

    int Pop()
    {
        int best = heap[0].node;
        heap[0] = heap[heap.Count - 1];
        heap.RemoveAt(heap.Count - 1);
        for (int i = 0; ;)
        {
            int low = i;
            for (int k = 2 * i + 1; k <= 2 * i + 2; k++) if (k < heap.Count && heap[k].worth < heap[low].worth) low = k;
            if (low == i) return best;
            (heap[i], heap[low]) = (heap[low], heap[i]);
            i = low;
        }
    }
}
