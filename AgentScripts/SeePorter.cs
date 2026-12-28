using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Without playing: goes through every way the porter comes, waits, takes, gives and goes, measures what goes through what, and takes pictures.
// unity command script run --file AgentScripts/SeePorter.cs --entry SeePorter.Run --args '[true]' (pictures or not). Temp/Shots/moves.txt and moves_*.png
public static class SeePorter
{
    // Metres that count.
    const float Deep = 0.012f, Step = 1f / 15f;

    static readonly (string name, Vector3 middle, Vector3 half)[] Boxes =
    {
        ("desk top", new Vector3(0f, 1.0f, 0f), new Vector3(1.55f, 0.05f, 0.43f)), ("desk front", new Vector3(0f, 0.53f, 0.27f), new Vector3(1.42f, 0.44f, 0.04f)),
        ("drawers", new Vector3(-1f, 0.5f, -0.1f), new Vector3(0.31f, 0.41f, 0.27f)), ("drawers", new Vector3(1f, 0.5f, -0.1f), new Vector3(0.31f, 0.41f, 0.27f)),
        ("book", new Vector3(0.35f, 1.08f, 0.14f), new Vector3(0.23f, 0.034f, 0.17f)), ("bell", new Vector3(0.8f, 1.09f, 0.2f), new Vector3(0.05f, 0.04f, 0.05f)),
    };

    static Transform own, figure;
    static PorterBody body;
    static PorterMoves moves;
    static Camera view;
    static SphereCollider point;
    static readonly Dictionary<string, (Transform part, Vector3[] places)> parts = new Dictionary<string, (Transform, Vector3[])>();
    static readonly Dictionary<string, (float deep, float at)> worst = new Dictionary<string, (float, float)>();
    static MeshCollider face, chest;
    static bool shoots;
    static int shots;

    public static string Run(bool withPictures)
    {
        shoots = withPictures;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Build();
        var told = new List<string>();
        void Try(string name, float from, float to, float[] shotsAt, Action<float> set)
        {
            Fresh();
            worst.Clear();
            int next = 0;
            for (float t = from; t <= to; t += Step)
            {
                set(t);
                moves.Now = t;
                moves.Pose(Step);
                Measure(t);
                if (shoots && next < shotsAt.Length && t >= shotsAt[next]) Shoot($"{name} {shotsAt[next++]:0.0}");
            }
            told.Add($"{name}: {(worst.Count == 0 ? "free" : string.Join("; ", worst.OrderByDescending(w => w.Value.deep).Select(w => $"{w.Key} {w.Value.deep * 100f:0.0} cm at {w.Value.at:0.0}")))}");
        }
        for (int i = 0; i < PorterMoves.Comings; i++) { int way = i; Try($"comes {i}", 0f, 4.4f, new[] { 1.1f, 1.7f, 2.4f, 2.9f, 3.6f }, t => (moves.Visit, moves.IsHere, moves.Since) = (way, true, t)); }
        for (int i = 0; i < PorterMoves.Goings; i++) { int way = i; Try($"goes {i}", 0f, 3.4f, new[] { 0.6f, 1.3f, 2f }, t => (moves.Visit, moves.IsHere, moves.Since) = (way * 2, false, t)); }
        Try("points", 0f, 4.5f, new[] { 2f }, t => (moves.SinceTold, moves.Since) = (t, 20f));
        // Slots of five seconds, long enough to see all six.
        Try("waits", 0f, 60f, Enumerable.Range(0, 12).Select(i => i * 5f + 2.6f).ToArray(), t => moves.Since = 20f);
        for (int i = 0; i < PorterMoves.Takings; i++) { int way = i; Try($"wants {i}", 0f, 3f, new[] { 1.5f }, t => (moves.Paid, moves.Since, moves.Wants) = (way, 20f, Mathf.Min(1f, t * 1.8f))); }
        for (int i = 0; i < PorterMoves.Takings; i++)
            foreach (ChoreGift gift in (ChoreGift[])Enum.GetValues(typeof(ChoreGift)))
            {
                if (gift == ChoreGift.Thing) continue;
                int way = i;
                float looks = PorterMoves.LooksUntil(way), below = PorterMoves.BelowAt(way);
                float[] at = i == 0 ? new[] { looks, below - 1.3f, PorterMoves.GivenAt(way) } : gift == ChoreGift.Part ? new[] { looks - 0.6f, below - 1.3f } : new float[0];
                Try($"takes {i} gives {gift}", 0f, PorterMoves.RestedAt(way) + 0.6f, at, t => (moves.Paid, moves.Gift, moves.Since, moves.SincePaid, moves.Wants) = (way, gift, 20f, t, Mathf.Clamp01(1f - (t - PorterMoves.RestedAt(way)) * 1.8f)));
            }
        File.WriteAllLines("Temp/Shots/moves.txt", told);
        return "\n" + string.Join("\n", told);
    }

    static void Fresh()
    {
        moves = new PorterMoves(body) { Case = LuggageKinds.All[4], From = new Vector3(-0.4f, 1.15f, 1.1f), IsHere = true, Since = 20f, Eye = own.TransformPoint(new Vector3(0.3f, 1.55f, 1.5f)) };
    }

