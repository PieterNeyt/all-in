using UnityEngine;
using UnityEngine.Rendering;
using static RitualSceneBeats;

// The light in the carved lines of the witch room, and the dust and ash that go up there. The flames that stand on the lines in the ritual are of RitualSceneLight, the candles of RitualCircle.
// Its place is on the floor, below the middle of the platform.
public class WitchGlow : MonoBehaviour
{
    const int Grains = 420, Circle = Corners;
    // How bright the lines are when nobody does anything and while they burn, how high and how wide the dust goes, and metres a second.
    const float IdleBright = 0.7f, FireBright = 2.6f, FrontBright = 0.8f, DustBright = 1.1f, High = 4.2f, Wide = 4.3f, Speed = 0.13f;
    // Seconds until the lines are red below a body, and until they are cold again.
    const float Reddens = 8f, Cools = 25f;

    // Those of RitualSceneLight.
    static readonly Color Cold = new Color(0.36f, 0.52f, 0.72f), Red = new Color(0.85f, 0.07f, 0.04f);
    // In the silence nearly nothing moves; it is drawn up with him, and hangs still when all is over.
    static readonly float[] Rising = { 0f, 1f, Ignites, 0.1f, Lifts, 0.1f, Held, 4f, Bursts, 9f, Drops, 0f, Gasps, 0f, Ends, 1f };

    static readonly int Colour = Shader.PropertyToID("_Color"), Idle = Shader.PropertyToID("_Idle"), Fire = Shader.PropertyToID("_Fire"), Front = Shader.PropertyToID("_Front"), Burns = Shader.PropertyToID("_Burns"),
        Middle = Shader.PropertyToID("_Middle"), Risen = Shader.PropertyToID("_Risen"), WideId = Shader.PropertyToID("_Wide");

    // The lines on the platform and those in the floor.
    public Renderer[] Lines;
    public Material Dust;
    // Only its colour, because NightClock and RoomsFeel have its strength.
    public Light Lamp;

    readonly float[] burns = new float[Corners + 1];
    Room room;
    Mesh grains;
    MaterialPropertyBlock lines, dust;
    Color own;
    float idle = 1f, fire, red, risen;

    void Awake() => (room, grains, lines, dust, own) = (GetComponentInParent<Room>(), Build(), new MaterialPropertyBlock(), new MaterialPropertyBlock(), Lamp.color);

    void OnDestroy() => Destroy(grains);

    void Update()
    {
        if (!room.IsShown) return;
        RitualState now = Ritual.Now.State;
        if (now.Plays) Burn(now.Since);
        else Rest();
        // One breath in seven seconds.
        float breath = idle * (0.72f + 0.28f * Mathf.Sin(Time.time * 0.9f)), glows = IdleBright * breath, burnt = FireBright * fire * (now.Plays ? 0.72f + 0.28f * Heart(now.Since) : 1f);
        // It burns in the colour of the flames.
        Color color = Color.Lerp(now.Plays && now.Since >= Ignites ? Cold : own, Red, red);
        Lamp.color = color * breath;
        color = color.linear;
        lines.SetVector(Colour, color);
        lines.SetFloat(Idle, glows);
        lines.SetFloat(Fire, burnt);
        lines.SetFloat(Front, Settings.FewFlashes.IsOn ? 0f : FrontBright);
        lines.SetFloatArray(Burns, burns);
        foreach (Renderer line in Lines) line.SetPropertyBlock(lines);
        Rise(color * (DustBright * (0.35f + glows + 0.5f * burnt * burns[Circle])), now.Plays ? FilmTrack.At(Rising, now.Since) : 1f);
    }

    // The same moments as the flames of RitualSceneLight.
    void Burn(float t)
    {
        idle = 1f - FilmTrack.Rise(t, 0f, Ignites) + FilmTrack.Rise(t, Gasps, Ends - Gasps);
        fire = 1f - FilmTrack.Rise(t, Drops, 0.15f);
        // It changes while all of them are dark.
        if (t >= Ignites) red = FilmTrack.Rise(t, 3.6f, 2f);
        for (int i = 0; i < Corners; i++) burns[i] = Ignited(i, t);
        burns[Circle] = FilmTrack.Rise(t, 1.5f, 1.1f);
    }

    void Rest()
    {
        idle = Mathf.MoveTowards(idle, 1f, Time.deltaTime * 0.5f);
        fire = Mathf.MoveTowards(fire, 0f, Time.deltaTime * 2f);
        red = Ritual.Now.Laid() != null ? Mathf.MoveTowards(red, 0.8f, Time.deltaTime / Reddens) : Mathf.MoveTowards(red, 0f, Time.deltaTime / Cools);
    }

    void Rise(Color color, float speed)
    {
        risen += Speed * speed * Time.deltaTime;
        Vector3 foot = transform.position;
        dust.SetVector(Middle, new Vector4(foot.x, foot.y, foot.z, High));
        dust.SetVector(Colour, color);
        dust.SetFloat(Risen, risen);
        dust.SetFloat(WideId, Wide);
        Graphics.RenderMesh(new RenderParams(Dust) { rendererShaderUserValue = NightRing.Ritual + 1, matProps = dust, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(foot + Vector3.up * (High / 2f), new Vector3(2f * Wide, High, 2f * Wide)) }, grains, 0, Matrix4x4.identity);
    }

    // Every corner knows its grain: four numbers from 0 to 1 that say where it is and what it looks like.
    static Mesh Build()
    {
        var random = new System.Random(5);
        float Next() => (float)random.NextDouble();
        var corners = new Vector3[Grains * 4];
        var starts = new Vector4[Grains * 4];
        var triangles = new int[Grains * 6];
        int[] order = { 0, 1, 2, 0, 2, 3 };
        for (int i = 0; i < Grains; i++)
        {
            var start = new Vector4(Next(), Next(), Next(), Next());
            for (int k = 0; k < 4; k++) (corners[i * 4 + k], starts[i * 4 + k]) = (new Vector3(k is 0 or 3 ? -1f : 1f, k < 2 ? -1f : 1f), start);
            for (int k = 0; k < 6; k++) triangles[i * 6 + k] = i * 4 + order[k];
        }
        var mesh = new Mesh { name = "Witch dust", vertices = corners, triangles = triangles };
        mesh.SetUVs(0, starts);
        return mesh;
    }
}
