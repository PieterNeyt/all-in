using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The heads of three friends are blown up, come loose and float on a string, while the bodies just go on. One of them bursts.
public class BalloonAct : TripAct
{
    // Every moment below is in seconds of a piece of this length.
    public const float Long = 11f;
    // Of the first head; the others are a little later. Blown up in so many breaths.
    const float Blows = 0.5f, Loose = 3.4f, Strains = 6.7f, Bursts = 7.7f, Home = 9.9f, Later = 0.55f;
    const int Many = 3, Breaths = 5, Links = 18, Tinies = 14, Kinds = 4;
    // In the head itself: the end of the neck of a balloon, and the top.
    const float Nozzle = -0.123f, Top = 0.355f;
    const float Walks = 0.08f, TinyTall = 0.23f;
    // How far a body and a full balloon stay from your eyes, and how fast a balloon goes where you look.
    const float Body = 1.2f, Full = 2.35f, Furthest = 3.6f, Drifts = 1.7f, Falls = 7.5f;
    // In degrees beside where you look: whose body is further than the edge hangs here.
    const float Edge = 40f;
    static readonly float[] Sides = { 7f, 24f, 41f };

    class Victim
    {
        public TripDouble Friend;
        public Balloon Rubber;
        public Transform Head;
        public MeshRenderer Seen;
        public Vector3 From, Way;
        public float Speed, Late, Rope;
        // Beside straight above the body.
        public Vector3 Drift;
        public bool WillBurst;
        // Where it was and which way was down in it at the moment it burst.
        public Vector3 Down;
        public float Floor;
    }

    readonly List<Victim> victims = new List<Victim>();
    readonly Matrix4x4[] cords = new Matrix4x4[Many * Links], knots = new Matrix4x4[Many * 2];
    readonly Matrix4x4[][] tinies = { new Matrix4x4[Tinies], new Matrix4x4[Tinies], new Matrix4x4[Tinies], new Matrix4x4[Tinies] };
    // Of everybody, by number of the Speaker. They stay for the next trip.
    readonly Balloon[] rubbers = new Balloon[Crew.Most];
    readonly Landing[] landings = new Landing[Kinds * Tinies];
    Light lamp;
    Vector3 burst;
    float ceiling, before;
    bool hasBurst;

    // Where one of the tiny people comes down, and where what he runs over ends.
    struct Landing
    {
        public Vector3 Side, Way;
        public float Up, Floor, Edge, Below;
    }

    // Everything that takes long. Shows nothing.
    public override void Prepare()
    {
        if (rubbers[0] != null) return;
        for (int i = 0; i < rubbers.Length; i++)
        {
            rubbers[i] = new Balloon((Speaker)i);
            rubbers[i].Show(0.5f, 0f);
            new TripDouble((Speaker)i).Gone();
        }
        _ = TripThings.Now;
    }

    public override void Begin(Tripping trip)
    {
        Prepare();
        victims.Clear();
        (before, hasBurst) = (0f, false);
        Transform eye = trip.View.transform;
        float[] fars = { 2.4f, 3.1f, 3.5f };
        var places = new List<Vector3>();
        List<TripDouble> cast = TripCast.Choose(trip, Many);
        for (int i = 0; i < Many; i++)
        {
            Vector3 from = cast[i].Real != null ? TripPlace.From(eye, cast[i].Root.transform.position, Full) : TripPlace.Stand(trip, i == 0 ? 0f : i == 1 ? -24f : 24f, fars[i], Furthest, places), way = Quaternion.Euler(0f, i == 0 ? 165f : -160f * Mathf.Sign(Vector3.Dot(eye.right, from - eye.position)), 0f) * TripPlace.Flat(eye.forward);
            var victim = new Victim { Friend = cast[i], Rubber = rubbers[(int)cast[i].Who], From = from, Way = way, Late = i * Later, WillBurst = i == 0, Rope = 2.6f };
            victim.Speed = i == 0 ? 0.06f : Mathf.Min(Walks, Mathf.Max(0f, TripPlace.Free(from + Vector3.up, way, 3f) - 0.6f) / Long);
            // Only the second one goes up to the ceiling: the others stay where you see them.
            if (i != 1) victim.Rope = Mathf.Clamp(eye.position.y + (i == 0 ? 0.1f : 0.6f) - from.y - cast[i].Head.position.y + cast[i].Root.transform.position.y - 0.25f, 0.12f, 1.3f);
            victim.Head = new GameObject("Trip balloon").transform;
            victim.Head.SetParent(transform, false);
            victim.Head.gameObject.AddComponent<MeshFilter>().sharedMesh = victim.Rubber.Mesh;
            victim.Seen = victim.Head.gameObject.AddComponent<MeshRenderer>();
            victim.Seen.sharedMaterial = TripSkins.Now.Clay;
            places.Add(from);
            victims.Add(victim);
        }
        lamp = TripCast.Lamp(transform, new Color(1f, 0.62f, 0.5f), 7f);
        ceiling = eye.position.y + TripPlace.Free(eye.position, Vector3.up, 3f);
    }

