using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Puts the finale together and takes pictures of it without Play Mode.
public static class TripFinaleSetup
{
    public const string Path = "Assets/Models/Finale.prefab";
    // The first mesh gets the name of the file from Unity.
    const string MeshName = "Finale meshes", MeshPath = "Assets/Models/" + MeshName + ".asset";
    const float Scale = TripFinale.Scale, FarScale = TripFinale.FarScale, TableHigh = 0.75f;

    // By number, as Room.Name says it.
    static readonly string[] RoomNames = { "Hall", "Bedroom", "Arched corridor", "Library", "Shrinking corridor", "BathHouse", "Chair room", null, "Clock room", "Portrait gallery", "Crypt", TripRoom, "Dining hall", "Witch room" };
    const string TripRoom = "Drug room";

    // The object for the scene, everything connected.
    public static TripFinale Build()
    {
        var root = new GameObject("Finale");
        var finale = root.AddComponent<TripFinale>();
        Transform world = finale.World = new GameObject("World").transform;
        world.SetParent(root.transform, false);

        Transform castle = Put("Doll castle", world, 1f, Vector3.zero), nursery = Put("Nursery", world, Scale, Vector3.up * (-TableHigh * Scale));
        (finale.Lid, finale.NurseryLid, finale.Empty) = (Child(castle, "Lid"), Child(nursery, "Lid"), Child(nursery, "Empty place"));
        finale.Places = new TripFinale.Place[NightRing.Most];
        for (int i = 0; i < NightRing.Most; i++)
        {
            Transform room = castle.Find("Room " + i);
            if (room == null) continue;
            Renderer[] walls = Child(room, "Walls").GetComponentsInChildren<Renderer>();
            Bounds bounds = walls[0].bounds;
            foreach (Renderer wall in walls) bounds.Encapsulate(wall.bounds);
            Transform above = Child(finale.Lid, "Above " + i);
            var own = new List<GameObject> { Child(room, "Walls").gameObject, Child(room, "Wood").gameObject, Child(room, "Things").gameObject };
            own.Add(Child(above, "Inside").gameObject);
            finale.Places[i] = new TripFinale.Place { Name = RoomNames[i], Room = room, Things = Child(room, "Things"), Walls = bounds, Saw = DollCastle.OpenOf(i), Own = own.ToArray(), Cap = Child(room, "Cap").gameObject, LowCap = i == NightRing.Hall ? Child(room, "Low cap").gameObject : null };
        }
        // The witch room lies below the hall, where a dollhouse has nothing. Whoever is there is taken out of a pit, and the hall over it is away for as long.
        Transform below = new GameObject("Room " + NightRing.Ritual).transform;
        below.SetParent(castle.Find("Room " + NightRing.Hall), false);
        below.localPosition = new Vector3(0f, -RitualRoom.Deep, Hall.LowPort - RitualStair.Port);
        var nothing = new GameObject("Cap");
        nothing.transform.SetParent(below, false);
        finale.Places[NightRing.Ritual] = new TripFinale.Place
        {
            Name = RoomNames[NightRing.Ritual], Room = below, Things = below, Saw = RitualRoom.Spring, Own = finale.Places[NightRing.Hall].Own, Cap = nothing,
            Walls = new Bounds(below.TransformPoint(RitualRoom.Middle + Vector3.up * (RitualRoom.Spring / 2f)), new Vector3(2f * RitualRoom.Far, RitualRoom.Spring, 2f * RitualRoom.Far)),
        };
        (finale.Host, finale.FarHost) = (Put("Giant host", world, Scale, Vector3.zero).GetComponent<Giant>(), Put("Giant host", world, FarScale, Vector3.zero).GetComponent<Giant>());
        (finale.Left, finale.Right) = (Put("Giant hand L", world, Scale, Vector3.zero).GetComponent<GiantHand>(), Put("Giant hand R", world, Scale, Vector3.zero).GetComponent<GiantHand>());
        finale.FarHost.name = "Far host";
        (finale.FarLeft, finale.FarRight) = (Put("Giant hand L", world, FarScale, Vector3.zero).GetComponent<GiantHand>(), Put("Giant hand R", world, FarScale, Vector3.zero).GetComponent<GiantHand>());
        (finale.FarLeft.name, finale.FarRight.name) = ("Far hand L", "Far hand R");
        // What is as large as the sky throws no shadow on a picture of 100 m, and neither does the furniture of a room you are not in.
        var still = new List<Renderer>(finale.FarHost.GetComponentsInChildren<Renderer>(true));
        foreach (GiantHand hand in new[] { finale.FarLeft, finale.FarRight }) still.AddRange(hand.GetComponentsInChildren<Renderer>(true));
        foreach (TripFinale.Place place in finale.Places) if (place.Room != null) still.AddRange(place.Things.GetComponentsInChildren<Renderer>(true));
        still.AddRange(nursery.GetComponentsInChildren<Renderer>(true).Where(r => !r.transform.IsChildOf(finale.NurseryLid)));
        foreach (Renderer part in still) part.shadowCastingMode = ShadowCastingMode.Off;

        finale.Sun = Lamp(world, "Sun", LightType.Directional, Color.white, 0f, new Vector3(0.55f, -0.8f, -0.12f));
        finale.Sun.shadows = LightShadows.Soft;
        finale.Edge = Lamp(world, "Edge", LightType.Directional, new Color(0.45f, 0.6f, 1f), 0f, new Vector3(0.8f, -0.35f, 0.5f));
        finale.Candle = Lamp(world, "Candle", LightType.Point, new Color(1f, 0.6f, 0.28f), 12f, Vector3.down);
        finale.Gap = Lamp(world, "Gap", LightType.Spot, new Color(1f, 0.82f, 0.55f), 22f, Vector3.down);
        (finale.Gap.spotAngle, finale.Gap.innerSpotAngle) = (125f, 60f);
        finale.Low = Lamp(world, "Low", LightType.Spot, new Color(1f, 0.7f, 0.42f), 90f, Vector3.up);
        (finale.Low.spotAngle, finale.Low.innerSpotAngle) = (70f, 30f);

        Meshes(finale);
        finale.Clay = Model.Clay();
        (finale.Cloud, finale.Beam) = (Haze("Finale cloud", new Color(0.075f, 0.062f, 0.048f), 0.45f, 0f), Haze("Finale beam", new Color(0.5f, 0.38f, 0.22f), 0f, 1f));
        world.gameObject.SetActive(false);
        return finale;
    }

