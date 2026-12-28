using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static RitualSceneBeats;

// The light of the scene of the return: the room goes dark, the runes catch fire from the corners to the middle, cold light and then red comes up through the circle, a pillar goes up through the vault, and at the end one warm candle.
// All of it swells and sinks slowly but the pillar, and with fewer flashes that one too.
public class RitualSceneLight
{
    const int Around = 16, PerRune = 7, Beams = Around + Corners * PerRune, Pillars = 3;
    // The circle on the platform, and the runes on the floor from the corners up to the platform.
    const float LineRadius = 1.3f, RuneFrom = 4.7f, RuneTo = 1.9f, PillarHigh = 30f, PillarUnder = 7.5f, PillarBright = 18f;
    // Degrees from the front of the room to the first corner.
    const float FirstCorner = 30f;
    // How bright at the most, and how far.
    const float ShadeBright = 16f, ShadeFar = 9f, GlowBright = 5f, GlowFar = 4.5f, WarmBright = 2.6f, WarmFar = 4.5f, Darkest = 0.93f;

    static readonly Color Cold = new Color(0.36f, 0.52f, 0.72f), Red = new Color(0.85f, 0.07f, 0.04f), Warm = new Color(1f, 0.62f, 0.3f);
    static readonly int Strength = Shader.PropertyToID("_Strength"), Colour = Shader.PropertyToID("_Color");

    static readonly float[] Darkness = { 0f, 0f, 0.6f, 1f, Gasps, 1f, Ends, 0f };
    static readonly float[] Shading = { Lifts, 0f, Up, 0.6f, RitualSceneBeats.Loose, 1f, Drops, 1f, Drops + 0.15f, 0f };
    static readonly float[] Glowing = { 1.5f, 0f, 2.6f, 0.5f, RitualSceneBeats.Loose, 0.9f, Held, 0.6f, Heals, 0.75f, Neck, 1.15f, Drops, 1.15f, Drops + 0.15f, 0.05f, Gasps, 0f };
    static readonly float[] Warming = { Slams + 0.2f, 0f, Gasped, 1f, Crouches, 1f, Ends, 0f };
    static readonly float[] Pillar = { Bursts - 0.12f, 0f, Bursts + 0.15f, 1f, Drops - 0.1f, 0.85f, Drops + 0.05f, 0f }, SoftPillar = { Bursts - 0.3f, 0f, Bursts + 0.45f, 0.4f, Drops, 0f };

    readonly Transform stage, room;
    readonly Light shade, glow, warm;
    public readonly Mesh Sheet;
    readonly Material beam, white;
    readonly Matrix4x4[] pillars = new Matrix4x4[Pillars];
    readonly float[] bright = new float[Pillars];
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    readonly Matrix4x4[] places = new Matrix4x4[Beams];
    readonly float[] strengths = new float[Beams];
    readonly Light[] lamps, all;
    readonly Color[] own;
    // Of the candles on the walls; those on the circle are of RitualCircle.
    readonly Renderer[] flames;
    float dark;

    static Room Room => House.Now.Rooms[NightRing.Ritual];

