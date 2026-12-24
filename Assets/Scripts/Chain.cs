using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The iron chain between the two players. It pulls like a spring: whoever is heavier drags the other along, and running into the end throws you back.
// It is seen from wrist to wrist. After everything that moves an arm, or the cuffs come off.
[DefaultExecutionOrder(45)]
public class Chain : MonoBehaviour
{
    // Between the middles of the two bodies, on the plan. It pulls from a little before the end.
    public const float Length = 1.55f, Soft = 0.2f;
    // Newton per metre, newton per metre per second, and the most it pulls. Tried out with a quarter of a second between two computers.
    // Blow: metres per second apart at which feet lose their hold. More than two who walk.
    static float Stiff = 3000f, Damping = 300f, Strongest = 1500f, Blow = 4.8f;
    // Nobody walks this far past the end, so then somebody was put there. Metres per second: how fast it is wound in again, and how fast it gives way where there is no way round.
    const float PutAway = 0.6f, WindsIn = 0.8f, GivesWay = 1.6f, MostLoose = 1f;
    // Higher apart than this there is a floor between them.
    const float Storey = 1.2f;
    // Where a way round is looked for: this far beside the straight line, on both sides, at these shares of it.
    static readonly float[] Asides = { 0.35f, -0.35f, 0.75f, -0.75f, 1.1f, -1.1f, 1.5f, -1.5f, 1.9f, -1.9f }, Alongs = { 0.5f, 0.2f, 0.8f };
    const float Pitch = 0.056f, Spare = 0.12f, Wire = 0.0075f, LinkLong = 0.074f, LinkWide = 0.046f;
    const float TugPush = 150f, TugPause = 0.7f;
    // The iron around a wrist: from its middle to the band, half as high as it is, and where the first link hangs.
    const float Band = 0.038f, BandHigh = 0.018f, Eye = 0.056f, Above = 0.032f;
    // Loose until the wrists are this far apart, as a share of the chain, and no hand is pulled further away than this.
    const float Taut = 0.85f, Furthest = 0.55f;
    // Just when it begins to pull.
    const float Clinks = 0.76f;
    const float Growing = 0.5f, Gravity = 9.81f, Tick = 1f / 120f;
    const int Sweeps = 10;

    public OwnBody[] Bodies; // 2
    public Material Material; // the clay of all models
    public AudioSource Sound;

    // Tied is true, let go is false.
    public event Action<bool> Changed;
    // Who pulled.
    public event Action<Player> Tugged;
    public bool IsOn { get; private set; }

    readonly Vector3[] ends = new Vector3[2], wasEnds = new Vector3[2], towards = new Vector3[2], along = new Vector3[2], drawing = new Vector3[2];
    readonly int[] hands = new int[2];
    Vector3[] nodes, before;
    float[] floors;
    Matrix4x4[] links;
    Mesh link, cuff;
    AudioClip[] clinks;
    AudioClip clunk;
    float grown, tight, sinceClink, sinceTug = TugPause, loose;
    readonly RaycastHit[] between = new RaycastHit[8];
    bool isSeen;

    void Awake()
    {
        float length = Length - Bodies[0].Player.Physique.Waist - Bodies[1].Player.Physique.Waist + Spare;
        int count = Mathf.RoundToInt(length / Pitch);
        (nodes, before, floors, links) = (new Vector3[count + 1], new Vector3[count + 1], new float[count + 1], new Matrix4x4[count]);
        (link, cuff) = (Link(), Cuff());
        clinks = new[] { Ring(1, 2350f, 0.055f), Ring(2, 2700f, 0.05f), Ring(3, 2050f, 0.065f) };
        clunk = Ring(4, 620f, 0.11f);
    }

