using System;
using UnityEngine;
using UnityEngine.Rendering;

// All chairs of the room in a few draws. They turn to the door where you stand, but only behind your back.
public class ChairCrowd : MonoBehaviour
{
    [Serializable]
    public struct Kind
    {
        public Mesh Mesh;
        // The places of this kind in the lists below.
        public int[] Seats;
    }

    const int Levels = 3;
    const float HalfView = 62f, MoveTime = 0.7f, TurnsTo = 25f;
    static float NearTo = 3.2f, MiddleTo = 7f, ShadowTo = 6f;

    public Room Room;
    public Material Clay;
    public Kind[] Kinds;
    // In the room. A stack shares its place and turns as one; Above is where in the stack.
    public Vector3[] At, Above;
    public float[] Size, Off;
    // The places of every row, from left to right.
    public Row[] Rows;

    [Serializable]
    public struct Row
    {
        public int[] Seats;
    }

    // How high a chair is lifted, by its place.
    [NonSerialized] public float[] Lift;
    // What they look at, in the room.
    [NonSerialized] public Vector3 Target;
    // The place that looks the other way, or -1. Or all of them.
    [NonSerialized] public int Odd = -1;
    [NonSerialized] public bool AreAway;

    // The room it belongs to and one more, for the doorways of the castle; 0 is drawn everywhere.
    [NonSerialized] public uint Number;

    // Of every chair how it leans, in the room.
    Matrix4x4[] leans;
    bool[] areLeaning;
    float[] turns;
    int[] rowOf, placeInRow, shownMoves;
    float[] moving;
    Matrix4x4[] own;
    readonly Matrix4x4[][] ready = new Matrix4x4[Levels + 1][];
    readonly int[] counts = new int[Levels + 1];

    void Awake()
    {
        int count = At.Length;
        (turns, rowOf, placeInRow, own, Lift) = (new float[count], new int[count], new int[count], new Matrix4x4[count], new float[count]);
        (shownMoves, moving) = (new int[Rows.Length], new float[Rows.Length]);
        (leans, areLeaning) = (new Matrix4x4[count], new bool[count]);
        Array.Fill(leans, Matrix4x4.identity);
        Array.Fill(rowOf, -1);
        for (int r = 0; r < Rows.Length; r++)
            for (int i = 0; i < Rows[r].Seats.Length; i++) (rowOf[Rows[r].Seats[i]], placeInRow[Rows[r].Seats[i]]) = (r, i);
        for (int i = 0; i < ready.Length; i++) ready[i] = new Matrix4x4[count];
    }

    void Start()
    {
        Tune.Slider("Rooms/Chair room/Fine within (m)", () => NearTo, v => NearTo = v, 0f, 20f);
        Tune.Slider("Rooms/Chair room/Middle within (m)", () => MiddleTo, v => MiddleTo = v, 0f, 20f);
        Tune.Slider("Rooms/Chair room/Shadow within (m)", () => ShadowTo, v => ShadowTo = v, 0f, 20f);
        for (int i = 0; i < turns.Length; i++) turns[i] = Wanted(i);
    }

    // Turned around a place in the room. It stays as it is until it stands again.
    public void Lean(int seat, Vector3 foot, Quaternion turn, Vector3 up)
    {
        areLeaning[seat] = turn != Quaternion.identity;
        leans[seat] = Matrix4x4.TRS(foot + up, turn, Vector3.one) * Matrix4x4.Translate(-foot);
    }

    float Wanted(int seat)
    {
        Vector3 way = Target - At[seat];
        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + Off[seat] + (AreAway || PlaceNow(seat) == Odd ? 180f : 0f);
    }

    // Rows move up, so a chair is not always where it began.
    int PlaceNow(int seat)
    {
        int row = rowOf[seat];
        return row < 0 ? seat : Rows[row].Seats[(placeInRow[seat] + shownMoves[row]) % Rows[row].Seats.Length];
    }