    public RitualSceneLight(Transform stage, Material beam)
    {
        (this.stage, room) = (stage, Room.transform);
        // Low before his feet, so that the shadow behind him lies over the vault. The only one with a shadow, and that has one side to draw.
        shade = Lamp(LightType.Spot, new Vector3(0f, 0.08f, 1.5f), ShadeFar);
        shade.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 0.62f, -0.78f));
        (shade.spotAngle, shade.innerSpotAngle, shade.shadows, shade.shadowStrength, shade.shadowNearPlane) = (125f, 60f, LightShadows.Soft, 1f, 0.1f);
        glow = Lamp(LightType.Point, new Vector3(0f, 0.12f, 0f), GlowFar);
        warm = Lamp(LightType.Point, new Vector3(0.95f, 0.4f, -0.2f), WarmFar);
        warm.color = Warm;
        (this.beam, white) = (new Material(beam), new Material(beam));
        // Bright at the floor: the shader has its beam come from the end where v is 1.
        Sheet = new Mesh { name = "Beam", vertices = new[] { new Vector3(-0.5f, 0f), new Vector3(0.5f, 0f), new Vector3(-0.5f, 1f), new Vector3(0.5f, 1f) }, uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
        lamps = Room.Lamps;
        flames = Room.GetComponentsInChildren<Renderer>(true).Where(part => part.name is "Flames" or "Candle").ToArray();
        (own, all) = (new Color[lamps.Length], new[] { shade, glow, warm });
        // The lamps of the room have owners of their own, so they are only less while the picture is made. The colour, because RoomsFeel does the same with the intensity.
        RenderPipelineManager.beginContextRendering += Take;
        RenderPipelineManager.endContextRendering += GiveBack;
    }

    Light Lamp(LightType kind, Vector3 at, float far)
    {
        Light lamp = TripCast.Lamp(stage, Color.white, far);
        (lamp.name, lamp.type, lamp.transform.localPosition) = ("Ritual light", kind, at);
        return lamp;
    }

    void Take(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < lamps.Length; i++)
        {
            own[i] = lamps[i].color;
            lamps[i].color = own[i] * (1f - dark);
        }
    }

    void GiveBack(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].color = own[i];
    }

    public void Show(float t)
    {
        dark = Darkest * FilmTrack.At(Darkness, t);
        // NightClock sets it again in every frame.
        Room.GetComponent<RoomLight>().Power *= 1f - dark;
        Burn(dark < Darkest / 2f);
        float pillar = PillarAt(t), pulse = 0.72f + 0.28f * Heart(t);
        Color deep = Deep(t);
        shade.color = Color.Lerp(deep, Color.white, 0.12f);
        glow.color = Color.Lerp(deep, Color.white, 0.8f * pillar);
        shade.intensity = ShadeBright * FilmTrack.At(Shading, t) * Mathf.Lerp(1f, pulse, 0.5f);
        glow.intensity = GlowBright * FilmTrack.At(Glowing, t) * pulse + PillarBright * pillar;
        // A candle: a little restless, and slow.
        warm.intensity = WarmBright * FilmTrack.At(Warming, t) * (0.9f + 0.1f * Mathf.PerlinNoise(t * 2.5f, 3f));
        foreach (Light lamp in all) lamp.enabled = lamp.intensity > 0.001f;
    }

    void Burn(bool isLit)
    {
        bool isSeen = isLit && Room.IsShown;
        foreach (Renderer flame in flames) flame.forceRenderingOff = !isSeen;
    }

    static Color Deep(float t) => Color.Lerp(Cold, Red, FilmTrack.Rise(t, 3.6f, 2f));
    static float PillarAt(float t) => FilmTrack.At(Settings.FewFlashes.IsOn ? SoftPillar : Pillar, t);

    // Light that stands up out of the lines.
    public void Rise(Camera view, float t)
    {
        if (t < Ignites || t > Gasps) return;
        float much = FilmTrack.At(Glowing, t) * (0.72f + 0.28f * Heart(t)), dies = 1f - FilmTrack.Rise(t, Drops, 0.15f);
        for (int i = 0; i < Around; i++)
        {
            float angle = (i + 0.4f * FilmTrack.Own(i, 1f)) / Around * 2f * Mathf.PI, high = Mathf.Lerp(0.55f, 1.5f, FilmTrack.Own(i, 2f));
            Vector3 at = stage.TransformPoint(new Vector3(Mathf.Sin(angle) * LineRadius, 0.01f, Mathf.Cos(angle) * LineRadius)), way = at - view.transform.position;
            way.y = 0f;
            places[i] = Matrix4x4.TRS(at, Quaternion.LookRotation(way), new Vector3(Mathf.Lerp(0.35f, 0.7f, FilmTrack.Own(i, 3f)), high, 1f));
            strengths[i] = much * (0.65f + 0.35f * Mathf.Sin(t * 0.9f + i * 2.1f));
        }
        for (int i = 0; i < Corners * PerRune; i++)
        {
            // From the corner to the middle, as fire along a fuse.
            int corner = i / PerRune, step = i % PerRune;
            float part = step / (PerRune - 1f), burns = FilmTrack.Rise(Ignited(corner, t) * 1.2f, part, 0.2f) * dies, high = Mathf.Lerp(0.35f, 0.8f, FilmTrack.Own(i, 6f)) * (0.85f + 0.15f * Mathf.Sin(t * 3f + i * 1.7f));
            Vector3 way = room.rotation * Quaternion.Euler(0f, FirstCorner + corner * 360f / Corners, 0f) * Vector3.forward, at = new Vector3(stage.position.x, room.position.y + 0.01f, stage.position.z) + way * Mathf.Lerp(RuneFrom, RuneTo, part), see = at - view.transform.position;
            see.y = 0f;
            places[Around + i] = Matrix4x4.TRS(at, Quaternion.LookRotation(see), new Vector3(0.5f, high * burns, 1f));
            strengths[Around + i] = burns * (0.8f + 0.2f * Mathf.Sin(t * 1.3f + i));
        }
        beam.SetColor(Colour, Deep(t) * 0.45f);
        block.SetFloatArray(Strength, strengths);
        Graphics.RenderMeshInstanced(new RenderParams(beam) { rendererShaderUserValue = NightRing.Ritual + 1, camera = view, matProps = block, worldBounds = new Bounds(stage.position + Vector3.up, Vector3.one * 12f) }, Sheet, 0, places);
        float pillar = PillarAt(t);
        if (pillar <= 0.001f) return;
        // One in the other: a white heart and a wide shine. They begin below the floor, because the shader is dark at both ends.
        Vector3 aside = stage.position - view.transform.position;
        aside.y = 0f;
        for (int i = 0; i < Pillars; i++)
        {
            pillars[i] = Matrix4x4.TRS(stage.position + Vector3.down * PillarUnder, Quaternion.LookRotation(aside), new Vector3((0.7f + 1.3f * i) * (0.4f + 0.6f * pillar), PillarHigh, 1f));
            bright[i] = pillar * (1f - 0.3f * i);
        }
        white.SetColor(Colour, Color.Lerp(Deep(t), Color.white, 0.7f) * 1.6f);
        block.SetFloatArray(Strength, bright);
        Graphics.RenderMeshInstanced(new RenderParams(white) { rendererShaderUserValue = NightRing.Ritual + 1, camera = view, matProps = block, worldBounds = new Bounds(stage.position + Vector3.up * PillarHigh / 2f, Vector3.one * PillarHigh) }, Sheet, 0, pillars);
    }

    // The lamps go with the stage.
    public void Gone()
    {
        RenderPipelineManager.beginContextRendering -= Take;
        RenderPipelineManager.endContextRendering -= GiveBack;
        if (House.Now != null) Burn(true);
        foreach (Object made in new Object[] { beam, white, Sheet }) Object.Destroy(made);
    }
}
