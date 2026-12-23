using System.Collections.Generic;
using UnityEngine;

// Where one can walk in the kitchen and the comfort room, for the host and for the body of the computer. The kitchen lies at the origin.
public static class BelowMap
{
    // From the middle of the kitchen to the middle of the comfort room.
    public static readonly Vector3 Comfort = new Vector3(16f, 0f, 1.4f);

    public const int Entry = 0, West = 1, Stove = 2, Block = 3, Waiter = 4, SouthWest = 5, BlockSouth = 6, Board = 7, East = 8, ColdDoor = 9, InCold = 10, NextDoor = 11, Grinder = 12, Pantry = 13, Jars = 14,
        In = 15, Corner = 16, South = 17, Desk = 18, Out = 19, Trolley = 20, Middle = 21, Tool = 22, Alcove = 23, LeverA = 24, Maiden = 25, InMaiden = 26, Centre = 27, BladeFrom = 28, BladeTo = 29, Plate = 30, LeverB = 31, Lounger = 32, DeskSide = 33, BehindDesk = 34, Wheel = 35, Cage = 36, DeskCorner = 37;

    public static readonly Vector3[] Places = Lay(
        K(-6.9f, 1.4f), K(-4.6f, 1.4f), K(-1.4f, 2.3f), K(-1f, 0.5f), K(-6.6f, 2.6f), K(-3.2f, -2.6f), K(-1f, -2f), K(1.2f, -3.4f), K(2.4f, -1f), K(2.8f, 2.05f), K(5.3f, 2.15f), K(6.6f, -2f), K(4.1f, -2.4f), K(-6.35f, -2.1f), K(-6.2f, -0.1f),
        C(-6.9f, -3.4f), C(-4.4f, -3.3f), C(-0.6f, -3.2f), C(2.7f, -3.6f), C(6.6f, -3.4f), C(-3.75f, -2.5f), C(-3.7f, 1.8f), C(-6.6f, 0f), C(-6f, 2.7f), C(-5.1f, 5.6f), C(-2.1f, 4.3f), C(-2.1f, 5.7f), C(1.6f, 1f), C(3.85f, 1.9f), C(3.85f, 4.45f), C(2.3f, 4.95f), C(1.5f, 5.7f), C(6.4f, 4.38f), C(4.4f, -5.6f), C(2.7f, -5.85f), C(0.2f, -1.6f), C(3.6f, -1.2f), C(4.4f, -4.2f));

    static readonly int[,] Ways =
    {
        { Entry, West }, { West, Stove }, { West, Block }, { West, Waiter }, { Entry, Waiter }, { West, Jars }, { Entry, Jars }, { Jars, Pantry }, { West, SouthWest }, { SouthWest, BlockSouth }, { BlockSouth, Board }, { BlockSouth, East }, { Block, East }, { Stove, Block }, { Stove, ColdDoor }, { Block, ColdDoor }, { East, ColdDoor }, { East, NextDoor }, { East, Grinder }, { Board, Grinder }, { Grinder, NextDoor }, { ColdDoor, InCold }, { NextDoor, In },
        { In, Corner }, { Corner, South }, { South, Desk }, { Desk, Out }, { Corner, Trolley }, { Trolley, Middle }, { Trolley, South }, { Corner, Tool }, { Tool, Alcove }, { Middle, Alcove }, { Alcove, LeverA }, { Middle, Maiden }, { Maiden, InMaiden }, { Middle, Centre }, { Centre, BladeFrom }, { BladeFrom, BladeTo }, { BladeTo, Plate }, { Plate, LeverB }, { BladeTo, Lounger }, { Desk, DeskCorner }, { DeskCorner, DeskSide }, { DeskSide, BehindDesk }, { DeskSide, Out }, { South, Wheel }, { Wheel, Cage }, { Cage, Centre }, { Cage, Desk }, { Cage, Out },
    };

    static readonly float[] far = new float[Places.Length];
    static readonly int[] from = new int[Places.Length];
    static readonly bool[] done = new bool[Places.Length];

    static Vector3 K(float x, float z) => new Vector3(x, 0f, z);
    static Vector3 C(float x, float z) => Comfort + new Vector3(x, 0f, z);
    static Vector3[] Lay(params Vector3[] places) => places;

    public static int WayCount => Ways.GetLength(0);
    public static (int a, int b) Way(int i) => (Ways[i, 0], Ways[i, 1]);

    public static int Nearest(Vector3 place)
    {
        int best = 0;
        for (int i = 1; i < Places.Length; i++) if ((Places[i] - place).sqrMagnitude < (Places[best] - place).sqrMagnitude) best = i;
        return best;
    }

    // Fills the way with the places to walk past, the last one included.
    public static void Find(Vector3 start, int goal, List<Vector3> way)
    {
        for (int i = 0; i < far.Length; i++) (far[i], from[i], done[i]) = (float.MaxValue, -1, false);
        // Backwards, so that the way comes out in the right order.
        far[goal] = 0f;
        int first = Nearest(start);
        while (!done[first])
        {
            int at = -1;
            for (int i = 0; i < far.Length; i++) if (!done[i] && (at < 0 || far[i] < far[at])) at = i;
            done[at] = true;
            for (int k = 0; k < Ways.GetLength(0); k++)
            {
                int next = Ways[k, 0] == at ? Ways[k, 1] : Ways[k, 1] == at ? Ways[k, 0] : -1;
                if (next < 0) continue;
                float length = far[at] + Vector3.Distance(Places[at], Places[next]);
                if (length < far[next]) (far[next], from[next]) = (length, at);
            }
        }
        way.Clear();
        for (int at = first; at >= 0; at = from[at]) way.Add(Places[at]);
        // Not back to where he already passed.
        if (way.Count > 1 && (start - way[1]).sqrMagnitude < (way[0] - way[1]).sqrMagnitude) way.RemoveAt(0);
    }
}