    // The host ties them, wherever they stand.
    public void Attach()
    {
        if (IsOn) return;
        IsOn = isSeen = true;
        foreach (OwnBody body in Bodies) (body.Player.Chain, body.Gait.Drawn[0], body.Gait.Drawn[1]) = (this, Vector3.zero, Vector3.zero);
        (grown, tight, sinceClink, loose) = (0f, 1f, 0f, 0f);
        for (int i = 0; i < 2; i++) (hands[i], towards[i]) = (Nearest(i), Vector3.zero);
        (nodes[1], nodes[nodes.Length - 2]) = (Hand(1), Hand(0));
        for (int i = 0; i < 2; i++) ends[i] = wasEnds[i] = Wrist(i, 1f);
        for (int i = 0; i < nodes.Length; i++)
        {
            float t = i / (nodes.Length - 1f);
            nodes[i] = before[i] = Vector3.Lerp(ends[0], ends[1], t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.2f;
        }
        Play(clunk, 0.7f);
        Changed?.Invoke(true);
    }

    // It falls and stays where it lies, until Clear.
    public void Release()
    {
        if (!IsOn) return;
        IsOn = false;
        foreach (OwnBody body in Bodies) body.Player.Chain = null;
        // Open cuffs fall flat.
        for (int i = 0; i < 2; i++) (along[i], towards[i]) = (Vector3.up, Bodies[i].transform.forward);
        grown = 1f;
        Play(clunk, 0.9f);
        Changed?.Invoke(false);
    }

    public void Clear()
    {
        isSeen = false;
        foreach (OwnBody body in Bodies) (body.Gait.Drawn[0], body.Gait.Drawn[1]) = (Vector3.zero, Vector3.zero);
    }

    // One of them pulls: the other makes half a step this way.
    public void Tug(Player who)
    {
        if (!IsOn || sinceTug < TugPause) return;
        sinceTug = 0f;
        Player other = Bodies[0].Player == who ? Bodies[1].Player : Bodies[0].Player;
        Vector3 way = who.transform.position - other.transform.position;
        way.y = 0f;
        // Nobody is pulled into the other.
        if (way.magnitude > 0.8f) other.Nudge(way.normalized * (TugPush / other.Physique.Mass));
        // The chain jumps up, most in the middle.
        for (int i = 1; i < nodes.Length - 1; i++) before[i] = nodes[i] + Vector3.down * Mathf.Sin(i / (nodes.Length - 1f) * Mathf.PI) * 0.03f;
        Play(clunk, 0.6f);
        Tugged?.Invoke(who);
    }

    void OnDestroy()
    {
        Destroy(link);
        Destroy(cuff);
        Destroy(clunk);
        foreach (AudioClip clink in clinks) Destroy(clink);
    }

    // What the chain adds to the speed of somebody in this moment.
    public Vector3 Pull(Player who, float delta)
    {
        Player other = Bodies[0].Player == who ? Bodies[1].Player : Bodies[0].Player;
        Ghost ghost = other.TryGetComponent(out RemoteBody far) ? far.Ghost : null;
        Vector3 here = who.transform.position, there = ghost?.Place ?? other.transform.position, way = there - here;
        way.y = 0f;
        // Only on the plan: a ladder, a stair or a floor between them costs nothing.
        float apart = way.magnitude;
        if (apart > Length + loose + PutAway) loose = apart - Length + Soft;
        float longer = apart - loose - (Length - Soft), force = 0f;
        // Longer than a frame should last it would shoot past.
        delta = Mathf.Min(delta, 0.04f);
        Vector3 mine = Vector3.zero, theirs = Vector3.zero;
        if (longer > 0f)
        {
            way /= apart;
            float rate = Vector3.Dot((ghost?.Speed ?? other.State.Speed) - who.State.Speed, way);
            // From nothing, so that nobody feels where it begins.
            float tension = longer < Soft ? longer * longer / (2f * Soft) : longer - Soft / 2f;
            force = Mathf.Clamp(tension * Stiff + rate * Damping * Mathf.Clamp01(longer / Soft), 0f, Strongest);
            if (rate > Blow) who.Stumble();
            if (Mathf.Abs(there.y - here.y) > Storey)
            {
                (mine, theirs) = (way, -way);
                // Somebody who stands below the stairs may not hold the other one on them for ever.
                loose += GivesWay * delta;
            }
            else if (Bend(who, here, there, out Vector3 myCorner, out Vector3 theirCorner)) (mine, theirs) = (Towards(here, myCorner), Towards(there, theirCorner));
            else
            {
                (mine, theirs) = (way, -way);
                loose = Mathf.Min(loose + GivesWay * delta, Mathf.Max(loose, MostLoose));
            }
        }
        ghost?.Step(Time.time, delta, theirs * (force / other.Physique.Mass * delta));
        return mine * (force / who.Physique.Mass * delta);
    }

    static Vector3 Towards(Vector3 from, Vector3 to) => new Vector3(to.x - from.x, 0f, to.z - from.z).normalized;

    // Where it goes around what stands between them: a table leg, a pillar, a corner, the leaf of a door. Near is where this one is pulled to, far the other. False: there is no way round.
    bool Bend(Player who, Vector3 here, Vector3 there, out Vector3 near, out Vector3 far)
    {
        const float Thin = 0.08f;
        float wide = who.Physique.Radius * 0.9f;
        (near, far) = (there, here);
        if (IsFree(who, here, there, wide)) return true;
        // The same side for both, also on the other computer.
        Vector3 across = Vector3.Cross(Vector3.up, Towards(Bodies[0].transform.position, Bodies[1].transform.position));
        foreach (float aside in Asides)
        {
            foreach (float along in Alongs)
            {
                near = far = Vector3.Lerp(here, there, along) + across * aside;
                if (IsFree(who, here, near, wide) && IsFree(who, near, there, Thin)) return true;
            }
            // Something broad: first sideways, then past it.
            (near, far) = (here + across * aside, there + across * aside);
            if (IsFree(who, here, near, wide) && IsFree(who, near, far, wide) && IsFree(who, far, there, Thin)) return true;
        }
        (near, far) = (there, here);
        return IsFree(who, here, there, Thin);
    }

    // From above a step to the shoulders; whoever crouches is pulled under a table.
    bool IsFree(Player who, Vector3 from, Vector3 to, float wide)
    {
        const float Step = 0.35f;
        Vector3 way = to - from, low = from + Vector3.up * (Step + wide), high = from + Vector3.up * Mathf.Max(Step + wide, Mathf.Lerp(who.Physique.Tall, who.Physique.Low, who.Crouched) - wide - 0.1f);
        int count = Physics.CapsuleCastNonAlloc(low, high, wide, way.normalized, between, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (between[i].distance > 0f && !(between[i].collider is CharacterController)) return false;
        return true;
    }

    void Start()
    {
        Tune.Slider("Chain/Stiff", () => Stiff, v => Stiff = v, 200f, 6000f);
        Tune.Slider("Chain/Damping", () => Damping, v => Damping = v, 0f, 800f);
        Tune.Slider("Chain/Strongest pull", () => Strongest, v => Strongest = v, 200f, 4000f);
        Tune.Slider("Chain/Stumble from (m/s)", () => Blow, v => Blow = v, 1f, 10f);
    }

    void LateUpdate()
    {
        if (!isSeen) return;
        loose = Mathf.MoveTowards(loose, 0f, WindsIn * Time.deltaTime);
        Swing(Time.deltaTime);
        Stretch(Time.deltaTime);
        Draw();
    }

    // The left hand of the nerd is taken by his suitcase.
    int Nearest(int i) => Bodies[i].Player.Who == Speaker.Nerd || Vector3.Dot(Bodies[1 - i].transform.position - Bodies[i].transform.position, Bodies[i].transform.right) > 0f ? 1 : 0;

    Vector3 Hand(int i) => Bodies[i].Gait.Walker.Arms[hands[i]].End.position;

    // Where the first link hangs in the cuff. The cuff slides around the wrist after the chain.
    Vector3 Wrist(int i, float soft)
    {
        Walker.Limb arm = Bodies[i].Gait.Walker.Arms[hands[i]];
        along[i] = (arm.End.position - arm.Lower.position).normalized;
        Vector3 middle = arm.End.position - along[i] * Above, to = Vector3.ProjectOnPlane((i == 0 ? nodes[1] : nodes[nodes.Length - 2]) - middle, along[i]);
        if (towards[i] == Vector3.zero) towards[i] = Bodies[i].transform.forward;
        towards[i] = Vector3.ProjectOnPlane(Vector3.Lerp(towards[i], to.normalized, soft), along[i]).normalized;
        return middle + towards[i] * Eye;
    }

    // A chain that is too short pulls both hands towards each other, as far as it takes and as far as an arm goes.
    void Stretch(float delta)
    {
        if (delta <= 0f) return;
        Vector3 way = Bodies[1].Gait.Walker.Hanging(hands[1]) - Bodies[0].Gait.Walker.Hanging(hands[0]);
        float far = way.magnitude, missing = !IsOn ? 0f : Mathf.Max(0f, far - Taut * (nodes.Length - 1) * Pitch);
        for (int i = 0; i < 2; i++)
        {
            Vector3 pull = way * ((i == 0 ? 0.5f : -0.5f) * missing / Mathf.Max(far, 0.01f));
            Gait gait = Bodies[i].Gait;
            gait.Drawn[hands[i]] = Vector3.SmoothDamp(gait.Drawn[hands[i]], Around(i, Vector3.ClampMagnitude(pull, Furthest)), ref drawing[i], 0.1f, 20f, delta);
        }
    }

    // A hand that is pulled to the other side goes around the belly in front.
    Vector3 Around(int i, Vector3 pull)
    {
        Walker walker = Bodies[i].Gait.Walker;
        Vector3 hand = walker.Hanging(hands[i]), off = hand + pull - walker.Body.position, inwards = walker.transform.right * (hands[i] == 0 ? 1f : -1f);
        off.y = 0f;
        float crossing = Mathf.Max(0f, Vector3.Dot(pull, inwards)), least = Bodies[i].Player.Physique.Waist + 0.08f;
        Vector3 past = off + walker.transform.forward * crossing;
        return past.magnitude < least ? pull + past.normalized * least - off : pull + past - off;
    }

    public void Swing(float delta)
    {
        if (delta <= 0f) return;
        float soft = 1f - Mathf.Exp(-14f * delta);
        for (int i = 0; i < 2 && IsOn; i++)
        {
            wasEnds[i] = ends[i];
            ends[i] = Wrist(i, soft);
        }
        // Put somewhere else: the chain goes along at once.
        if (IsOn && ((ends[0] - wasEnds[0]).sqrMagnitude > 1f || (ends[1] - wasEnds[1]).sqrMagnitude > 1f)) Lay();
        for (int i = 0; i < nodes.Length; i++)
            floors[i] = Physics.Raycast(nodes[i] + Vector3.up * 0.25f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController) ? hit.point.y + Wire * 2f : float.NegativeInfinity;

        int ticks = Mathf.Clamp(Mathf.CeilToInt(delta / Tick), 1, 8);
        float step = Mathf.Min(delta / ticks, Tick);
        for (int tick = 1; tick <= ticks; tick++)
        {
            for (int i = 0; i < nodes.Length; i++)
            {
                Vector3 moved = (nodes[i] - before[i]) * 0.975f;
                before[i] = nodes[i];
                if (nodes[i].y <= floors[i] + 0.004f)
                {
                    // Iron on stone slides badly.
                    moved.x *= 0.55f;
                    moved.z *= 0.55f;
                    if (moved.sqrMagnitude < 1e-7f) moved = Vector3.zero;
                }
                nodes[i] += moved + Vector3.down * Gravity * step * step;
            }
            float t = tick / (float)ticks;
            for (int sweep = 0; sweep < Sweeps; sweep++) Pull(sweep % 2 == 0, t);
            for (int i = 0; i < nodes.Length; i++) nodes[i].y = Mathf.Max(nodes[i].y, floors[i]);
        }
        Listen(delta);
    }

    void Lay()
    {
        for (int i = 0; i < nodes.Length; i++) nodes[i] = before[i] = Vector3.Lerp(ends[0], ends[1], i / (nodes.Length - 1f));
        (wasEnds[0], wasEnds[1]) = (ends[0], ends[1]);
    }

    // From one end to the other and back, so that a tight chain does not stretch like rubber.
    void Pull(bool isForward, float t)
    {
        int last = nodes.Length - 1;
        if (IsOn) (nodes[0], nodes[last]) = (Vector3.Lerp(wasEnds[0], ends[0], t), Vector3.Lerp(wasEnds[1], ends[1], t));
        for (int k = 0; k < last; k++)
        {
            int a = isForward ? k : last - 1 - k, b = a + 1;
            Vector3 way = nodes[b] - nodes[a];
            float far = way.magnitude;
            // Links hang loose in each other: they pull, they do not push much.
            if (far < 1e-5f) continue;
            float off = far > Pitch ? far - Pitch : (far - Pitch) * 0.3f, one = IsOn && a == 0 ? 0f : IsOn && b == last ? 1f : 0.5f;
            nodes[a] += way * (off / far * one);
            nodes[b] -= way * (off / far * (1f - one));
        }
        if (IsOn) (nodes[0], nodes[last]) = (Vector3.Lerp(wasEnds[0], ends[0], t), Vector3.Lerp(wasEnds[1], ends[1], t));
    }

    // Clinks when it comes tight, louder the faster that goes.
    void Listen(float delta)
    {
        grown = Mathf.Min(1f, grown + delta / Growing);
        sinceClink += delta;
        sinceTug += delta;
        if (!IsOn) return;
        // From waist to waist, because the arms give way before the bodies do.
        float between = Vector3.Distance(Bodies[0].Gait.Walker.Body.position, Bodies[1].Gait.Walker.Body.position) - Bodies[0].Player.Physique.Waist - Bodies[1].Player.Physique.Waist;
        float now = between / ((nodes.Length - 1) * Pitch), rate = (now - tight) / delta;
        if (now > Clinks && tight <= Clinks && rate > 0.1f && sinceClink > 0.3f) Play(clinks[UnityEngine.Random.Range(0, clinks.Length)], Mathf.Lerp(0.12f, 0.45f, rate));
        tight = now;
    }

    void Play(AudioClip clip, float loudness)
    {
        sinceClink = 0f;
        Sound.transform.position = (nodes[0] + nodes[nodes.Length - 1]) / 2f;
        Sound.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
        Sound.PlayOneShot(clip, loudness);
    }

    void Draw()
    {
        var bounds = new Bounds(nodes[0], Vector3.zero);
        Vector3 up = Vector3.right;
        int count = Mathf.CeilToInt(links.Length * grown);
        for (int i = 0; i < count; i++)
        {
            Vector3 way = (nodes[i + 1] - nodes[i]).normalized;
            if (way == Vector3.zero) way = Vector3.forward;
            // Every link is a quarter turn from the one before, and nothing spins when the chain hangs straight down.
            up = Vector3.ProjectOnPlane(up + Vector3.up * 0.25f * (1f - Mathf.Abs(way.y)), way).normalized;
            Quaternion turn = Quaternion.LookRotation(way, up) * Quaternion.Euler(0f, 0f, i % 2 == 0 ? 45f : -45f);
            links[i] = Matrix4x4.TRS((nodes[i] + nodes[i + 1]) / 2f, turn, Vector3.one);
            bounds.Encapsulate(nodes[i + 1]);
        }
        bounds.Expand(0.2f);
        if (count == 0) return;
        var look = new RenderParams(Material) { worldBounds = bounds, receiveShadows = true, shadowCastingMode = ShadowCastingMode.On };
        Graphics.RenderMeshInstanced(look, link, 0, links, count);
        for (int i = 0; i < 2; i++)
        {
            Vector3 end = nodes[i == 0 ? 0 : nodes.Length - 1];
            Graphics.RenderMesh(look, cuff, 0, Matrix4x4.TRS(end - towards[i] * Eye, Quaternion.LookRotation(towards[i], along[i]), Vector3.one));
        }
    }

    // One link: a round wire along a stretched ring, long along z.
    static Mesh Link()
    {
        var iron = new Iron();
        float bend = LinkWide / 2f - Wire, straight = LinkLong / 2f - Wire - bend;
        iron.Loop(way => way * bend + Vector3.forward * Mathf.Sign(way.z) * straight, Vector3.right, Vector3.forward, 20, Wire, Wire);
        return iron.ToMesh("Chain link");
    }

    // A band around y with a hinge at the back and an eye in front for the first link.
    static Mesh Cuff()
    {
        var iron = new Iron();
        iron.Loop(way => way * Band, Vector3.right, Vector3.forward, 28, 0.0055f, BandHigh);
        foreach (float side in new[] { -1f, 1f }) iron.Loop(way => way * (Band + 0.003f) + Vector3.up * side * BandHigh * 0.8f, Vector3.right, Vector3.forward, 28, 0.004f, 0.004f);
        iron.Loop(way => Vector3.forward * (Eye - 0.006f) + way * 0.0125f, Vector3.up, Vector3.forward, 14, 0.0045f, 0.0045f);
        iron.Loop(way => Vector3.back * (Band + 0.005f) + way * 0.003f, Vector3.right, Vector3.forward, 8, 0.006f, BandHigh * 1.15f);
        return iron.ToMesh("Cuff");
    }

    // Wires that are bent into a ring. Same channels as Sculpt.
    class Iron
    {
        const int Thick = 8;
        readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        readonly List<Vector4> surfaces = new List<Vector4>(), seconds = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        // The ring lies in the plane of x and z; the wire is this thick in the plane and this high out of it.
        public void Loop(Func<Vector3, Vector3> middle, Vector3 x, Vector3 z, int around, float thick, float high)
        {
            int first = points.Count;
            Vector3 up = Vector3.Cross(z, x);
            for (int i = 0; i < around; i++)
            {
                float a = (i + 0.5f) / around * 2f * Mathf.PI;
                Vector3 outwards = x * Mathf.Cos(a) + z * Mathf.Sin(a);
                for (int j = 0; j < Thick; j++)
                {
                    float b = j / (float)Thick * 2f * Mathf.PI;
                    int at = first + i * Thick + j, side = first + i * Thick + (j + 1) % Thick, next = first + (i + 1) % around * Thick + j, across = first + (i + 1) % around * Thick + (j + 1) % Thick;
                    points.Add(middle(outwards) + outwards * Mathf.Cos(b) * thick + up * Mathf.Sin(b) * high);
                    normals.Add((outwards * Mathf.Cos(b) * high + up * Mathf.Sin(b) * thick).normalized);
                    // Light enough to be seen in a dark room, and worn shiny where the links rub.
                    colors.Add(new Color(0.27f, 0.265f, 0.28f) * Mathf.Lerp(1f, 1.7f, Mathf.Abs(Mathf.Sin(a)) * Mathf.Clamp01(-Mathf.Cos(b))));
                    surfaces.Add(new Vector4(0.6f, 0.35f, 0f, 1f));
                    seconds.Add(new Vector4(0f, 0f, 0f, 0f));
                    triangles.AddRange(new[] { at, side, next, next, side, across });
                }
            }
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, surfaces);
            mesh.SetUVs(2, seconds);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    // Iron on iron: a few tones that do not fit together and die out fast, struck twice.
    static AudioClip Ring(int seed, float pitch, float fade)
    {
        const int Rate = 44100;
        float[] tones = { 1f, 1.58f, 2.24f, 2.92f }, samples = new float[(int)(Rate * fade * 8f)];
        var chance = new System.Random(seed);
        float second = 0.03f + 0.03f * (float)chance.NextDouble();
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)Rate;
            foreach (float late in new[] { 0f, second })
            {
                float at = t - late;
                if (at < 0f) continue;
                float start = Mathf.Min(1f, at * 2500f) * (late > 0f ? 0.5f : 1f);
                samples[i] += start * Mathf.Exp(-at * 500f) * ((float)chance.NextDouble() - 0.5f) * 0.4f;
                for (int k = 0; k < tones.Length; k++) samples[i] += start * Mathf.Exp(-at / fade * (1f + k * 0.6f)) * Mathf.Sin(2f * Mathf.PI * pitch * tones[k] * at) * 0.2f / (1f + k * 0.5f);
            }
        }
        AudioClip clip = AudioClip.Create("Chain", samples.Length, 1, Rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