    public static GameObject Save()
    {
        GameObject made = Build().gameObject;
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(made, Path);
        Object.DestroyImmediate(made);
        return prefab;
    }

    static Transform Put(string name, Transform parent, float scale, Vector3 place)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.prefab");
        if (prefab == null) throw new InvalidOperationException($"There is no {name}.prefab in Assets/Models yet.");
        var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        made.transform.localScale = Vector3.one * scale;
        made.transform.localPosition = place;
        return made.transform;
    }

    static Transform Child(Transform parent, string name)
    {
        Transform found = Array.Find(parent.GetComponentsInChildren<Transform>(true), t => t.name == name);
        if (found == null) throw new InvalidOperationException($"{parent.name} has no {name}.");
        return found;
    }

    static Light Lamp(Transform world, string name, LightType type, Color color, float range, Vector3 way)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(world, false);
        lamp.transform.localRotation = Quaternion.LookRotation(way);
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (type, color, Mathf.Max(1f, range), 0f, LightShadows.None);
        return lamp;
    }

    static Material Haze(string name, Color color, float thick, float beam)
    {
        string path = $"Assets/Models/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("All In/Haze")) { enableInstancing = true }, path);
        material.SetColor("_Color", color);
        material.SetFloat("_Thick", thick);
        material.SetFloat("_Beam", beam);
        EditorUtility.SetDirty(material);
        return material;
    }

    static void Meshes(TripFinale finale)
    {
        // Broken plaster, and wood that tore along its grain.
        var chunk = new Sculpt();
        Facets(chunk, Paint.Of("#8a8172", 0.08f), new[] { new Vector3(-0.5f, -0.32f, -0.4f), new Vector3(0.46f, -0.4f, -0.3f), new Vector3(0.38f, -0.3f, 0.5f), new Vector3(-0.42f, -0.36f, 0.34f), new Vector3(-0.3f, 0.36f, -0.26f), new Vector3(0.24f, 0.4f, -0.4f), new Vector3(0.44f, 0.24f, 0.28f), new Vector3(-0.36f, 0.3f, 0.42f) });
        var splinter = new Sculpt();
        Facets(splinter, Paint.Of("#6b4a2c", 0.12f), new[] { new Vector3(-0.05f, -0.02f, -0.5f), new Vector3(0.045f, -0.025f, -0.36f), new Vector3(0.02f, -0.015f, 0.5f), new Vector3(-0.035f, -0.02f, 0.3f), new Vector3(-0.04f, 0.022f, -0.42f), new Vector3(0.05f, 0.02f, -0.46f), new Vector3(0.03f, 0.012f, 0.36f), new Vector3(-0.02f, 0.016f, 0.46f) });
        var sheet = new Mesh { name = "Sheet", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
        (finale.Chunk, finale.Splinter, finale.Sheet) = (Keep(chunk.ToMesh(MeshName)), Keep(splinter.ToMesh("Splinter")), Keep(sheet));
        AssetDatabase.SaveAssets();
    }

    // Into the mesh that is there already, because another scene can hold it.
    static Mesh Keep(Mesh made)
    {
        Mesh kept = AssetDatabase.LoadAllAssetsAtPath(MeshPath).OfType<Mesh>().FirstOrDefault(m => m.name == made.name);
        if (kept != null)
        {
            EditorUtility.CopySerialized(made, kept);
            Object.DestroyImmediate(made);
            return kept;
        }
        if (AssetDatabase.LoadMainAssetAtPath(MeshPath) == null) AssetDatabase.CreateAsset(made, MeshPath);
        else AssetDatabase.AddObjectToAsset(made, MeshPath);
        return made;
    }

    // Two finales one after the other: the first must still have everything.
    public static string BuildTwice()
    {
        TripFinale first = Build(), second = Build();
        bool isWhole = first.Chunk != null && first.Splinter != null && first.Sheet != null && first.Cloud != null && first.Beam != null, isSame = first.Splinter == second.Splinter && first.Cloud == second.Cloud;
        Object.DestroyImmediate(first.gameObject);
        Object.DestroyImmediate(second.gameObject);
        return isWhole && isSame ? "Twice is good" : "TWICE IS WRONG";
    }

    // A box with eight corners anywhere, every side flat.
    static void Facets(Sculpt sculpt, Paint paint, Vector3[] corners)
    {
        foreach (int[] side in new[] { new[] { 0, 1, 2, 3 }, new[] { 4, 5, 6, 7 }, new[] { 0, 1, 5, 4 }, new[] { 1, 2, 6, 5 }, new[] { 2, 3, 7, 6 }, new[] { 3, 0, 4, 7 } })
            foreach (int[] three in new[] { new[] { 0, 1, 2 }, new[] { 0, 2, 3 } })
            {
                Vector3 a = corners[side[three[0]]], b = corners[side[three[1]]], c = corners[side[three[2]]], normal = Vector3.Cross(b - a, c - a).normalized;
                if (Vector3.Dot(normal, a + b + c) < 0f) normal = -normal;
                sculpt.Triangle(sculpt.Add(a, normal, paint), sculpt.Add(b, normal, paint), sculpt.Add(c, normal, paint));
            }
    }

    // ---- Counting, and pictures without Play Mode ----

    static readonly string[] Friends = { "2 The big one", "1 The IT nerd", "3 The tiny tourist", "4 The gym bro" };
    // The graphics chip is weak and Windows stops a frame that takes long: never go on after one that was slow.
    const float SlowestPicture = 0.7f;

    // The finale with friends in it, ready to be moved to any second. Gone with Dispose.
    class Stage : IDisposable
    {
        public readonly TripFinale Finale;
        public readonly Tripping Trip;
        public readonly List<Transform> People = new List<Transform>();
        readonly List<Object> made = new List<Object>();
        readonly Air air;
        readonly Room real;
        readonly int room;
        readonly int[] rooms;
        readonly Vector3 feet;
        readonly float turn, up;

        public T Keep<T>(T thing) where T : Object
        {
            made.Add(thing);
            return thing;
        }

        // Up: how far you look up when it begins.
        public Stage(int room, Vector3 feet, float turn, float up)
        {
            (this.room, this.feet, this.turn, this.up) = (room, feet, turn, up);
            Finale = Build();
            Keep(Finale.gameObject);
            var night = Keep(new GameObject("Night")).AddComponent<Light>();
            (night.type, night.intensity) = (LightType.Directional, 0f);
            air = Keep(new GameObject("Air")).AddComponent<Air>();
            (air.Sun, air.Indoors) = (night, true);
            // The real room, as TripTry and House mark it.
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{RoomNames[room]}.prefab");
            real = Keep((GameObject)PrefabUtility.InstantiatePrefab(prefab)).GetComponent<Room>();
            House.Mark(real, room);
            var planes = new Vector4[(NightRing.Most + 1) * Sightlines.PerRoom];
            Sightlines.All(planes, 0, planes.Length);
            Shader.SetGlobalVectorArray("_DoorwaySides", planes);
            Shader.SetGlobalFloatArray("_DoorwayLights", Enumerable.Repeat(65535f, NightRing.Most + 1).ToArray());
            Trip = Keep(new GameObject("Tripping")).AddComponent<Tripping>();
            foreach (string friend in Friends)
            {
                Transform person = Keep((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{friend}.prefab"))).transform;
                person.position = Vector3.up * 5000f;
                People.Add(person);
            }
            rooms = Enumerable.Range(0, NightRing.Most).Where(i => i != room && Finale.Places[i].Room != null).ToArray();
        }

        // Everything as it is at this second, seen through a new camera. Turned: somebody who keeps pushing the mouse, degrees a second.
        public Camera At(float seconds, RenderTexture target, Vector2 turned)
        {
            var view = Keep(new GameObject("Shot view")).AddComponent<Camera>();
            view.enabled = false;
            (view.fieldOfView, view.nearClipPlane, view.farClipPlane, view.targetTexture) = (68f, 0.05f, 60f, target);
            view.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            view.transform.SetPositionAndRotation(feet + Vector3.up * 1.62f, Quaternion.Euler(-up, turn, 0f));
            Trip.View = view;
            Finale.Set(Trip, air, real, new RoomSpot(room, feet, turn), Vector3.up * 1.62f);
            // You and one friend stand in the room itself.
            People[0].SetPositionAndRotation(feet, Quaternion.Euler(0f, turn, 0f));
            People[1].SetPositionAndRotation(feet + new Vector3(1.4f, 0f, 1.2f), Quaternion.Euler(0f, turn + 200f, 0f));
            for (int k = 2; k < People.Count; k++)
            {
                int one = k;
                Finale.Add(new FinaleFolk(People[k], Child(People[k], "Head")), () => new RoomSpot(rooms[one * 2 % rooms.Length], new Vector3(0.6f * one, 0f, 0.4f), 70f * one));
            }
            // Everything before it, because the look follows.
            const float step = 1f / 30f;
            for (float t = 0f; t < seconds; t += step) Finale.Move(Trip, t, step, turned * step);
            Finale.Move(Trip, seconds, 0f, Vector2.zero);
            // The eyes jump by the clock, which stands still here.
            foreach (Giant giant in new[] { Finale.Host, Finale.FarHost }) if (giant.gameObject.activeInHierarchy) typeof(Giant).GetMethod("Settle")?.Invoke(giant, null);
            return view;
        }

        // Hands everything to the camera for its next picture.
        public void Draw(float seconds, Camera view)
        {
            Finale.Film(Trip, seconds, 0f, Vector2.zero);
            // In Play Mode the dolls do this themselves.
            foreach (MonoBehaviour shelf in Finale.World.GetComponentsInChildren<MonoBehaviour>()) if (shelf.GetType().Name == "DollShelf") shelf.GetType().GetMethod("Draw").Invoke(shelf, new object[] { view.transform.position });
        }

        public void Dispose()
        {
            foreach (Object thing in made) if (thing != null) Object.DestroyImmediate(thing);
        }
    }

    static long Triangles(Mesh mesh)
    {
        long count = 0;
        for (int i = 0; i < mesh.subMeshCount; i++) count += mesh.GetLod(i, 0).indexCount / 3;
        return count;
    }

    static Mesh MeshOf(Renderer part) => part is SkinnedMeshRenderer skin ? skin.sharedMesh : part.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;

    // What the graphics chip would get at these seconds. Draws nothing.
    public static string Count(params float[] seconds)
    {
        var lines = new List<string>();
        using var stage = new Stage(11, new Vector3(1f, 0f, -0.6f), 0f, 0f);
        var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        foreach (float t in seconds)
        {
            Camera view = stage.At(t, null, Vector2.zero);
            stage.Draw(t, view);
            Plane[] sides = GeometryUtility.CalculateFrustumPlanes(view);
            Renderer[] all = stage.Finale.World.GetComponentsInChildren<Renderer>().Where(r => r.enabled && MeshOf(r) != null).ToArray();
            Renderer[] seen = all.Where(r => GeometryUtility.TestPlanesAABB(sides, r.bounds)).ToArray(), cast = all.Where(r => r.shadowCastingMode != ShadowCastingMode.Off && r.bounds.SqrDistance(view.transform.position) < pipeline.shadowDistance * pipeline.shadowDistance).ToArray();
            Light[] lamps = Object.FindObjectsByType<Light>().Where(l => l.isActiveAndEnabled && l.intensity > 0f).ToArray();
            lines.Add($"{t:0.0} s: seen {seen.Length} renderers, {seen.Sum(r => Triangles(MeshOf(r))):N0} triangles at the finest level, {seen.SelectMany(r => r.sharedMaterials).Distinct().Count()} materials | shadow {cast.Length} casters, {cast.Sum(r => Triangles(MeshOf(r))):N0} triangles x {pipeline.shadowCascadeCount} cascades, map {pipeline.mainLightShadowmapResolution}, {pipeline.shadowDistance:0} m | {lamps.Length} lamps, {lamps.Count(l => l.shadows != LightShadows.None)} with shadow | {stage.Finale.Counted}");
            foreach (var kind in seen.GroupBy(r => Under(r.transform, stage.Finale.World)).OrderByDescending(g => g.Sum(r => Triangles(MeshOf(r))))) lines.Add($"      {kind.Key}: {kind.Count()} renderers, {kind.Sum(r => Triangles(MeshOf(r))):N0}, levels {kind.Max(r => MeshOf(r).lodCount)}");
            stage.Finale.Leave();
        }
        File.WriteAllLines("Temp/Shots/finale_count.txt", lines);
        return string.Join("\n", lines);
    }

    // How long one picture takes with nothing in it, and then with one kind of thing more every time. Stops as soon as it is slow. At most 16 renders.
    public static string Cost(float seconds, int wide)
    {
        using var stage = new Stage(11, new Vector3(1f, 0f, -0.6f), 0f, 0f);
        int high = wide * 9 / 16;
        var target = stage.Keep(new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));
        var copy = stage.Keep(new Texture2D(wide, high, TextureFormat.RGB24, false));
        Camera view = stage.At(seconds, target, Vector2.zero);
        var lines = new List<string> { $"{seconds:0.0} s at {wide} x {high}" };
        Renderer[] all = stage.Finale.World.GetComponentsInChildren<Renderer>();
        foreach (Renderer part in all) part.forceRenderingOff = true;
        double Render(string what)
        {
            (double asks, double waits) least = (double.MaxValue, double.MaxValue);
            for (int i = 0; i < 2; i++)
            {
                (double asks, double waits) now = Picture(view, target, copy);
                least = (Math.Min(least.asks, now.asks), Math.Min(least.waits, now.waits));
                lines.Add($"      {now.asks * 1000f:0.0} + {now.waits * 1000f:0.0}");
            }
            lines.Add($"  asks {least.asks * 1000f,7:0.0} ms, waits {least.waits * 1000f,7:0.0} ms with {what}");
            return least.waits;
        }
        Render("nothing");
        foreach (var kind in all.GroupBy(r => Under(r.transform, stage.Finale.World)))
        {
            foreach (Renderer part in kind) part.forceRenderingOff = false;
            if (Render(kind.Key) > SlowestPicture) return string.Join("\n", lines) + "\n  TOO SLOW, stopped";
        }
        stage.Draw(seconds, view);
        Render("dust, clouds, beams and people");
        stage.Finale.Leave();
        return string.Join("\n", lines);
    }

    // Seconds to ask for one picture, and to wait until the chip has made it.
    static (double asks, double waits) Picture(Camera view, RenderTexture target, Texture2D copy)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        view.Render();
        double asks = clock.Elapsed.TotalSeconds;
        RenderTexture.active = target;
        copy.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        RenderTexture.active = null;
        double waits = clock.Elapsed.TotalSeconds - asks;
        // Other editors draw on the same chip.
        System.Threading.Thread.Sleep(200);
        return (asks, waits);
    }

    static string Under(Transform part, Transform world)
    {
        while (part.parent != world) part = part.parent;
        return part.name;
    }

    // A sheet of moments in Temp/Shots/<name>.png, four beside each other, and how long each picture took.
    public static string Sheet(string name, float[] seconds, int room = 11, Vector3? at = null, float turn = 0f, float up = 0f, int wide = 320, Vector2 turned = default)
    {
        if (seconds.Length > 12) throw new ArgumentException("At most 12 pictures at once.");
        foreach (var said in ShaderUtil.GetShaderMessages(Shader.Find("All In/Clay"))) if (said.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) throw new InvalidOperationException("Clay does not compile: " + said.message);
        using var stage = new Stage(room, at ?? new Vector3(1f, 0f, -0.6f), turn, up);
        int high = wide * 9 / 16, rows = (seconds.Length + 3) / 4;
        var sheet = stage.Keep(new Texture2D(wide * 4, high * rows, TextureFormat.RGB24, false));
        var target = stage.Keep(new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB));
        var copy = stage.Keep(new Texture2D(wide, high, TextureFormat.RGB24, false));
        var took = new List<string>();
        for (int i = 0; i < seconds.Length; i++)
        {
            Camera view = stage.At(seconds[i], target, turned);
            stage.Draw(seconds[i], view);
            (double asks, double waits) = Picture(view, target, copy);
            took.Add($"{seconds[i]:0.0}s {asks * 1000f:0} + {waits * 1000f:0} ms");
            if (waits > SlowestPicture)
            {
                // A new kind of light has to make its shader ready, once.
                stage.Draw(seconds[i], view);
                (asks, waits) = Picture(view, target, copy);
                took.Add($"again {asks * 1000f:0} + {waits * 1000f:0} ms");
            }
            sheet.SetPixels(i % 4 * wide, (rows - 1 - i / 4) * high, wide, high, copy.GetPixels());
            stage.Finale.Leave();
            if (waits < SlowestPicture) continue;
            throw new InvalidOperationException("Too slow, nothing more is drawn: " + string.Join(", ", took));
        }
        Directory.CreateDirectory("Temp/Shots");
        sheet.Apply();
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        return name + ": " + string.Join(", ", took);
    }
}
