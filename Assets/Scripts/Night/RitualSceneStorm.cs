using System;
using UnityEngine;
using UnityEngine.Rendering;
using static RitualSceneBeats;

// Everything in the room that comes loose: jars that tremble and burst, chips and pages that float around the circle, ghosts out of the floor, and the shock wave that throws all of it away.
public class RitualSceneStorm
{
    const int PerKind = 60, Ghosts = 9, Puffs = 30, PerJar = 9;
    // Nothing is thrown through a wall, and where the ghosts go around.
    const float GhostRound = 2.45f, Under = 0.25f, OnFloor = 0.02f, Falls = 9.8f;
    static readonly int Strength = Shader.PropertyToID("_Strength"), Colour = Shader.PropertyToID("_Color");

    readonly Transform stage, room;
    readonly Transform[] jars;
    readonly Quaternion[] stood;
    readonly Renderer[][] looks;
    // Splinters of the jars, chips of stone and pages.
    readonly Mesh[] kinds;
    readonly Mesh ghost, sheet;
    readonly Material cloud;
    // Just before the six walls.
    const float Wall = 4.3f;
    readonly Matrix4x4[] pieces = new Matrix4x4[PerKind], ghosts = new Matrix4x4[Ghosts], puffs = new Matrix4x4[Puffs];
    readonly float[] strengths = new float[Puffs];
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    public RitualSceneStorm(Transform stage, Room room, GameObject bones, Transform[] jars, Mesh sheet, Material cloud)
    {
        (this.stage, this.room, this.jars, this.sheet, this.cloud) = (stage, room.transform, jars, sheet, new Material(cloud));
        this.cloud.SetColor(Colour, new Color(0.16f, 0.13f, 0.12f));
        kinds = new[] { MeshOf(bones, "Shard"), MeshOf(bones, "Chip"), MeshOf(bones, "Page") };
        ghost = MeshOf(bones, "Ghost");
        stood = Array.ConvertAll(jars, jar => jar.localRotation);
        looks = Array.ConvertAll(jars, jar => jar.GetComponentsInChildren<Renderer>());
    }

    static Mesh MeshOf(GameObject bones, string name) => bones.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;

    static float JarAt(int jar) => FirstJar + jar % Jars * JarEvery;

    // The floor of the room, below the platform that has gone up.
    Vector3 Floor(float angle, float far, float high)
    {
        Vector3 way = stage.rotation * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
        return new Vector3(stage.position.x + way.x * far, room.position.y + high, stage.position.z + way.z * far);
    }

    public void Show(float t)
    {
        for (int i = 0; i < jars.Length; i++)
        {
            float bursts = JarAt(i), much = t < bursts ? Mathf.Clamp01((t - Lifts) / (bursts - Lifts)) : 0f;
            jars[i].localRotation = stood[i] * Quaternion.Euler(4f * much * Mathf.Sin(t * 47f + i), 0f, 4f * much * Mathf.Sin(t * 41f + i * 2f));
            Hide(i, t >= bursts && t < Stands);
        }
    }

    void Hide(int jar, bool isHidden)
    {
        bool isShown = House.Now.Rooms[NightRing.Ritual].IsShown;
        foreach (Renderer look in looks[jar]) look.forceRenderingOff = isHidden || !isShown;
    }

    RenderParams Way(Camera view, Material material) => new RenderParams(material) { rendererShaderUserValue = NightRing.Ritual + 1, camera = view, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, matProps = block, worldBounds = new Bounds(stage.position, Vector3.one * 24f) };

    public void Draw(Camera view, float t)
    {
        block.Clear();
        if (t > FirstJar && t < Ends)
            for (int kind = 0; kind < kinds.Length; kind++)
            {
                for (int i = 0; i < PerKind; i++) pieces[i] = Piece(kind, i, t);
                Graphics.RenderMeshInstanced(Way(view, TripSkins.Now.Clay), kinds[kind], 0, pieces);
            }
        if (t > RitualSceneBeats.Loose && t < Bursts + 0.7f)
        {
            for (int i = 0; i < Ghosts; i++) ghosts[i] = Ghost(i, t);
            Graphics.RenderMeshInstanced(Way(view, TripSkins.Now.Clay), ghost, 0, ghosts);
        }
        if (t > Bursts && t < Drops + 1.2f) Wave(view, t);
    }

    // Degrees around the circle since it came loose, faster and faster.
    static float Around(float own, float since) => (14f + 16f * own) * since + 7f * since * since;