    static Transform Put(string model, Vector3 at, float turn, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.FindAssets($"\"{model}\" t:Prefab").Select(AssetDatabase.GUIDToAssetPath).First(p => Path.GetFileNameWithoutExtension(p) == model));
        Transform one = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        one.SetParent(parent, false);
        one.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        return one;
    }

    static void Build()
    {
        own = new GameObject("Own").transform;
        Put("Reception desk", Vector3.zero, 0f, own);
        Put("Desk bell", new Vector3(0.8f, 1.05f, 0.2f), 0f, own);
        figure = Put(PorterKeys.Name, new Vector3(0f, 0f, -0.85f), 0f, own);
        body = new PorterBody(figure);
        parts.Clear();
        foreach (MeshFilter one in figure.GetComponentsInChildren<MeshFilter>())
        {
            string name = one.name;
            Transform named = one.transform;
            while (named != figure && !(named.name.StartsWith("Hand") || named.name.StartsWith("Lower arm") || named.name.StartsWith("Upper arm") || named.name is "Face" or "Chest" or "Neck" or "Hips")) named = named.parent;
            if (named == figure || parts.ContainsKey(named.name)) continue;
            Vector3[] all = one.sharedMesh.vertices;
            parts[named.name] = (one.transform, all.Where((_, i) => i % 5 == 0).ToArray());
            if (named.name is not ("Face" or "Chest")) continue;
            var hull = one.gameObject.AddComponent<MeshCollider>();
            (hull.sharedMesh, hull.convex) = (one.sharedMesh, true);
            if (named.name == "Face") face = hull;
            else chest = hull;
        }
        point = new GameObject("Point").AddComponent<SphereCollider>();
        point.radius = 0.001f;
        view = new GameObject("View").AddComponent<Camera>();
        view.transform.SetPositionAndRotation(new Vector3(0.75f, 1.75f, 2.1f), Quaternion.LookRotation(new Vector3(-0.75f, -0.2f, -2.75f)));
        (view.fieldOfView, view.clearFlags, view.backgroundColor) = (52f, CameraClearFlags.SolidColor, new Color(0.12f, 0.12f, 0.14f));
        foreach ((Vector3 way, float much) in new[] { (new Vector3(-0.5f, -0.8f, -0.6f), 1.6f), (new Vector3(0.8f, -0.2f, -0.4f), 0.7f) })
        {
            var light = new GameObject("Light").AddComponent<Light>();
            (light.type, light.intensity, light.shadows) = (LightType.Directional, much, LightShadows.Soft);
            light.transform.rotation = Quaternion.LookRotation(way);
        }
        (RenderSettings.ambientMode, RenderSettings.ambientLight) = (UnityEngine.Rendering.AmbientMode.Flat, new Color(0.3f, 0.3f, 0.33f));
        Directory.CreateDirectory("Temp/Shots");
        foreach (string old in Directory.GetFiles("Temp/Shots", "moves_*.png")) File.Delete(old);
        shots = 0;
    }

    static void Note(string what, float deep, float at)
    {
        if (deep > Deep && (!worst.TryGetValue(what, out var before) || before.deep < deep)) worst[what] = (deep, at);
    }

    static void Measure(float at)
    {
        foreach (var one in parts)
        {
            bool isArm = one.Key.StartsWith("Hand") || one.Key.StartsWith("Lower arm");
            foreach (Vector3 place in one.Value.places)
            {
                Vector3 world = one.Value.part.TransformPoint(place), here = own.InverseTransformPoint(world);
                foreach (var box in Boxes)
                {
                    Vector3 off = here - box.middle, left = box.half - new Vector3(Mathf.Abs(off.x), Mathf.Abs(off.y), Mathf.Abs(off.z));
                    if (left.x > 0f && left.y > 0f && left.z > 0f) Note($"{one.Key} in {box.name}", Mathf.Min(left.x, Mathf.Min(left.y, left.z)), at);
                }
                if (!isArm) continue;
                In(face, "the head");
                if (one.Key.StartsWith("Hand") || here.y < chest.bounds.max.y) In(chest, "the chest");
                void In(MeshCollider hull, string name)
                {
                    if ((world - hull.transform.TransformPoint(hull.sharedMesh.bounds.center)).sqrMagnitude > 0.2f) return;
                    if (Physics.ComputePenetration(point, world, Quaternion.identity, hull, hull.transform.position, hull.transform.rotation, out _, out float deep)) Note($"{one.Key} in {name}", deep, at);
                }
            }
        }
    }

    static void Shoot(string name)
    {
        var target = new RenderTexture(560, 420, 24);
        view.targetTexture = target;
        view.Render();
        RenderTexture.active = target;
        var picture = new Texture2D(560, 420, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0f, 0f, 560f, 420f), 0, 0);
        File.WriteAllBytes($"Temp/Shots/moves_{shots++:00}_{name.Replace(' ', '_').Replace(',', '.')}.png", picture.EncodeToPNG());
        (view.targetTexture, RenderTexture.active) = (null, null);
        UnityEngine.Object.DestroyImmediate(target);
        UnityEngine.Object.DestroyImmediate(picture);
    }
}