    // At once and everywhere, for in the dark.
    public void TurnAll()
    {
        for (int i = 0; i < turns.Length; i++) if (!areLeaning[i]) turns[i] = Wanted(i);
    }

    // True when one of them turned.
    public bool Turn(Transform eye)
    {
        Vector3 from = Room.transform.InverseTransformPoint(eye.position), ahead = Room.transform.InverseTransformDirection(eye.forward);
        float least = Mathf.Cos(HalfView * Mathf.Deg2Rad);
        bool hasTurned = false;
        for (int i = 0; i < turns.Length; i++)
        {
            if (areLeaning[i]) continue;
            Vector3 way = At[i] + Vector3.up * 0.5f - from;
            if (Vector3.Dot(way, ahead) > least * way.magnitude) continue;
            float wanted = Wanted(i);
            if (Mathf.Abs(Mathf.DeltaAngle(turns[i], wanted)) < TurnsTo) continue;
            turns[i] = wanted;
            hasTurned = true;
        }
        return hasTurned;
    }

    // Every chair of the row slides to the next place; the last one is at the beginning again when you look.
    public void Move(int[] moves, bool atOnce)
    {
        for (int r = 0; r < shownMoves.Length && r < moves.Length; r++)
        {
            if (shownMoves[r] == moves[r]) continue;
            shownMoves[r] = moves[r];
            moving[r] = atOnce ? 0f : 1f;
        }
    }

    Vector3 PlaceOf(int seat)
    {
        int row = rowOf[seat];
        if (row < 0) return At[seat];
        int[] seats = Rows[row].Seats;
        int at = (placeInRow[seat] + shownMoves[row]) % seats.Length;
        Vector3 place = At[seats[at]];
        return moving[row] <= 0f || at == 0 ? place : Vector3.Lerp(place, At[seats[at - 1]], Mathf.SmoothStep(0f, 1f, moving[row]));
    }

    void LateUpdate() => Draw();

    public void Draw()
    {
        if (!Room.IsShown || Camera.main == null) return;
        for (int r = 0; r < moving.Length; r++) moving[r] = Mathf.Max(0f, moving[r] - Time.deltaTime / MoveTime);
        Matrix4x4 room = Room.transform.localToWorldMatrix;
        Vector3 eye = Room.transform.InverseTransformPoint(Camera.main.transform.position);
        var look = new RenderParams(Clay) { receiveShadows = true, rendererShaderUserValue = Number, worldBounds = new Bounds(Room.transform.TransformPoint(Room.Bounds.center), Vector3.one * Room.Bounds.size.magnitude) };
        foreach (Kind kind in Kinds)
        {
            Array.Clear(counts, 0, counts.Length);
            foreach (int seat in kind.Seats)
            {
                Vector3 place = PlaceOf(seat);
                Quaternion turn = Quaternion.Euler(0f, turns[seat], 0f);
                Matrix4x4 at = room * leans[seat] * Matrix4x4.TRS(place + turn * Above[seat] + Vector3.up * Lift[seat], turn, Vector3.one * Size[seat]);
                float far = (place + Above[seat] - eye).sqrMagnitude;
                int level = far < NearTo * NearTo ? 0 : far < MiddleTo * MiddleTo ? 1 : 2;
                ready[level][counts[level]++] = at;
                if (far < ShadowTo * ShadowTo) ready[Levels][counts[Levels]++] = at;
            }
            for (int level = 0; level <= Levels; level++)
            {
                if (counts[level] == 0) continue;
                bool isShadow = level == Levels;
                look.shadowCastingMode = isShadow ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.Off;
                look.forceMeshLod = Mathf.Min(isShadow ? 2 : level, kind.Mesh.lodCount - 1);
                Graphics.RenderMeshInstanced(look, kind.Mesh, 0, ready[level], counts[level]);
            }
        }
    }
}