    Matrix4x4 Piece(int kind, int i, float t)
    {
        float a = FilmTrack.Own(i, kind + 1f), b = FilmTrack.Own(i, kind + 11f), c = FilmTrack.Own(i, kind + 21f), d = FilmTrack.Own(i, kind + 31f);
        int jar = kind == 0 && jars.Length > 0 ? i / PerJar % jars.Length : -1;
        float born = jar >= 0 ? JarAt(jar) : FirstJar + 2.4f * d, since = Mathf.Min(t, Bursts) - born;
        if (since <= 0f) return Matrix4x4.zero;
        Vector3 at = Floating(jar, a, b, c, since);
        Vector3 spin = new Vector3(a, b, c) * (160f * since);
        float whole = 1f;
        if (t > Bursts)
        {
            Vector3 middle = Floor(0f, 0f, 0f), way = at - middle;
            float away = t - Bursts, high = way.y;
            way.y = 0f;
            float far = way.magnitude, gone = Mathf.Min(Mathf.Max(Wall, far), far + (5f + 9f * d) * (1f - Mathf.Exp(-3f * away)) / 1.6f), falls = Mathf.Max(0f, t - Drops);
            at = middle + way.normalized * gone + Vector3.up * Mathf.Max(OnFloor, high + 2.2f * c * (1f - Mathf.Exp(-3f * away)) - Falls / 2f * falls * falls);
            spin += new Vector3(b, c, a) * (900f * (1f - Mathf.Exp(-2f * away)));
            // What burst finds its place again while he gets up; the rest becomes dust.
            float back = FilmTrack.Rise(t, Gasped, Stands - Gasped);
            if (jar >= 0) at = Vector3.Lerp(at, jars[jar].position + Vector3.up * 0.1f, back * back);
            else whole = 1f - back;
        }
        float size = (kind == 2 ? Mathf.Lerp(0.8f, 1.2f, d) : Mathf.Lerp(0.5f, 1.6f, d * d)) * whole;
        return Matrix4x4.TRS(at, Quaternion.Euler(spin.x + 360f * a, spin.y + 360f * b, spin.z), Vector3.one * size);
    }

    // Up instead of down, and around him.
    Vector3 Floating(int jar, float a, float b, float c, float since)
    {
        float rises = 1f - Mathf.Exp(-0.7f * since), high = Mathf.Lerp(OnFloor, Mathf.Lerp(0.5f, 3.6f, b), rises) + 0.06f * Mathf.Sin(since * 1.7f + 9f * a), angle = Around(c, since);
        float far = Mathf.Lerp(Mathf.Lerp(1.6f, Wall, a), Mathf.Lerp(1.7f, 3.4f, c), rises);
        if (jar < 0) return Floor(360f * a + angle, far, high);
        // Out of the jar first, and then along with everything else.
        Vector3 from = jars[jar].position + Vector3.up * 0.1f + new Vector3(a - 0.5f, b - 0.3f, c - 0.5f) * (1.6f * (1f - Mathf.Exp(-5f * since)));
        return Vector3.Lerp(from, Floor(360f * a + angle, far, high), FilmTrack.Rise(since, 0.4f, 1.8f));
    }

    // Out of the floor, up in a spiral around the circle, and into the light when it comes. Every other one looks at him, the rest at whoever watches.
    Matrix4x4 Ghost(int i, float t)
    {
        float own = FilmTrack.Own(i, 3f), since = t - RitualSceneBeats.Loose - 0.16f * i;
        if (since <= 0f) return Matrix4x4.zero;
        float comes = FilmTrack.Rise(since, 0f, 1.4f), taken = FilmTrack.Rise(t, Bursts, 0.55f), angle = i * 360f / Ghosts + 34f * since + 6f * since * since;
        float high = Mathf.Lerp(-1.1f, 0.95f + 1.5f * Mathf.Repeat(own + since * 0.09f, 1f), comes) + 9f * taken * taken, far = (GhostRound + 0.35f * Mathf.Sin(since * 0.9f + i)) * (1f - 0.9f * taken);
        Vector3 at = Floor(angle, far, high), into = Floor(0f, 0f, high) - at;
        Quaternion turn = Quaternion.LookRotation((i % 2 == 0 ? into : -into).normalized) * Quaternion.Euler(14f, 25f * Mathf.Sin(since * 1.3f + i), 12f * Mathf.Sin(since * 0.8f + i * 2f));
        return Matrix4x4.TRS(at, turn, new Vector3(1f - 0.6f * taken, 1f + 0.12f * Mathf.Sin(since * 2f + i) + 1.6f * taken, 1f - 0.6f * taken));
    }

    void Wave(Camera view, float t)
    {
        float since = t - Bursts, gone = 1f - Mathf.Exp(-2.6f * since);
        for (int i = 0; i < Puffs; i++)
        {
            Vector3 at = Floor(i * 360f / Puffs, Mathf.Lerp(0.8f, Wall, gone), Under + 0.35f * gone + 0.2f * FilmTrack.Own(i, 5f));
            puffs[i] = Matrix4x4.TRS(at, Quaternion.LookRotation(at - view.transform.position), Vector3.one * Mathf.Lerp(0.7f, 2.4f, gone));
            strengths[i] = Mathf.Clamp01(since * 8f) * Mathf.Exp(-2f * since) * (Settings.FewFlashes.IsOn ? 0.6f : 1.2f);
        }
        block.SetFloatArray(Strength, strengths);
        Graphics.RenderMeshInstanced(Way(view, cloud), sheet, 0, puffs);
    }

    public void Gone()
    {
        UnityEngine.Object.Destroy(cloud);
        // The castle goes away too.
        if (House.Now == null) return;
        for (int i = 0; i < jars.Length; i++)
        {
            if (jars[i] == null) continue;
            jars[i].localRotation = stood[i];
            Hide(i, false);
        }
    }
}
