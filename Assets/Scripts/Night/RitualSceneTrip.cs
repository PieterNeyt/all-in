using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static RitualSceneBeats;

// The trip of the ritual, for everybody who stands in the room: colours, walls that breathe, and above the walls no vault any more but a shaft that has no end.
// It draws with the pass of the trips. Whoever trips by himself is woken for it, see RitualScene.
public class RitualSceneTrip
{
    const int Rings = 14;
    // As TripScreen does it for a calm camera; and how much of it whoever only watches sees.
    const float CalmBend = 0.25f, Watching = 0.8f, RingRadius = 5f, Wide = 6.7f / RingRadius, Foot = 4.4f;
    static readonly string[] Roof = { "Vault", "Ribs" };
    static readonly float[] Much = { 4.3f, 0f, 5.7f, 0.7f, Held, 0.85f, Bursts, 1f, Drops - 0.04f, 1f, Drops + 0.1f, 0f };

    readonly Transform stage;
    readonly Renderer[] roof;
    readonly TripPass pass = new TripPass();
    readonly TripFog fog;
    readonly Mesh ring;
    readonly Matrix4x4[] rings = new Matrix4x4[Rings];
    readonly bool isHim;
    Camera view;
    float now;
    bool isSet;

    public RitualSceneTrip(Transform stage, Room room, GameObject bones, bool isHim)
    {
        (this.stage, this.isHim) = (stage, isHim);
        // Spread makes more parts with the same name.
        roof = room.GetComponentsInChildren<MeshRenderer>(true).Where(part => Array.IndexOf(Roof, part.name) >= 0).ToArray();
        if (roof.Length == 0) throw new InvalidOperationException($"{room.Name} has no part {string.Join(" or ", Roof)}.");
        ring = bones.transform.Find("Ring").GetComponent<MeshFilter>().sharedMesh;
        fog = new TripFog(TripSkins.Now.Clay);
        RenderPipelineManager.beginCameraRendering += Before;
    }

    static bool IsOpen(float t) => t >= Held && t < Drops;

    // View is null for whoever is not in the room.
    public void Show(Camera view, float t)
    {
        (this.view, now) = (view, t);
        bool isShown = House.Now.Rooms[NightRing.Ritual].IsShown, isOpen = view != null && IsOpen(t);
        foreach (Renderer part in roof) part.forceRenderingOff = isOpen || !isShown;
        if (!isOpen) return;
        fog.Draw(view, t);
        Transform room = House.Now.Rooms[NightRing.Ritual].transform;
        for (int i = 0; i < Rings; i++)
        {
            // Further apart and further turned the higher they are, and all of them go up.
            float k = i + Mathf.Repeat(t * 0.7f, 1f), high = Foot + 1.15f * k + 0.13f * k * k;
            rings[i] = Matrix4x4.TRS(new Vector3(stage.position.x, room.position.y + high, stage.position.z), room.rotation * Quaternion.Euler(0f, 5f * k * Mathf.Sin(t * 0.5f) + (i % 2 == 0 ? 9f : -9f) * (t - Held), 0f), Vector3.one * Wide * (1f - 0.012f * k));
        }
        Graphics.RenderMeshInstanced(new RenderParams(TripSkins.Now.Clay) { rendererShaderUserValue = NightRing.Ritual + 1, camera = view, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(stage.position + Vector3.up * 15f, Vector3.one * 60f) }, ring, 0, rings);
    }

    TripLook Look()
    {
        float much = FilmTrack.At(Much, now) * (isHim ? 1f : Watching), loose = Mathf.InverseLerp(0.25f, 1f, much), bends = Settings.CalmCamera.IsOn ? CalmBend : 1f;
        return new TripLook { Breath = 0.2f * much * bends, Melt = 0.38f * much * much * bends, Color = Mathf.Sqrt(much), Trails = 0.85f * loose, Split = loose, Swirl = Settings.CalmCamera.IsOn ? 0f : loose * loose };
    }

    void Before(ScriptableRenderContext _, Camera camera)
    {
        if (view != null && camera == view && FilmTrack.At(Much, now) > 0f)
        {
            pass.Prepare(camera, Look(), now, Time.deltaTime);
            isSet = true;
        }
        else if (isSet)
        {
            TripPass.Sober();
            isSet = false;
        }
    }

    public void Gone()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        pass.Dispose();
        fog.Gone();
        bool isShown = House.Now != null && House.Now.Rooms[NightRing.Ritual].IsShown;
        foreach (Renderer part in roof) if (part != null) part.forceRenderingOff = !isShown;
    }
}
