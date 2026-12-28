using UnityEngine;

// What holds somebody in the iron of his chain: six turns of rope around his ankle, every one through the ring, and a knot before them. On a cross they go over his belly from plank to plank. They follow the body; a strand that gives way jumps loose and falls by itself. Everything in the places of the hook, or of the foot of the cross.
public class TiedKnot
{
    const int Strands = KnotRules.Strands, StrandRows = 25, EndRows = 9, End = Strands, Lump = End + 2, All = Lump + 2;
    const float Rope = 0.0085f, Apart = 0.0175f, Settles = 4f, Gravity = 9.8f, Step = 1f / 60f;
    // From the middle of the iron towards the knee, how thick he is there, and how wide the iron is.
    const float First = 0.034f, Ankle = 0.06f, Iron = 0.078f, IronHigh = 0.026f;
    // On a cross: where the lowest goes over him, from the hips, how far apart they are, and the height of the knot.
    const float Low = 0.03f, BeltApart = 0.044f;
    public const float Belt = Low + Strands / 2 * BeltApart;

    static readonly Color Hemp = new Color(0.2f, 0.14f, 0.075f);

    public readonly RopeMesh Mesh = Make();
    Transform space;
    bool isCross;
    readonly Vector3[][] before = new Vector3[All][];
    readonly float[] longs = new float[All];
    readonly bool[] isLoose = new bool[All];
    float fallen, owed;
    bool isFalling;

    // Before his shin or his belly, in the world: there it sounds.
    public Vector3 Knot { get; private set; }

    static RopeMesh Make()
    {
        var cords = new (int, int, Color)[All];
        for (int i = 0; i < All; i++) cords[i] = (i < End ? StrandRows : EndRows, 5, Hemp);
        return new RopeMesh(cords, new Bounds(new Vector3(0f, 1.6f, 0f), new Vector3(3.2f, 4f, 3.2f)));
    }

    public TiedKnot()
    {
        for (int i = 0; i < All; i++)
        {
            before[i] = new Vector3[Mesh.Cords[i].Path.Length];
            for (int r = 0; r < before[i].Length; r++) Mesh.Cords[i].Wide[r] = i < End ? Rope : i < Lump ? 0.007f : 0.009f;
        }
    }

    public void Tie(Hook hook)
    {
        (space, isCross) = (hook.IsCross ? hook.Top : hook.transform, hook.IsCross);
        System.Array.Clear(isLoose, 0, All);
        (isFalling, fallen, owed) = (false, 0f, 0f);
    }

