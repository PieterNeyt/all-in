using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Behind the cover of a scene change: draws every room, all loot, the demon and the goggles once, small and out of sight, so that nothing is seen for the first time while somebody plays.
// A graphics card makes what it needs for a thing when that is drawn for the first time, and that takes long.
public class Warmup : MonoBehaviour
{
    const int Wide = 320, High = 180;
    // Far from every room (House parks them from 1000 down), and how much of a room lies between its two views.
    const float Below = 900f, Apart = 0.84f, LampReach = 40f;
    static readonly HashSet<int> ready = new HashSet<int>();

    // Sees every room whole (House.Cut). Null when nothing is being drawn.
    public static Camera Eye { get; private set; }
    // Of the last time, for whoever measures.
    public static string Last { get; private set; } = "never";

    RenderTexture picture;
    readonly Light[] lamps = new Light[2];
    int before;

    // Run it with MoveNext, one step each frame, until it ends or most seconds are over. A scene without the castle of the nights has nothing to do.
    public static IEnumerator Run(float most)
    {
        if (House.Now == null) yield break;
        // Everybody in the new scene has had his Start.
        yield return null;
        int own = QualitySettings.GetQualityLevel(), done = 0;
        // The levels that AutoQuality can still go down to come after the own one.
        int last = !Application.isEditor && Settings.Quality.MayLower ? 0 : own;
        float begun = Time.realtimeSinceStartup, longest = 0f;
        bool isCut = false;
        Warmup warmup = null;
        for (int level = own; level >= last && !isCut; level--)
        {
            if (ready.Contains(level)) continue;
            if (warmup == null) warmup = Make(own);
            Settings.SetLevel(level);
            foreach (Action step in warmup.Steps())
            {
                isCut = Time.realtimeSinceStartup - begun > most;
                if (isCut) break;
                float from = Time.realtimeSinceStartup;
                step();
                done++;
                yield return null;
                longest = Mathf.Max(longest, Time.realtimeSinceStartup - from);
            }
            if (!isCut) ready.Add(level);
        }
        if (warmup == null) yield break;
        Destroy(warmup.gameObject);
        // Destroy waits for the end of the frame, and the level has to be right in it.
        Settings.SetLevel(own);
        Last = $"{done} steps in {(Time.realtimeSinceStartup - begun) * 1000f:0} ms, longest {longest * 1000f:0} ms, ready: {string.Join(" ", ready.OrderByDescending(l => l).Select(l => QualitySettings.names[l]))}{(isCut ? ", CUT SHORT" : "")}";
        Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, null, "Warm-up: {0}", Last);
    }

    // Also draws again what was ready. For a test.
    public static void Forget() => ready.Clear();

    static Warmup Make(int level)
    {
        var made = new GameObject("Warm-up").AddComponent<Warmup>();
        made.before = level;
        // The same kind of picture as that of the player (MakeRenderTextureGraphicsFormat of URP), because what the card makes belongs to one kind.
        made.picture = new RenderTexture(Wide, High, GraphicsFormat.B10G11R11_UFloatPack32, SystemInfo.GetGraphicsFormat(DefaultFormat.DepthStencil));
        Camera view = Crew.Now.View;
        Eye = new GameObject("Eye").AddComponent<Camera>();
        Eye.transform.SetParent(made.transform, false);
        Eye.CopyFrom(view);
        (Eye.enabled, Eye.targetTexture, Eye.fieldOfView) = (false, made.picture, 95f);
        UniversalAdditionalCameraData own = view.GetUniversalAdditionalCameraData(), data = Eye.GetUniversalAdditionalCameraData();
        (data.renderPostProcessing, data.antialiasing, data.antialiasingQuality, data.renderShadows) = (own.renderPostProcessing, own.antialiasing, own.antialiasingQuality, own.renderShadows);
        (data.requiresDepthOption, data.requiresColorOption, data.dithering, data.stopNaN) = (own.requiresDepthOption, own.requiresColorOption, own.dithering, own.stopNaN);
        (data.volumeLayerMask, data.volumeTrigger, data.taaSettings) = (own.volumeLayerMask, own.volumeTrigger, own.taaSettings);
        for (int i = 0; i < made.lamps.Length; i++)
        {
            Light lamp = made.lamps[i] = new GameObject("Lamp").AddComponent<Light>();
            lamp.transform.SetParent(made.transform, false);
            (lamp.type, lamp.range, lamp.spotAngle, lamp.intensity, lamp.shadows) = (i == 0 ? LightType.Spot : LightType.Point, LampReach, 110f, 5f, LightShadows.Soft);
        }
        return made;
    }

    // Also when the scene goes away in the middle of it.
    void OnDestroy()
    {
        Eye = null;
        picture.Release();
        Destroy(picture);
        Settings.SetLevel(before);
    }

    IEnumerable<Action> Steps()
    {
        for (int i = 0; i < House.Now.Rooms.Length; i++)
        {
            Room room = House.Now.Rooms[i];
            if (room != null) yield return () => DrawRoom(room);
        }
        yield return DrawLoot;
        yield return DrawDemon;
        yield return DrawGoggles;
    }

    // Everything within one call, so that nobody else ever finds a room shown that is not.
    void DrawRoom(Room room)
    {
        bool isShown = room.IsShown, hasMirror = House.Now.Mirror.enabled;
        Vector3 size = room.Bounds.size, middle = room.transform.TransformPoint(room.Bounds.center);
        Vector3 aside = room.transform.TransformVector(size.x > size.z ? Vector3.right * size.x : Vector3.forward * size.z) * (Apart / 2f);
        try
        {
            room.Show(true);
            if (room == House.Now.Rooms[NightRing.Hall]) House.Now.Mirror.enabled = true;
            foreach (ChairCrowd crowd in room.GetComponentsInChildren<ChairCrowd>()) crowd.Draw();
            // Lamps with a shadow and lamps without are two different things to make.
            Draw(middle + aside, middle, true);
            Draw(middle - aside, middle, true);
            Draw(middle + aside, middle, false);
        }
        finally
        {
            room.Show(isShown);
            House.Now.Mirror.enabled = hasMirror;
        }
    }

    void DrawLoot()
    {
        const int row = 9;
        const float apart = 0.9f;
        Vector3 middle = Vector3.down * Below;
        GameObject[] models = Bags.Now.Models.Where(m => m != null).ToArray();
        GameObject[] made = models.Select((model, i) => Instantiate(model, middle + new Vector3((i % row - row / 2) * apart, (i / row - models.Length / row / 2f) * apart, 0f), Quaternion.identity, transform)).ToArray();
        Draw(middle + Vector3.back * 4f, middle, true);
        Draw(middle + Vector3.back * 4f, middle, false);
        foreach (GameObject thing in made)
        {
            thing.SetActive(false);
            Destroy(thing);
        }
    }

    // In all his shapes, with the mouth open, and with the lamp of the scare.
    void DrawDemon()
    {
        DemonLook him = House.Now.Him;
        // He walks here already: somebody came in during the night.
        if (him.gameObject.activeSelf) return;
        (Vector3 at, Quaternion turn) = (him.transform.position, him.transform.rotation);
        Vector3 feet = Vector3.down * Below, face = feet + Vector3.up * 1.6f;
        Renderer[] parts = him.GetComponentsInChildren<Renderer>(true);
        bool[] wereOff = Array.ConvertAll(parts, p => p.forceRenderingOff);
        try
        {
            foreach (Renderer part in parts) part.forceRenderingOff = false;
            him.transform.SetPositionAndRotation(feet, Quaternion.identity);
            him.gameObject.SetActive(true);
            him.Lamp.enabled = true;
            him.Lamp.transform.position = face + Vector3.forward * 0.6f;
            foreach (float stage in DemonPart.Stages)
            {
                foreach (DemonPart part in him.Parts) part.Show(stage, 0.5f);
                foreach (DemonJoint joint in him.Joints) joint.Show(stage);
                Draw(face + Vector3.forward * 1.8f, face, true);
            }
            Draw(face + Vector3.forward * 1.8f, face, false);
        }
        finally
        {
            him.Lamp.enabled = false;
            him.gameObject.SetActive(false);
            for (int i = 0; i < parts.Length; i++) parts[i].forceRenderingOff = wereOff[i];
            him.transform.SetPositionAndRotation(at, turn);
        }
    }

    void DrawGoggles()
    {
        var thermal = new GameObject("Goggles").AddComponent<UnityEngine.Rendering.Volume>();
        thermal.transform.SetParent(transform, false);
        (thermal.isGlobal, thermal.priority, thermal.sharedProfile) = (true, 1000f, Tools.Now.Thermal);
        Room home = House.Now.Rooms[NightRing.Bedroom];
        Vector3 middle = home.transform.TransformPoint(home.Bounds.center);
        Draw(middle, middle + Vector3.forward, true);
        thermal.enabled = false;
    }

    void Draw(Vector3 from, Vector3 to, bool hasShadows)
    {
        Eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        lamps[0].transform.SetPositionAndRotation(from, Eye.transform.rotation);
        lamps[1].transform.position = to;
        foreach (Light lamp in lamps) lamp.shadows = hasShadows ? LightShadows.Soft : LightShadows.None;
        Eye.Render();
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        ready.Clear();
        Eye = null;
    }
}
