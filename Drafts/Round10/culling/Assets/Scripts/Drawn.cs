using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Draws no more than the eye can see: of a room behind an open door only what the doorway shows, and a shadow only when it can fall into view.
// Unity itself leaves out what is beside the view.
public class Drawn : MonoBehaviour
{
    const int WarmSize = 256;

    public Room[] Rooms;

    struct Part
    {
        public MeshRenderer Look;
        public bool IsSeen, IsCaster;
    }

    readonly Doorways doorways = new Doorways();
    readonly Plane[] view = new Plane[6];
    readonly List<Light> throwing = new List<Light>();
    Part[][] parts;
    Light[] lamps;

    void Awake()
    {
        parts = Array.ConvertAll(Rooms, room => room == null ? new Part[0] : room.GetComponentsInChildren<MeshRenderer>(true).Where(p => IsStill(p.transform, room)).Select(p => new Part
        {
            Look = p, IsSeen = p.shadowCastingMode != ShadowCastingMode.ShadowsOnly, IsCaster = p.shadowCastingMode != ShadowCastingMode.Off,
        }).ToArray());
        lamps = FindObjectsByType<Light>(FindObjectsInactive.Include);
    }

    // What has a script of its own can be carried away or hidden by it, and a doorway belongs to two rooms.
    static bool IsStill(Transform part, Room room)
    {
        for (; part != room.transform; part = part.parent)
            if (part.name == "Ports" || part.GetComponents<MonoBehaviour>().Any(s => !(s is Flicker))) return false;
        return true;
    }

    void OnEnable() => RenderPipelineManager.beginCameraRendering += Look;

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Look;
        ShowAll();
    }

    void Look(ScriptableRenderContext context, Camera camera)
    {
        // A picture for the album or a mirror is taken from somewhere else.
        if (camera.cameraType != CameraType.Game || camera.targetTexture != null)
        {
            ShowAll();
            return;
        }
        Vector3 eye = camera.transform.position;
        GeometryUtility.CalculateFrustumPlanes(camera, view);
        throwing.Clear();
        foreach (Light lamp in lamps) if (lamp != null && lamp.shadows != LightShadows.None && lamp.isActiveAndEnabled) throwing.Add(lamp);
        for (int i = 0; i < Rooms.Length; i++)
        {
            Room room = Rooms[i];
            if (room == null || !room.IsShown) continue;
            bool isIn = room.Openings.Count == 0 || room.Bounds.Contains(room.transform.InverseTransformPoint(eye));
            doorways.Begin(isIn);
            foreach (Transform port in room.Openings) doorways.Through(eye, port.position, port.right, port.forward);
            foreach (Part part in parts[i])
            {
                if (part.Look == null) continue;
                Bounds bounds = part.Look.bounds;
                Show(part.Look, part.IsSeen && doorways.Shows(bounds) || part.IsCaster && IsThrown(bounds));
            }
        }
    }

    bool IsThrown(Bounds part)
    {
        foreach (Light lamp in throwing) if (lamp.type == LightType.Directional || Doorways.Throws(view, lamp.transform.position, lamp.range, part)) return true;
        return false;
    }

    static void Show(Renderer part, bool isOn)
    {
        if (part.forceRenderingOff == isOn) part.forceRenderingOff = !isOn;
    }

    void ShowAll()
    {
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null || !Rooms[i].IsShown) continue;
            foreach (Part part in parts[i]) if (part.Look != null) Show(part.Look, true);
        }
    }

    // The first time that something is drawn costs far more than the second. So once small, from above, behind the cover of the passage.
    public void Warm(Room room)
    {
        bool wasShown = room.IsShown;
        room.Show(true);
        float round = room.Bounds.extents.magnitude;
        var eye = new GameObject("Warm").AddComponent<Camera>();
        eye.transform.rotation = Quaternion.Euler(50f, 30f, 0f);
        eye.transform.position = room.transform.TransformPoint(room.Bounds.center) - eye.transform.forward * (round + 1f);
        (eye.orthographic, eye.orthographicSize, eye.nearClipPlane, eye.farClipPlane) = (true, round, 0.5f, round * 2f + 2f);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        RenderTexture target = eye.targetTexture = RenderTexture.GetTemporary(WarmSize, WarmSize, 24);
        eye.Render();
        eye.targetTexture = null;
        RenderTexture.ReleaseTemporary(target);
        DestroyImmediate(eye.gameObject);
        room.Show(wasShown);
    }
}
