using UnityEngine;

// The feet of a vampire on the floor of the crypt: one stands where it came down until the other has.
public class VampireFeet
{
    const float Stands = 0.44f, Apart = 0.095f, Lift = 0.13f, Settles = 0.24f, TooFar = 0.12f, Quiet = 0.25f;

    public readonly Vector3[] At = new Vector3[2];
    public readonly Quaternion[] Turns = { Quaternion.identity, Quaternion.identity };
    // How far each is on its way, 1 on the floor, and which one has just come down.
    public readonly float[] Through = { 1f, 1f };
    public int Landed { get; private set; }

    readonly Vector3[] from = new Vector3[2];
    readonly Quaternion[] was = new Quaternion[2];
    readonly bool[] isUp = new bool[2];
    float round, stood;
    int settles = -1;

    static float Side(int k) => k == 0 ? -1f : 1f;

    public void Place(Vector3 at, float turn)
    {
        (round, stood, settles) = (0f, 1f, -1);
        for (int k = 0; k < 2; k++) (At[k], Turns[k], Through[k], isUp[k]) = (at + Quaternion.Euler(0f, turn, 0f) * new Vector3(Side(k) * Apart, 0f, 0f), Quaternion.Euler(0f, turn, 0f), 1f, false);
    }

    // Long: metres of a whole round.
    public void Step(Vector3 at, float turn, Vector3 moved, float longs, float delta)
    {
        Landed = -1;
        Quaternion facing = Quaternion.Euler(0f, turn, 0f);
        float far = moved.magnitude;
        stood = far > 0.2f * delta ? 0f : stood + delta;
        if (stood < Quiet)
        {
            settles = -1;
            round += far / longs;
            for (int k = 0; k < 2; k++)
            {
                float part = (round + 0.5f * k) % 1f;
                bool flies = part >= Stands;
                if (flies && !isUp[k]) (from[k], was[k]) = (At[k], Turns[k]);
                if (!flies && isUp[k]) Landed = k;
                isUp[k] = flies;
                if (!flies)
                {
                    Through[k] = 1f;
                    continue;
                }
                float through = Through[k] = (part - Stands) / (1f - Stands);
                Vector3 to = at + facing * new Vector3(Side(k) * Apart, 0f, 0f) + (far > 0f ? moved / far : Vector3.zero) * (longs * Stands * 0.5f);
                At[k] = Vector3.Lerp(from[k], to, Mathf.SmoothStep(0f, 1f, through)) + Vector3.up * (Lift * Mathf.Sin(through * Mathf.PI));
                Turns[k] = Quaternion.Slerp(was[k], facing, through);
            }
            return;
        }
        // He stands: one foot after the other comes below him.
        for (int k = 0; k < 2; k++)
        {
            Vector3 home = at + facing * new Vector3(Side(k) * Apart, 0f, k == 0 ? 0.05f : -0.05f);
            if (settles < 0 && ((At[k] - home).magnitude > TooFar || Quaternion.Angle(Turns[k], facing) > 30f || isUp[k])) (settles, from[k], was[k], Through[k], isUp[k]) = (k, At[k], Turns[k], 0f, false);
            if (settles != k) continue;
            float through = Through[k] = Mathf.Min(1f, Through[k] + delta / Settles);
            At[k] = Vector3.Lerp(from[k], home, Mathf.SmoothStep(0f, 1f, through)) + Vector3.up * (0.05f * Mathf.Sin(through * Mathf.PI));
            Turns[k] = Quaternion.Slerp(was[k], facing, through);
            if (through >= 1f) (settles, Landed) = (-1, k);
        }
    }
}