    static float HighOf(int k) => First + k * Apart;
    static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));

    public static Vector3 At(in TiedBody.Effort now) => now.Ankle + TiedBody.Down(now) * new Vector3(0f, HighOf(Strands / 2), Ankle + 3f * Rope);

    public void Follow(Vector3 knot) => Knot = knot;

    // After he has his place. Stance is how he holds himself, also while he is still lifted.
    public void Show(float delta, Stance stance, Walker body, in TiedBody.Effort now, float worn, bool isFree)
    {
        if (isFree && !isFalling)
        {
            isFalling = true;
            for (int i = 0; i < All; i++) if (!isLoose[i]) Loosen(i);
        }
        if (isFalling && (fallen += delta) > Settles) return;
        if (!isFalling)
        {
            Vector3 ankle = stance.Ankles[1], shin = (TiedBody.Joint(stance.Hip(body, 1), ankle, stance.Knees[1], body.Legs[1]) - ankle).normalized;
            Quaternion lies = Quaternion.LookRotation(Vector3.ProjectOnPlane(now.Faces * Vector3.forward, shin), shin);
            for (int k = 0; k < Strands; k++)
            {
                if (isLoose[k]) continue;
                if (isCross) Cross(k, stance, body, now, worn);
                else Wind(k, ankle, lies, now, worn);
                if (k < (int)worn) Jump(k);
            }
            if (isCross) Tails(Knot, stance.Turn, now, worn);
            else Tails(ankle + lies * new Vector3(0f, HighOf(Strands / 2), Ankle + Rope), lies, now, worn);
        }
        owed = Mathf.Min(owed + delta, 0.05f);
        for (; owed >= Step; owed -= Step) for (int i = 0; i < All; i++) if (isLoose[i]) Fall(i, body);
        Mesh.Show();
    }

    Vector3 In(Vector3 world) => space.InverseTransformPoint(world);

    // Once around his ankle; in the middle it goes up through the iron and comes back. Every next one does that on another side.
    void Wind(int k, Vector3 ankle, Quaternion lies, in TiedBody.Effort now, float all)
    {
        RopeMesh.Cord cord = Mesh.Cords[k];
        float worn = Mathf.Clamp01(all - k), way = k % 2 == 0 ? 1f : -1f, slack = 0.007f * (int)all / Strands;
        Quaternion iron = TiedBody.Down(now);
        for (int r = 0; r < StrandRows; r++)
        {
            float t = r / (StrandRows - 1f), angle = (t + k / (float)Strands) * 2f * Mathf.PI, ear = Bell(t - 0.5f, 0.1f);
            float shakes = worn > 0f && worn < 1f ? 0.0015f * Mathf.Sin(now.Time * 83f) * Mathf.Sin(t * Mathf.PI * 3f) : 0f;
            var aside = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            Vector3 around = ankle + lies * (aside * (Ankle + slack) + Vector3.up * (HighOf(k) + way * Apart * (t - 0.5f) + shakes));
            // Down in the directions of whoever hangs is up: over the edge of the iron.
            cord.Path[r] = In(Vector3.Lerp(around, now.Ankle + iron * (aside * Iron + Vector3.down * IronHigh), ear));
            float near = t - 0.5f - way * 0.17f;
            cord.Wide[r] = Rope * (1f - 0.68f * worn * Bell(near, 0.09f));
            cord.Pale[r] = worn * Bell(near, 0.2f);
        }
    }

    // From behind the planks over his belly to the other side; the odd ones go up where the even ones go down.
    void Cross(int k, Stance stance, Walker body, in TiedBody.Effort now, float all)
    {
        RopeMesh.Cord cord = Mesh.Cords[k];
        float worn = Mathf.Clamp01(all - k), way = k % 2 == 0 ? 1f : -1f, tight = Mathf.Abs(now.Pull), slack = 0.012f * (int)all / Strands * (1f - tight);
        for (int r = 0; r < StrandRows; r++)
        {
            float t = r / (StrandRows - 1f), angle = (t - 0.5f) * Mathf.PI, high = Low + k * BeltApart + way * 0.03f * (t - 0.5f);
            float wide = Girth.Side(body, high) + Rope + 0.01f, ahead = TiedBody.Belly(body, high) + Rope + slack + k % 2 * Rope;
            float shakes = worn > 0f && worn < 1f ? 0.003f * tight * Mathf.Sin(now.Time * 83f) * Mathf.Sin(t * Mathf.PI * 3f) : 0f;
            Vector3 at = In(stance.Hips + stance.Turn * new Vector3(Square(Mathf.Sin(angle)) * wide, high + shakes, Square(Mathf.Cos(angle)) * ahead));
            // Both ends disappear behind the wood.
            cord.Path[r] = Vector3.Lerp(at, new Vector3(Mathf.Sign(t - 0.5f) * (wide + 0.03f), at.y, CrossBody.Front - 0.05f), Mathf.InverseLerp(0.12f, 0f, Mathf.Min(t, 1f - t)));
            float near = t - 0.5f - way * 0.12f;
            cord.Wide[r] = Rope * (1f - 0.68f * worn * Bell(near, 0.09f));
            cord.Pale[r] = worn * Bell(near, 0.2f);
        }
    }

    static float Square(float x) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 0.8f);

    // It springs apart from where it was weak.
    void Jump(int k)
    {
        Loosen(k);
        Vector3 middle = Vector3.zero;
        foreach (Vector3 at in Mesh.Cords[k].Path) middle += at / StrandRows;
        for (int r = 0; r < StrandRows; r++) before[k][r] -= ((Mesh.Cords[k].Path[r] - middle).normalized * 1.4f + new Vector3(0.3f * (k % 3 - 1), 0.5f, 0f)) * Step;
    }

    void Loosen(int i)
    {
        RopeMesh.Cord cord = Mesh.Cords[i];
        isLoose[i] = true;
        float all = 0f;
        for (int r = 0; r < cord.Path.Length; r++)
        {
            before[i][r] = cord.Path[r];
            if (r > 0) all += (cord.Path[r] - cord.Path[r - 1]).magnitude;
        }
        longs[i] = all / (cord.Path.Length - 1);
    }

    // The knot, and its two ends that hang down.
    void Tails(Vector3 knot, Quaternion lies, in TiedBody.Effort now, float worn)
    {
        float loose = worn / Strands;
        for (int k = 0; k < 2; k++)
        {
            RopeMesh.Cord lump = Mesh.Cords[Lump + k], end = Mesh.Cords[End + k];
            Quaternion over = lies * Quaternion.Euler(k * 24f - 12f, k * 20f - 10f, 35f - k * 80f);
            float size = 0.016f + 0.012f * loose, side = Stance.Side(k), sways = 0.012f * Mathf.Sin(now.Time * 2.3f + k);
            for (int r = 0; r < EndRows; r++)
            {
                float turn = r / (EndRows - 1f) * 2f * Mathf.PI;
                lump.Path[r] = In(knot + over * new Vector3(Mathf.Cos(turn) * size, Mathf.Sin(turn) * size * 0.8f, 0.004f * Mathf.Sin(turn * 2f) + 0.005f * k));
            }
            Vector3 far = knot + lies * new Vector3(side * (0.03f + 0.02f * loose) + sways, 0f, 0.03f) + Vector3.down * 0.14f, half = (knot + far) / 2f + lies * Vector3.forward * 0.03f;
            for (int r = 0; r < EndRows; r++)
            {
                float t = r / (EndRows - 1f), u = 1f - t;
                end.Path[r] = In(knot * (u * u) + half * (2f * u * t) + far * (t * t));
            }
        }
    }

    // It does not go through him, the floor or the wall.
    void Fall(int i, Walker body)
    {
        Vector3[] path = Mesh.Cords[i].Path, was = before[i];
        int last = path.Length - 1;
        for (int r = 0; r <= last; r++)
        {
            Vector3 now = path[r];
            path[r] += (now - was[r]) * 0.965f + Vector3.down * (Gravity * Step * Step);
            was[r] = now;
        }
        for (int r = 1; r < last; r++) path[r] += ((path[r - 1] + path[r + 1]) / 2f - path[r]) * 0.03f;
        for (int again = 0; again < 4; again++)
            for (int r = 0; r < last; r++)
            {
                Vector3 way = path[r + 1] - path[r];
                float far = way.magnitude;
                if (far < 1e-5f) continue;
                way *= (far - longs[i]) / far * 0.5f;
                (path[r], path[r + 1]) = (path[r] + way, path[r + 1] - way);
            }
        for (int r = 0; r <= last; r++)
        {
            Vector3 world = space.TransformPoint(path[r]), at = In(world + Girth.Out(body, world));
            if (isCross) at.z = Mathf.Max(at.z, CrossBody.Front + Rope);
            // What lies does not slide.
            if (at.y < Rope) (at.y, was[r]) = (Rope, Vector3.Lerp(was[r], new Vector3(at.x, Rope, at.z), 0.6f));
            path[r] = at;
        }
    }
}