    // Five breaths, each a push and a little back.
    static float Blown(float t)
    {
        float breath = Mathf.Clamp((t - Blows) / (Loose - Blows - 0.45f) * Breaths, 0f, Breaths), n = Mathf.Min(Mathf.Floor(breath), Breaths - 1), f = breath - n;
        return (n + 1f - Mathf.Exp(-6f * f) * Mathf.Cos(6f * f) * (1f - f)) / Breaths;
    }

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Long / length, calm = trip.IsCalm ? 0.3f : 1f;
        Transform eye = trip.View.transform;
        trip.Look.Color = Mathf.Max(trip.Look.Color, 0.35f * TripCast.Ease(t, 0f, 2f) * TripCast.Ease(t, Long, Long - 1f));
        Vector3 middle = Vector3.zero;
        for (int i = 0; i < Many; i++)
        {
            Victim victim = victims[i];
            victim.Friend.Follow();
            if (victim.Friend.Real == null) victim.Friend.Walk(TripPlace.AwayFromHim(victim.From), victim.Way, victim.Speed, t);
            Transform root = victim.Friend.Root.transform;
            root.position = TripPlace.From(eye, root.position, TripCast.Ease(t, 0f, 0.8f) * Mathf.Lerp(Body, Full, Blown(t - victim.Late) * (1f - TripCast.Ease(t, Home, Long))));
            Float(victim, i, t, Mathf.Max(0f, at - before), eye, calm);
            middle += victim.Head.position / Many;
        }
        before = at;
        lamp.transform.position = Vector3.Lerp(middle, eye.position, 0.62f) + Vector3.up * 0.45f;
        lamp.intensity = 1.9f * TripCast.Ease(t, 0f, 2f) * TripCast.Ease(t, Long, Long - 1f);
        var look = new RenderParams(TripSkins.Now.Clay) { camera = trip.View, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(middle, Vector3.one * 14f) };
        Graphics.RenderMeshInstanced(look, TripSkins.Now.Cord, 0, cords);
        Graphics.RenderMeshInstanced(look, TripSkins.Now.Knot, 0, knots);
        if (t > Bursts) Rain(look, t - Bursts);
    }

    void Float(Victim victim, int i, float t, float delta, Transform eye, float calm)
    {
        TripDouble friend = victim.Friend;
        float mine = t - victim.Late, k = Blown(mine), since = mine - Loose, size = friend.Head.lossyScale.x;
        // At the end everything goes back to where it came from: reeled in, or grown again.
        float home = TripCast.Ease(t, Home, Long - 0.25f);
        bool isBurst = victim.WillBurst && t > Bursts, isBack = victim.WillBurst && t > Home;
        friend.ShowHead(k <= 0f || home >= 1f);
        victim.Seen.enabled = k > 0f && home < 1f;
        // What pulls at a neck when it lets go.
        float yank = since > 0f ? Mathf.Exp(-5f * since) * Mathf.Sin(Mathf.Min(since * 16f, 40f)) * 0.05f * calm : 0f;
        friend.Body.position += Vector3.up * Mathf.Max(0f, yank);
        Vector3 stump = friend.Head.position;
        float strain = victim.WillBurst ? Mathf.Clamp01((t - Strains) / (Bursts - Strains)) : 0f, swollen = Mathf.Min(1f, k) * (1f - home) + strain * strain * 0.5f * (isBack ? 0f : 1f);
        float big = Mathf.Lerp(1f, Balloon.Full, k * (1f - home)) * (1f + 0.3f * strain * strain * (isBack ? 0f : 1f));
        if (isBack) (swollen, big) = (0f, TripCast.Snap(t, Home, 0.8f));

        // The string: a jerk to its first length, and later it is paid out as far as the ceiling.
        float rope = (0.3f * TripCast.Snap(mine, Loose, 0.55f) + (victim.Rope - 0.3f) * TripCast.Ease(mine, Loose + 0.9f, Loose + 4.4f)) * (1f - home);
        if (isBack) rope = 0f;
        Vector3 sway = new Vector3(Mathf.Sin(t * 1.3f + i * 2f) + 0.5f * Mathf.Sin(t * 2.3f + i), 0f, Mathf.Sin(t * 1.05f + i * 4f)) * (0.13f * calm * Mathf.Clamp01(rope));
        float high = (Top - Nozzle) * big * size, most = ceiling - stump.y - high, wants = rope + 0.05f * Mathf.Sin(t * 2.1f + i * 1.7f) * Mathf.Clamp01(rope), pressed = Mathf.Clamp(wants - most, 0f, 0.22f);
        if (!isBurst) victim.Drift = Vector3.Lerp(victim.Drift, since > 0.3f ? Wanted(eye, stump, Sides[i], big * size) : Vector3.zero, 1f - Mathf.Exp(-Drifts * delta));
        Vector3 end = stump + sway + victim.Drift * (1f - home) + Vector3.up * Mathf.Min(wants, most + pressed * 0.35f);

        // It looks at you, wherever it hangs.
        Vector3 centre = end + Vector3.up * (high * 0.5f);
        float loose = Mathf.Clamp01(since / 0.3f) * (1f - TripCast.Ease(home, 0.55f, 1f)), turns = TripCast.Ease(since, 0.35f, 2.4f) * (1f - home);
        if (isBack) loose = turns = 0f;
        Vector3 towards = eye.position - centre;
        towards.y = Mathf.Clamp(towards.y, -0.75f * new Vector2(towards.x, towards.z).magnitude, 0.3f);
        Quaternion straight = friend.Head.rotation, turn = Quaternion.Slerp(straight, Quaternion.LookRotation(towards), turns) * Quaternion.Euler(sway.z * 60f, 0f, sway.x * -70f);
        // Rubber keeps its room: what it loses in height it gets in width.
        float breath = Mathf.Clamp((mine - Blows) / (Loose - Blows - 0.45f) * Breaths, 0f, Breaths), rings = k > 0f && since < 0f ? 0.07f * Mathf.Exp(-3f * Mathf.Repeat(breath, 1f)) * Mathf.Sin(Mathf.Repeat(breath, 1f) * 18f) : 0f;
        float flat = 1f + (rings + (since > 0f ? 0.2f * Mathf.Exp(-2.6f * since) * Mathf.Cos(since * 15f) : 0f)) * calm - pressed * 1.1f;
        if (strain > 0f && !isBurst) flat += 0.02f * strain * Mathf.Sin(t * 55f) * calm;
        var shape = new Vector3(1f / Mathf.Sqrt(flat), flat, 1f / Mathf.Sqrt(flat)) * (big * size);
        Vector3 free = end - turn * Vector3.Scale(shape, Vector3.up * Nozzle);
        victim.Head.SetPositionAndRotation(Vector3.Lerp(stump, free, loose), turn);
        victim.Head.localScale = shape;

        if (isBurst && !isBack)
        {
            if (!hasBurst) Land(victim.Head.position + Vector3.up * 0.2f, friend.Root.transform.position, TripPlace.Flat(eye.position - friend.Root.transform.position));
            hasBurst = true;
            victim.Down = victim.Head.InverseTransformDirection(Vector3.down);
            victim.Rubber.Burst(t - Bursts, victim.Down, (victim.Head.position.y - friend.Root.transform.position.y) / (big * size));
        }
        else
        {
            float talks = friend.Real != null ? friend.Real.Voice() : 0f, gapes = victim.WillBurst ? strain : 0.35f * TripCast.Ease(since, 2.6f, 4.5f);
            victim.Rubber.Show(swollen, Mathf.Clamp01(Mathf.Max(talks * 1.5f, gapes)) * (1f - home));
        }
        Tie(i, stump, isBurst ? Hanging(stump, t - Bursts) : end, rope, t, size, big, isBack || since < 0f, isBurst, turn);
    }

    // From above the body to where you see it: not beside you, not before your nose, and not in a wall.
    static Vector3 Wanted(Transform eye, Vector3 stump, float most, float big)
    {
        Vector3 ahead = TripPlace.Flat(eye.forward), from = Vector3.ProjectOnPlane(stump - eye.position, Vector3.up);
        float aside = Vector3.SignedAngle(ahead, from, Vector3.up), far = Mathf.Clamp(from.magnitude, Full, Furthest), wall = 0.3f * big;
        Vector3 best = default;
        float widest = 0f;
        // The next ones only when there is a wall.
        for (int i = 0; i < 5 && widest < far; i++)
        {
            float turn = (Mathf.Abs(aside) > Edge ? Mathf.Sign(aside) * most : aside) + (i + 1) / 2 * (i % 2 == 0 ? 22f : -22f);
            Vector3 way = Quaternion.Euler(0f, turn, 0f) * ahead;
            float free = Mathf.Min(far, TripPlace.Free(eye.position, way, far + wall) - wall);
            if (free > widest + 0.05f) (widest, best) = (free, way * free);
        }
        return best - from;
    }

    // The string of the one that burst comes down beside him.
    static Vector3 Hanging(Vector3 stump, float since) => stump + new Vector3(0.16f * Mathf.Min(1f, since * 2f), Mathf.Max(-0.45f, 0.6f - 3f * since * since), 0.13f * Mathf.Min(1f, since * 2f));

    void Tie(int i, Vector3 stump, Vector3 end, float rope, float t, float size, float big, bool isNone, bool isBurst, Quaternion turn)
    {
        float slack = 0.06f + 0.05f * Mathf.Sin(t * 1.1f + i);
        Vector3 bend = (stump + end) / 2f + new Vector3(Mathf.Sin(t * 0.9f + i * 3f), isBurst ? 1.5f : -0.5f, Mathf.Cos(t * 0.7f + i)) * (slack + (isBurst ? 0.08f : 0f)), before = stump;
        for (int n = 0; n < Links; n++)
        {
            float s = (n + 1f) / Links;
            Vector3 next = Vector3.Lerp(Vector3.Lerp(stump, bend, s), Vector3.Lerp(bend, end, s), s), way = next - before;
            float far = way.magnitude;
            cords[i * Links + n] = isNone || far < 1e-4f ? Matrix4x4.zero : Matrix4x4.TRS(before, Quaternion.LookRotation(way), new Vector3(1f, 1f, far));
            before = next;
        }
        knots[i * 2] = isNone ? Matrix4x4.zero : Matrix4x4.TRS(stump + Vector3.down * 0.012f, turn, Vector3.one * size * 1.15f);
        knots[i * 2 + 1] = isNone || isBurst ? Matrix4x4.zero : Matrix4x4.TRS(end - turn * Vector3.up * 0.012f, turn, Vector3.one * (size * big * 0.62f));
    }

    // Once, when it bursts: on what everybody comes down, a table or the floor.
    void Land(Vector3 from, Vector3 floor, Vector3 toYou)
    {
        burst = from;
        for (int i = 0; i < landings.Length; i++)
        {
            float around = Part(i, 0.61803f) * 2f * Mathf.PI, wide = Part(i, 0.75488f), up = 1.9f * Part(i, 0.56984f) - 0.2f, high = 0.55f * (Part(i, 0.56984f) - 0.5f);
            var side = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
            Landing here = new Landing { Side = side, Way = (side + toYou * 1.3f).normalized, Up = up, Below = floor.y, Edge = 9f };
            float fall = (up + Mathf.Sqrt(up * up + 2f * Falls * Mathf.Max(0.1f, from.y + high - floor.y))) / Falls;
            float Under(Vector3 place) => from.y - TripPlace.Free(new Vector3(place.x, from.y, place.z), Vector3.down, from.y - floor.y);
            Vector3 place = from + Spread(side, wide, fall);
            here.Floor = Under(place);
            if (here.Floor > floor.y + 0.1f)
                for (here.Edge = 0f; here.Edge < 2.4f && Under(place + here.Way * here.Edge) > here.Floor - 0.1f;) here.Edge += 0.2f;
            landings[i] = here;
        }
    }

    // Always the same number between 0 and 1 for the same one.
    static float Part(int i, float step) => Mathf.Repeat(i * step, 1f);

    static Vector3 Spread(Vector3 side, float wide, float falls) => side * (0.27f * Mathf.Sqrt(wide) + (0.35f + 1.5f * wide) * falls);

    // Where he burst it rains people. They get up and run, past your feet.
    void Rain(RenderParams look, float since)
    {
        float gone = TripCast.Ease(since, Long - Bursts, Long - Bursts - 0.35f);
        for (int kind = 0; kind < Kinds; kind++)
        {
            Mesh mesh = TripThings.Now.Tiny[kind];
            float size = TinyTall / mesh.bounds.size.y;
            for (int n = 0; n < Tinies; n++)
            {
                int i = n * Kinds + kind;
                float a = Part(i, 0.61803f), b = Part(i, 0.75488f), c = Part(i, 0.56984f);
                Landing here = landings[i];
                float top = Mathf.Max(0.1f, burst.y + 0.55f * (c - 0.5f) - here.Floor), lands = (here.Up + Mathf.Sqrt(here.Up * here.Up + 2f * Falls * top)) / Falls, falls = Mathf.Min(since, lands), runs = Mathf.Max(0f, since - lands - 0.16f), fast = 0.9f + 0.7f * c;
                Vector3 place = burst + Spread(here.Side, b, falls);
                place.y = here.Floor + Mathf.Max(0f, top + here.Up * falls - Falls / 2f * falls * falls);
                Quaternion turn;
                if (runs <= 0f) turn = Quaternion.Euler(a * 360f + falls * 420f * (b - 0.5f), a * 360f, falls * 500f * (c - 0.5f));
                else
                {
                    float beat = runs * (11f + 4f * b) + a * 9f, over = Mathf.Max(0f, runs - here.Edge / fast);
                    place += here.Way * (runs * fast) + Vector3.up * (Mathf.Abs(Mathf.Sin(beat)) * 0.022f);
                    // Over the edge without looking.
                    place.y = Mathf.Max(here.Below, place.y - Falls / 2f * over * over);
                    turn = Quaternion.LookRotation(here.Way) * Quaternion.Euler(10f, 14f * Mathf.Sin(beat), 9f * Mathf.Cos(beat));
                }
                float squash = since > lands && runs <= 0f ? 0.45f : 1f;
                tinies[kind][n] = Matrix4x4.TRS(place, turn, new Vector3(size, size * squash, size) * (gone * Mathf.Min(1f, 0.7f + since * 5f)));
            }
            Graphics.RenderMeshInstanced(look, mesh, 0, tinies[kind]);
        }
    }

    public override void End(Tripping trip)
    {
        foreach (Victim victim in victims)
        {
            victim.Friend.Gone();
            TripCast.Remove(victim.Head.gameObject);
        }
        victims.Clear();
        TripCast.Remove(lamp.gameObject);
    }

    void OnDestroy()
    {
        foreach (Balloon rubber in rubbers) rubber?.Gone();
    }
}