// How a guest of the crypt moves: up like a board, over the edge, and then after you on his toes with a head that stays still while the rest of him runs.
public static class VampirePoses
{
    public const float Stride = 1.55f, SlowStride = 0.86f;
    const float Sole = 0.075f, Toes = 0.17f, Heel = 0.06f, Stand = 0.9f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Side(int k) => k == 0 ? -1f : 1f;
    static float In(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    static float Stays(float t, float a, float b, float c, float d) => In(t, a, b) * (1f - In(t, c, d));

    // From -1 to 1: stays where it is, and then is somewhere else at once.
    static float Jerk(float t, float often, float seed)
    {
        float at = t * often + 0.3f * Mathf.Sin(t * 1.7f + seed), whole = Mathf.Floor(at);
        float Some(float i) { float x = Mathf.Sin(i * 12.99f + seed * 78.2f) * 43758.55f; return (x - Mathf.Floor(x)) * 2f - 1f; }
        return Mathf.Lerp(Some(whole - 1f), Some(whole), In(at - whole, 0f, 0.25f));
    }

    static float Track(float t, (float at, float v)[] keys)
    {
        for (int i = 1; i < keys.Length; i++) if (t < keys[i].at) return Mathf.Lerp(keys[i - 1].v, keys[i].v, In(t, keys[i - 1].at, keys[i].at));
        return keys[keys.Length - 1].v;
    }

    static Vector3 Track(float t, (float at, Vector3 v)[] keys)
    {
        for (int i = 1; i < keys.Length; i++) if (t < keys[i].at) return Vector3.Lerp(keys[i - 1].v, keys[i].v, In(t, keys[i - 1].at, keys[i].at));
        return keys[keys.Length - 1].v;
    }

    static Quaternion Hand(int k, Vector3 fingers, Vector3 palm)
    {
        Vector3 up = -fingers.normalized, right = Vector3.ProjectOnPlane(palm * -Side(k), up).normalized;
        return Quaternion.LookRotation(Vector3.Cross(right, up), up);
    }

    static void Arm(VampirePose now, int k, Vector3 wrist, Vector3 fingers, Vector3 palm, Vector3 elbow, float curl) => (now.Wrists[k], now.Hands[k], now.Elbows[k], now.Curl[k]) = (wrist, Hand(k, fingers, palm), elbow, curl);

    // As high as an ankle has to be so that neither toes nor heel go into the floor. Pitch above 0 is toes down.
    static float OffFloor(float pitch)
    {
        float turn = pitch * Mathf.Deg2Rad;
        return Sole * Mathf.Cos(turn) + Mathf.Max(Toes * Mathf.Sin(turn), -Heel * Mathf.Sin(turn), 0f);
    }

    static Quaternion LookAt(Vector3 from, Vector3 to, float pitch, float yaw, float roll) => Quaternion.LookRotation(to - from) * Quaternion.Euler(pitch, yaw, roll);

    // ---- In and out of the coffin. X is towards the side where he gets out.

    static readonly (float, Vector3)[] HipsOut = { (0f, V(0f, 0.85f, 0.98f)), (0.55f, V(0f, 0.86f, 0.98f)), (1.35f, V(0f, 0.86f, 0.98f)), (1.7f, V(0.12f, 1.04f, 0.97f)), (2.05f, V(0.46f, 1f, 0.97f)), (2.42f, V(0.83f, 0.46f, 0.98f)), (2.6f, V(0.84f, 0.43f, 0.98f)), (3.2f, V(0.86f, Stand, 0.98f)) },
        // The leg at the foot end goes first.
        First = { (0f, V(-0.09f, 0.84f, 1.87f)), (1.25f, V(-0.09f, 0.84f, 1.87f)), (1.55f, V(0.3f, 1.12f, 1.3f)), (1.75f, V(0.56f, 0.98f, 1.2f)), (2.1f, V(0.84f, Sole, 1.1f)) },
        Second = { (0f, V(0.09f, 0.84f, 1.85f)), (1.45f, V(0.09f, 0.84f, 1.85f)), (1.8f, V(0.16f, 1.1f, 1.12f)), (2.08f, V(0.56f, 1.02f, 0.88f)), (2.4f, V(0.86f, Sole, 0.86f)) };
    static readonly (float, float)[] Pitches = { (0f, -90f), (0.3f, -52f), (0.55f, 5f), (0.7f, -3f), (1.35f, -2f), (1.7f, 34f), (2.05f, 30f), (2.42f, 58f), (2.62f, 64f), (3.2f, 9f) }, Yaws = { (0f, 0f), (1.3f, 0f), (1.7f, 55f), (2.1f, 90f) },
        Stoops = { (0f, 0f), (0.3f, 16f), (0.7f, 4f), (1.35f, 6f), (1.75f, 24f), (2.45f, 34f), (2.8f, 40f), (3.3f, 14f) },
        // His eyes find you when he sits, and lose you while he climbs. The head comes up last.
        Finds = { (0f, 0f), (0.45f, 0f), (0.62f, 1f), (1.4f, 1f), (1.8f, 0.6f), (2.3f, 0f), (2.85f, 0f), (3.15f, 1f) }, Mouths = { (0f, 6f), (0.7f, 4f), (0.95f, 44f), (1.3f, 38f), (1.7f, 12f), (2.9f, 10f), (3.25f, 30f) };

    // T from 0, asleep, to VampireRules.ClimbsFor, on his feet beside the bed. Sees: the eyes of whom he looks at.
    public static void Climb(VampirePose now, in VampireBed bed, float t, Vector3 sees)
    {
        float aside = bed.Aside;
        Vector3 at = bed.At;
        Quaternion way = bed.Way;
        Vector3 B(Vector3 p) => at + way * V(p.x * aside, p.y, p.z);
        Vector3 D(float x, float y, float z) => way * V(x * aside, y, z);
        now.Hips = B(Track(t, HipsOut));
        now.Turn = way * Quaternion.Euler(0f, Track(t, Yaws) * aside, 0f) * Quaternion.Euler(Track(t, Pitches), 0f, 0f);
        now.Chest = Quaternion.Euler(Track(t, Stoops), 0f, 0f);
        Quaternion chest = now.Turn * now.Chest;
        Vector3 head = now.Hips + now.Turn * V(0f, 0.13f, 0f) + chest * V(0f, 0.55f, 0.03f);
        now.Head = Quaternion.Slerp(chest * Quaternion.Euler(12f * In(t, 1.8f, 2.4f), 0f, 0f), LookAt(head, sees, 0f, 0f, aside * 24f * Stays(t, 0.8f, 0.9f, 1.4f, 1.7f) - aside * 30f * In(t, 3f, 3.15f)), Track(t, Finds));
        (now.Eyes, now.Jaw, now.Bites) = (sees, Track(t, Mouths), 0f);

        // Which leg lies at the foot end when he has turned: seen from him that is the right one when he goes out to his left.
        int first = aside < 0f ? 1 : 0;
        for (int k = 0; k < 2; k++)
        {
            bool goesFirst = k == first;
            Vector3 ankle = Track(t, goesFirst ? First : Second);
            float stands = goesFirst ? In(t, 1.75f, 2.1f) : In(t, 2.08f, 2.4f), begins = goesFirst ? 1.25f : 1.45f, pulls = Stays(t, begins, begins + 0.3f, begins + 0.5f, begins + 0.85f);
            now.Ankles[k] = B(ankle);
            // Toes up in bed, then down to the floor, and in the end on his feet.
            Quaternion lies = way * Quaternion.Euler(-78f, 0f, 0f), hangs = way * Quaternion.Euler(0f, 90f * aside, 0f) * Quaternion.Euler(38f * pulls, 0f, 0f);
            now.Feet[k] = Quaternion.Slerp(lies, hangs, In(t, begins, begins + 0.35f));
            now.Knees[k] = Vector3.Slerp(D(goesFirst ? 0.3f : -0.1f, 1f, 0.2f), D(1f, 0.35f, goesFirst ? 0.35f : -0.35f), In(t, begins, begins + 0.5f) * 0.6f + 0.4f * stands);
        }

        for (int k = 0; k < 2; k++)
        {
            bool atFoot = k == first;
            float end = atFoot ? 1f : -1f;
            // His left hand lies on the cord, the other one below the blanket.
            Vector3 lies = k == 0 ? at + way * V(-0.125f, 0.985f, 1.05f) : at + way * V(0.17f, 0.9f, 1.1f);
            Vector3 sits = k == 0 ? lies : at + way * V(0.3f, 0.92f, 1.06f);
            Vector3 rim = B(V(0.4f, 0.9f, 0.96f + end * 0.3f)), floor = B(V(1.18f, 0.08f, 0.98f + end * 0.27f)), hangs = B(V(1.02f, 0.86f, 0.98f + end * 0.33f));
            float grabs = In(t, atFoot ? 1.28f : 1.4f, atFoot ? 1.5f : 1.62f), lets = In(t, atFoot ? 2.12f : 2.22f, 2.46f), rises = In(t, 2.66f, 3.2f);
            now.Wrists[k] = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(lies, sits, In(t, 0.3f, 0.6f)), rim, grabs), floor, lets), hangs, rises) + Vector3.up * (0.16f * Mathf.Sin(grabs * Mathf.PI));
            Quaternion bed0 = Hand(k, D(0.1f, -0.2f, 1f), Vector3.down), over = Hand(k, D(0.55f, -0.85f, 0f), D(-0.8f, -0.6f, 0f)), flat = Hand(k, D(1f, -0.1f, end * 0.3f), Vector3.down), hang = Hand(k, D(0.5f, -1f, 0f), D(-0.4f, 0f, -end));
            now.Hands[k] = Quaternion.Slerp(Quaternion.Slerp(Quaternion.Slerp(bed0, over, grabs), flat, lets), hang, rises);
            now.Elbows[k] = Vector3.Slerp(D(k == 0 ? -aside : aside, 0.2f, -0.6f), D(-0.4f, 0.5f, end), grabs);
            now.Curl[k] = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.55f, 0.62f, grabs), 0.04f, lets), 0.3f, rises);
        }
    }

    // He sits, and smells who is there: three quick breaths in, and the head somewhere else.
    public static void Sniff(VampirePose now, in VampireBed bed, float t, Vector3 sees)
    {
        Climb(now, bed, Mathf.Min(t, VampireRules.SitsUp), sees);
        float smells = In(t, 0.7f, 1.1f), breath = Breath(t), aside = 58f * Jerk(t, 0.85f, 1f + bed.At.x), up = 12f + 10f * Jerk(t, 0.85f, 4f);
        now.Chest *= Quaternion.Euler((-5f * breath - 3f) * smells, 0.25f * aside * smells, 0f);
        now.Head = Quaternion.Slerp(now.Head, bed.Way * Quaternion.Euler(-up - 6f * breath, aside, 14f * Jerk(t, 0.85f, 7f)), smells);
        now.Eyes = Vector3.Lerp(now.Eyes, now.Hips + now.Head * V(0f, 0.5f, 3f), smells);
        now.Jaw = Mathf.Lerp(now.Jaw, 7f + 6f * breath, smells);
    }

    // Three in a row and a pause.
    static float Breath(float t)
    {
        float at = Mathf.Repeat(t, 1.5f);
        return at > 0.85f ? 0f : Mathf.Abs(Mathf.Sin(at / 0.85f * 3f * Mathf.PI));
    }

    // ---- On his feet

    static void Stands(VampirePose now, VampireFeet feet, float turn, float tiptoe)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        for (int k = 0; k < 2; k++)
        {
            float through = feet.Through[k], flies = Mathf.Sin(through * Mathf.PI), pitch = tiptoe + (through < 1f ? 34f * Stays(through, 0f, 0.2f, 0.3f, 0.7f) - 12f * Stays(through, 0.6f, 0.85f, 0.9f, 1f) : 0f);
            now.Ankles[k] = feet.At[k] + Vector3.up * OffFloor(pitch);
            now.Feet[k] = feet.Turns[k] * Quaternion.Euler(pitch, Side(k) * 7f, 0f);
            now.Knees[k] = way * V(Side(k) * 0.16f, 0.1f * flies, 1f);
        }
    }

    // Low and forward, one arm out to you and the other one folded up. The head stays level and keeps its eyes on you: only its tilt changes, with a jerk.
    public static void Hunt(VampirePose now, VampireFeet feet, Vector3 at, float turn, float t, float speed, Vector3 sees)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        float near = 1f - Mathf.InverseLerp(1f, 2.6f, Vector3.ProjectOnPlane(sees - at, Vector3.up).magnitude), runs = Mathf.InverseLerp(0.4f, 3f, speed), beat = (feet.Through[0] < 1f ? 1f : -1f) * Mathf.Sin(Mathf.Min(feet.Through[0], feet.Through[1]) * Mathf.PI);
        Stands(now, feet, turn, 16f * runs);
        now.Hips = at + way * V(0.02f * beat, Stand - 0.05f * runs + 0.025f * Mathf.Abs(beat), 0f);
        now.Turn = way * Quaternion.Euler(9f + 13f * runs + 6f * near, -9f * beat * runs, 3f * beat);
        now.Chest = Quaternion.Euler(16f + 8f * near, 13f * beat * runs, -4f * beat);
        Vector3 head = now.Hips + way * V(0f, 0.6f, 0.26f);
        now.Head = LookAt(head, sees, 0f, 0f, 24f * Jerk(t, 1.5f, 3f));
        (now.Eyes, now.Jaw, now.Bites) = (sees, 13f + 16f * near + 5f * Mathf.Abs(Jerk(t, 4f, 5f)), 0f);
        Vector3 to = Vector3.ProjectOnPlane(sees - at, Vector3.up).normalized;
        for (int k = 0; k < 2; k++)
        {
            float out1 = k == 1 ? 1f : near, sway = 0.05f * beat * Side(k);
            Vector3 folded = at + way * V(Side(k) * 0.17f, 1.13f + 0.02f * Jerk(t, 5f, 8f + k), 0.42f + sway), reaches = at + V(0f, 1.32f - 0.05f * k, 0f) + way * V(Side(k) * 0.16f, 0f, 0f) + to * (0.72f + sway);
            Vector3 fingers = Vector3.Slerp(way * V(-Side(k) * 0.15f, -0.55f, 1f), way * V(0f, 0.12f, 1f), out1);
            Arm(now, k, Vector3.Lerp(folded, reaches, out1), fingers, way * V(-Side(k) * 0.5f, -1f, 0f), way * V(Side(k), -0.5f, -0.4f), Mathf.Lerp(0.5f, 0.2f + 0.1f * Jerk(t, 6f, 2f + k), out1));
        }
    }

    // Straight up, with small steps, as if nothing happened. Hands before the chest.
    public static void Go(VampirePose now, VampireFeet feet, Vector3 at, float turn, float t, float speed, bool isWet)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        float beat = (feet.Through[0] < 1f ? 1f : -1f) * Mathf.Sin(Mathf.Min(feet.Through[0], feet.Through[1]) * Mathf.PI), hurries = Mathf.InverseLerp(1.6f, 3f, speed);
        Stands(now, feet, turn, 5f + 12f * hurries);
        now.Hips = at + way * V(0.025f * beat, Stand + 0.01f * Mathf.Abs(beat), 0f);
        now.Turn = way * Quaternion.Euler(2f + 22f * hurries, 0f, 2.5f * beat);
        now.Chest = Quaternion.Euler(7f + 20f * hurries, 0f, -2f * beat);
        // After a meal the head hangs back a little.
        now.Head = way * Quaternion.Euler(isWet ? -9f : 10f, 18f * Jerk(t, 0.6f, 5f), 9f + 5f * beat);
        (now.Eyes, now.Jaw, now.Bites) = (at + way * V(0f, 1.4f, 4f), isWet ? 9f : 3f, 0f);
        for (int k = 0; k < 2; k++) Arm(now, k, at + way * V(Side(k) * 0.07f, 1.2f + 0.05f * k, 0.27f + 0.03f * k), way * V(-Side(k) * 0.75f, 0.45f, 0.15f), way * V(0f, 0.1f, -1f), way * V(Side(k), -0.7f, 0.1f), 0.35f);
    }

    // Bent over to a place where somebody is, and he knows it. Place: where he smells.
    public static void Seek(VampirePose now, VampireFeet feet, Vector3 at, float turn, float t, Vector3 place)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        float breath = Breath(t), over = In(t, 0f, 0.5f), moves = Jerk(t, 0.9f, 2f);
        Stands(now, feet, turn, 0f);
        now.Hips = at + way * V(0.05f * moves, Stand - 0.07f * over, -0.05f);
        now.Turn = way * Quaternion.Euler(16f + 12f * over, 8f * moves, 0f);
        now.Chest = Quaternion.Euler(16f - 5f * breath, 12f * moves, 0f);
        now.Head = way * Quaternion.Euler(-4f - 7f * breath + 12f * Jerk(t, 0.9f, 6f), 32f * moves, 22f * Jerk(t, 0.9f, 9f));
        (now.Eyes, now.Jaw, now.Bites) = (place, 8f + 7f * breath, 0f);
        // The nails go over the wood.
        for (int k = 0; k < 2; k++)
        {
            float slides = Mathf.Repeat(t * 0.55f + 0.5f * k, 1f);
            Arm(now, k, at + way * V(Side(k) * 0.24f, 1.5f - 0.34f * In(slides, 0.15f, 1f), 0.6f - 0.1f * Stays(slides, 0f, 0.05f, 0.1f, 0.2f)), way * V(-Side(k) * 0.1f, 1f, 0.5f), way * V(0f, -0.2f, 1f), way * V(Side(k), -0.6f, -0.2f), 0.32f);
        }
    }

    // Light in his face: both arms before it, the head away from it, and back.
    public static void Cower(VampirePose now, VampireFeet feet, Vector3 at, float turn, float t, Vector3 sees)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        float hurts = In(t, 0f, 0.14f), shakes = 0.012f * Mathf.Sin(t * 47f) * hurts;
        Stands(now, feet, turn, 0f);
        now.Hips = at + way * V(shakes, Stand - 0.14f * hurts, -0.06f * hurts);
        now.Turn = way * Quaternion.Euler(-10f * hurts, 14f * hurts, 0f);
        now.Chest = Quaternion.Euler(24f * hurts, 16f * hurts, 0f);
        now.Head = way * Quaternion.Euler(24f * hurts, 56f * hurts, 16f + 8f * Jerk(t, 5f, 1f));
        (now.Eyes, now.Jaw, now.Bites) = (sees, 40f - 12f * Mathf.Abs(Jerk(t, 5f, 3f)), 0f);
        for (int k = 0; k < 2; k++) Arm(now, k, at + way * V(-Side(k) * 0.07f + shakes, 1.46f - 0.1f * k, 0.4f + 0.05f * k), way * V(-Side(k) * 0.65f, 0.75f, 0.1f), way * V(0f, 0.1f, 1f), way * V(Side(k), -0.4f, 0.4f), 0.12f);
    }

    // Out of his run at a throat, hangs on to it, and throws his head back. Neck: where he bites. At: between his feet.
    public static void Bite(VampirePose now, VampireFeet feet, Vector3 at, float turn, float t, Vector3 neck)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        float comes = In(t, 0.05f, VampireRules.BiteHits), drinks = Stays(t, 0.24f, 0.34f, 1.05f, 1.2f), lets = In(t, 1.08f, 1.3f), gulps = Mathf.Sin((t - VampireRules.BiteHits) * 13f) * drinks, tears = Stays(t, 0.3f, 0.34f, 0.5f, 0.6f) * Mathf.Sin(t * 44f);
        Stands(now, feet, turn, 14f * comes * (1f - lets));
        now.Hips = at + way * V(0f, Stand - 0.04f, 0f);
        now.Turn = way * Quaternion.Euler(16f + 4f * gulps - 14f * lets, 7f * tears, 0f);
        now.Chest = Quaternion.Euler(20f + 5f * gulps - 34f * lets, 9f * tears, 0f);
        // The mouth goes open on the way, and the head tilts to fit below a chin.
        now.Head = way * Quaternion.Euler(Mathf.Lerp(-6f, 14f, comes) + 6f * gulps - 62f * lets, 26f * comes * (1f - lets) + 10f * tears, 42f * comes * (1f - lets));
        now.Jaw = Mathf.Lerp(Mathf.Lerp(24f, 56f, In(t, 0f, 0.2f)), 20f + 7f * gulps, In(t, 0.28f, 0.33f)) + 26f * lets;
        (now.Eyes, now.Mouth, now.Bites) = (neck + way * V(0f, 0.05f, 0.4f), neck, comes * (1f - lets));
        for (int k = 0; k < 2; k++)
        {
            Vector3 shoulder = neck + way * V(Side(k) * 0.19f, -0.08f, 0.02f), off = at + way * V(Side(k) * 0.4f, 1.12f, 0.22f);
            Arm(now, k, Vector3.Lerp(shoulder, off, lets), Vector3.Slerp(way * V(Side(k) * 0.1f, -0.3f, 1f), way * V(Side(k) * 0.7f, -0.7f, 0.4f), lets), way * V(-Side(k) * 0.6f, -0.8f, 0f), way * V(Side(k), -0.1f, -0.3f), Mathf.Lerp(0.05f, 0.62f, In(t, 0.2f, 0.32f)) * (1f - 0.4f * lets));
        }
    }
}
