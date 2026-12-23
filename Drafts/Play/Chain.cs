using System;
using UnityEngine;
using UnityEngine.Rendering;

// The iron chain between the two players. It only keeps them together: it never catches, pulls or trips anybody.
[DefaultExecutionOrder(20)]
public class Chain : MonoBehaviour
{
    // Between the middles of the two bodies. The last part slows you down.
    public const float Length = 2f, Soft = 0.3f;
    const float Pitch = 0.056f, Spare = 0.12f, Wire = 0.0075f, LinkLong = 0.074f, LinkWide = 0.046f;
    const float TugSpeed = 2.4f, TugPause = 0.7f;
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

    readonly Vector3[] ends = new Vector3[2], wasEnds = new Vector3[2];
    Vector3[] nodes, before;
    float[] floors;
    Matrix4x4[] links;
    Mesh link;
    AudioClip[] clinks;
    AudioClip clunk;
    float grown, tight, sinceClink, sinceTug = TugPause;
    bool isSeen;

    void Awake()
    {
        float length = Length - Bodies[0].Player.Physique.Waist - Bodies[1].Player.Physique.Waist + Spare;
        int count = Mathf.RoundToInt(length / Pitch);
        (nodes, before, floors, links) = (new Vector3[count + 1], new Vector3[count + 1], new float[count + 1], new Matrix4x4[count]);
        link = Link();
        clinks = new[] { Ring(1, 2350f, 0.055f), Ring(2, 2700f, 0.05f), Ring(3, 2050f, 0.065f) };
        clunk = Ring(4, 620f, 0.11f);
    }

    // The host ties them, wherever they stand.
    public void Attach()
    {
        if (IsOn) return;
        IsOn = isSeen = true;
        foreach (OwnBody body in Bodies) body.Player.Chain = this;
        (grown, tight, sinceClink) = (0f, 1f, 0f);
        for (int i = 0; i < 2; i++) ends[i] = wasEnds[i] = Waist(i);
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
        grown = 1f;
        Play(clunk, 0.9f);
        Changed?.Invoke(false);
    }

    public void Clear() => isSeen = false;

    // One of them pulls: the other makes half a step this way.
    public void Tug(Player who)
    {
        if (!IsOn || sinceTug < TugPause) return;
        sinceTug = 0f;
        Player other = Bodies[0].Player == who ? Bodies[1].Player : Bodies[0].Player;
        Vector3 way = who.transform.position - other.transform.position;
        way.y = 0f;
        // Nobody is pulled into the other.
        if (way.magnitude > 0.8f) other.Nudge(way.normalized * TugSpeed);
        // The chain jumps up, most in the middle.
        for (int i = 1; i < nodes.Length - 1; i++) before[i] = nodes[i] + Vector3.down * Mathf.Sin(i / (nodes.Length - 1f) * Mathf.PI) * 0.03f;
        Play(clunk, 0.6f);
        Tugged?.Invoke(who);
    }

    void OnDestroy()
    {
        Destroy(link);
        Destroy(clunk);
        foreach (AudioClip clink in clinks) Destroy(clink);
    }

    // What is left of the speed of somebody who walks away from the other. Around the other and back stays free.
    public Vector3 Hold(Player who, Vector3 speed)
    {
        Player other = Bodies[0].Player == who ? Bodies[1].Player : Bodies[0].Player;
        Vector3 way = who.transform.position - other.transform.position;
        float room = Length - way.magnitude;
        way.y = 0f;
        if (way.sqrMagnitude < 0.01f) return speed;
        way.Normalize();
        // Whoever walks along does not hold you back.
        float away = Vector3.Dot(speed, way), along = Mathf.Max(0f, Vector3.Dot(other.Speed, way));
        float most = room > 0f ? along + Player.SprintSpeed * Mathf.Pow(room / Soft, 1.5f) : along + Mathf.Max(room * 4f, -1.2f);
        return away > most ? speed + way * (most - away) : speed;
    }

    void LateUpdate()
    {
        if (!isSeen) return;
        Swing(Time.deltaTime);
        Draw();
    }

    Vector3 Waist(int i)
    {
        Vector3 middle = Bodies[i].Gait.Walker.Body.position, way = Bodies[1 - i].Gait.Walker.Body.position - middle;
        way.y = 0f;
        // Nothing sensible to point at when they stand in each other.
        if (way.magnitude < 0.05f) way = Bodies[i].transform.forward;
        return middle + Vector3.up * 0.05f + way.normalized * Mathf.Min(Bodies[i].Player.Physique.Waist, Mathf.Max(0.05f, way.magnitude * 0.45f));
    }

    public void Swing(float delta)
    {
        if (delta <= 0f) return;
        // The ends go round smoothly when somebody passes close by.
        float soft = 1f - Mathf.Exp(-25f * delta);
        for (int i = 0; i < 2 && IsOn; i++)
        {
            wasEnds[i] = ends[i];
            Vector3 wanted = Waist(i);
            // Put somewhere else: the chain goes along at once.
            ends[i] = (wanted - ends[i]).sqrMagnitude > 1f ? wanted : Vector3.Lerp(ends[i], wanted, soft);
        }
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
        float now = Vector3.Distance(ends[0], ends[1]) / ((nodes.Length - 1) * Pitch), rate = (now - tight) / delta;
        if (now > 0.86f && tight <= 0.86f && rate > 0.1f && sinceClink > 0.3f) Play(clinks[UnityEngine.Random.Range(0, clinks.Length)], Mathf.Lerp(0.12f, 0.45f, rate));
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
    }

    // One link: a round wire along a stretched ring, long along z.
    static Mesh Link()
    {
        const int Around = 20, Thick = 8;
        var (points, normals, surfaces, seconds, colors) = (new Vector3[Around * Thick], new Vector3[Around * Thick], new Vector4[Around * Thick], new Vector4[Around * Thick], new Color[Around * Thick]);
        var triangles = new int[Around * Thick * 6];
        float bend = LinkWide / 2f - Wire, straight = LinkLong / 2f - Wire - bend;
        for (int i = 0; i < Around; i++)
        {
            float a = (i + 0.5f) / Around * 2f * Mathf.PI;
            Vector3 outwards = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), middle = outwards * bend + Vector3.forward * Mathf.Sign(outwards.z) * straight;
            for (int j = 0; j < Thick; j++)
            {
                float b = j / (float)Thick * 2f * Mathf.PI;
                int at = i * Thick + j, next = (i + 1) % Around * Thick, side = (j + 1) % Thick;
                normals[at] = outwards * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                points[at] = middle + normals[at] * Wire;
                // Dark iron, worn shiny where the links rub. Same channels as Sculpt.
                colors[at] = new Color(0.07f, 0.066f, 0.075f) * Mathf.Lerp(1f, 2.2f, Mathf.Abs(outwards.z) * Mathf.Clamp01(-Mathf.Cos(b)));
                surfaces[at] = new Vector4(0.55f, 0.75f, 0f, 1f);
                int first = at * 6;
                (triangles[first], triangles[first + 1], triangles[first + 2]) = (at, i * Thick + side, next + j);
                (triangles[first + 3], triangles[first + 4], triangles[first + 5]) = (next + j, i * Thick + side, next + side);
            }
        }
        var mesh = new Mesh { name = "Chain link", vertices = points, normals = normals, colors = colors, triangles = triangles };
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, seconds);
        return mesh;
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
