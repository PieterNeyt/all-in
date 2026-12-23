using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Looks for what is wrong with a finished room, and takes pictures of it. Run by room.sh; surfaces in the same plane are found by Flat.cs.
public static class RoomCheck
{
    const float Wide = RoomPlan.HoleWide / 2f, High = RoomPlan.HoleHigh, Thick = RoomPlan.WallThick;
    // The big body, and how high it can step.
    const float Radius = 0.34f, Tall = 1.6f, Step = 0.32f, Pace = 0.2f;

    static readonly List<string> lines = new List<string>();

    static void Say(bool isGood, string what) => lines.Add((isGood ? "ok     " : "WRONG  ") + what);

    // Good without examples, wrong with the first few.
    static void Say(string what, IEnumerable<string> wrong)
    {
        string[] list = wrong.ToArray();
        Say(list.Length == 0, what + (list.Length == 0 ? "" : $". Not: {string.Join("; ", list.Take(6))}{(list.Length > 6 ? $"; and {list.Length - 6} more" : "")}"));
    }

    static GameObject Prefab(string name, out RoomPlan plan)
    {
        plan = RoomMaker.PlanOf(RoomMaker.Find(name));
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomMaker.PathOf(plan));
        return prefab != null ? prefab : throw new InvalidOperationException("Make the room first.");
    }

    public static string All(string name)
    {
        lines.Clear();
        GameObject prefab = Prefab(name, out RoomPlan plan);
        // A scene of its own, with its own physics: the open one is left alone.
        var scene = EditorSceneManager.NewPreviewScene();
        try
        {
            var room = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            // The doorway is looked at apart: the room has to be right without it.
            foreach (Transform door in room.transform.Find("Ports")) door.gameObject.SetActive(false);
            Physics.SyncTransforms();
            RoomRays walls = RoomRays.Of(room.transform.Find("Shell"));
            Ports(plan);
            Budget(plan, room.transform);
            foreach (RoomPlan.Port port in plan.Ports) Hole(port, walls);
            Inside(plan, room.transform);
            Dictionary<Vector2Int, float> places = Reach(plan, scene.GetPhysicsScene());
            Floor(places, RoomRays.Of(room.transform));
            Leaks(plan, places, walls);
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
        return $"{lines.Count(l => l.StartsWith("WRONG"))} wrong in {RoomMaker.PathOf(plan)}\n" + string.Join("\n", lines.OrderByDescending(l => l.StartsWith("WRONG")));
    }

    static Matrix4x4 At(RoomPlan.Port port) => Matrix4x4.TRS(port.At, Quaternion.Euler(0f, port.Turn, 0f), Vector3.one);

    static void Ports(RoomPlan plan)
    {
        string[] names = plan.Ports.Select(p => p.Name).ToArray();
        Say("has the ports Previous and Next", new[] { "Previous", "Next" }.Where(n => !names.Contains(n)));
        Say("every port has its own name", names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key));
        foreach (RoomPlan.Port port in plan.Ports)
        {
            bool isOut = Vector3.Dot(Quaternion.Euler(0f, port.Turn, 0f) * Vector3.forward, new Vector3(port.At.x, 0f, port.At.z)) > 0f;
            bool isWithin = Mathf.Abs(port.At.x) <= plan.Size.x / 2f + 0.01f && Mathf.Abs(port.At.z) <= plan.Size.z / 2f + 0.01f && Mathf.Abs(port.At.y) < 0.001f;
            Say(isOut && isWithin, $"port {port.Name} at {port.At} lies on the floor, within the size, and looks out");
        }
    }

    static void Budget(RoomPlan plan, Transform room)
    {
        long Count(Mesh mesh) => mesh.GetIndexCount(0, 0) / 3;
        Mesh[] Meshes(string group) => room.Find(group).GetComponentsInChildren<MeshFilter>().Select(f => f.sharedMesh).ToArray();
        Mesh[] own = Meshes("Shell"), placed = Meshes("Things");
        long walls = own.Sum(Count), different = placed.Distinct().Sum(Count), all = placed.Sum(Count);
        Say(walls <= 250000, $"shell {walls:N0} triangles of 250,000");
        Say(different <= 250000, $"things {different:N0} triangles of 250,000 in {plan.Things.Length} pieces, {all:N0} with every piece counted");
        Say("no mesh above 100,000 triangles", own.Concat(placed).Distinct().Where(m => Count(m) > 100000).Select(m => $"{m.name} {Count(m):N0}"));
        int shadows = plan.Lamps.Count(l => l.HasShadow);
        Say(plan.Lamps.Length <= 10 && shadows <= 2, $"{plan.Lamps.Length} lamps of 10, {shadows} with shadow of 2");
    }

    static void Hole(RoomPlan.Port port, RoomRays walls)
    {
        Matrix4x4 at = At(port);
        // Straight through the wall, in the space of the port: is there stone?
        bool IsStone(float x, float y) => walls.IsBlocked(at.MultiplyPoint3x4(new Vector3(x, y, 0.3f)), at.MultiplyPoint3x4(new Vector3(x, y, -Thick - 0.05f)));
        var shut = new List<string>();
        for (float x = -Wide + 0.04f; x <= Wide - 0.03f; x += 0.0973f)
            for (float y = 0.05f; y < High - 0.03f; y += 0.1237f)
                if (IsStone(x, y)) shut.Add($"({x:F2}, {y:F2})");
        Say($"port {port.Name}: the hole is free", shut);

        int open = 0, tried = 0;
        void Edge(float x, float y)
        {
            tried++;
            if (!IsStone(x, y)) open++;
        }
        for (float y = 0.15f; y < High; y += 0.1f)
            foreach (float side in new[] { -1f, 1f }) Edge(side * (Wide + 0.08f), y);
        for (float x = -Wide; x <= Wide; x += 0.1f) Edge(x, High + 0.08f);
        Say(open <= tried / 20, $"port {port.Name}: wall all around the hole, {open} of {tried} places are open");

        var wrong = new List<string>();
        for (float x = -Wide + 0.1f; x <= Wide - 0.09f; x += 0.2f)
            foreach (float z in new[] { -0.03f, -Thick / 2f, -Thick - 0.1f })
            {
                bool isThere = walls.Shoot(at.MultiplyPoint3x4(new Vector3(x, 1f, z)), Vector3.down, 2f, out RoomRays.Hit hit);
                if (!isThere || Mathf.Abs(1f - hit.Far) > 0.04f) wrong.Add($"x {x:F1} z {z:F2} {(isThere ? $"at {1f - hit.Far:F2} m" : "has no floor")}");
            }
        Say($"port {port.Name}: floor at height 0", wrong);
    }

    static void Inside(RoomPlan plan, Transform room)
    {
        var outside = new Dictionary<string, float>();
        var past = new Dictionary<string, float>();
        void Worst(Dictionary<string, float> all, string name, float far) => all[name] = Mathf.Max(far, all.TryGetValue(name, out float old) ? old : 0f);
        Matrix4x4[] ports = plan.Ports.Select(p => At(p).inverse).ToArray();
        void Look(string owner, Transform from)
        {
            foreach (MeshFilter part in from.GetComponentsInChildren<MeshFilter>())
            {
                Matrix4x4 into = room.worldToLocalMatrix * part.transform.localToWorldMatrix;
                foreach (Vector3 point in part.sharedMesh.vertices)
                {
                    Vector3 p = into.MultiplyPoint3x4(point);
                    float far = Mathf.Max(Mathf.Abs(p.x) - plan.Size.x / 2f, Mathf.Max(Mathf.Abs(p.z) - plan.Size.z / 2f, p.y - plan.Size.y));
                    if (far > 0.5f) Worst(outside, $"{owner}/{part.name}", far);
                    for (int i = 0; i < ports.Length; i++)
                    {
                        // The next room stands against this piece of the wall.
                        Vector3 q = ports[i].MultiplyPoint3x4(p);
                        if (q.z > 0.005f && q.z < 3f && Mathf.Abs(q.x) < Wide + 0.5f && q.y < High + 0.5f) Worst(past, $"{owner}/{part.name} at {plan.Ports[i].Name}", q.z);
                    }
                }
            }
        }
        Look("Shell", room.Find("Shell"));
        foreach (Transform thing in room.Find("Things")) Look(thing.name, thing);
        Say("nothing sticks out more than 0.5 m", outside.Select(o => $"{o.Key} {o.Value:F2} m"));
        Say("nothing passes the outer face at a port", past.Select(o => $"{o.Key} {o.Value:F2} m"));
    }

    // Walks from every port over the boxes, like water. Gives every place where somebody can stand, with its height.
    static Dictionary<Vector2Int, float> Reach(RoomPlan plan, PhysicsScene physics)
    {
        var hits = new Collider[1];
        bool CanStand(Vector2Int cell, float from, out float y)
        {
            float x = cell.x * Pace, z = cell.y * Pace;
            y = 0f;
            if (!physics.Raycast(new Vector3(x, from + Step, z), Vector3.down, out RaycastHit ground, Step * 2f)) return false;
            y = ground.point.y;
            // What is lower than a step is climbed.
            Vector3 low = new Vector3(x, y + Step + Radius, z), top = new Vector3(x, y + Tall - Radius, z);
            return physics.OverlapCapsule(low, top, Radius, hits, ~0, QueryTriggerInteraction.Ignore) == 0;
        }
        Matrix4x4[] ports = plan.Ports.Select(p => At(p).inverse).ToArray();
        bool IsBeyondPort(Vector2Int cell) => ports.Any(p =>
        {
            Vector3 q = p.MultiplyPoint3x4(new Vector3(cell.x * Pace, 0f, cell.y * Pace));
            return q.z > -0.1f && q.z < 1f && Mathf.Abs(q.x) < Wide;
        });
        // Just inside the wall. The nearest place on the grid may be too close to the side, so its neighbours count too.
        Vector2Int[] Start(RoomPlan.Port port)
        {
            Vector3 p = At(port).MultiplyPoint3x4(new Vector3(0f, 0f, -0.7f));
            var middle = new Vector2Int(Mathf.RoundToInt(p.x / Pace), Mathf.RoundToInt(p.z / Pace));
            return Enumerable.Range(0, 9).Select(k => middle + new Vector2Int(k % 3 - 1, k / 3 - 1)).ToArray();
        }

        var escapes = new HashSet<Vector2Int>();
        var all = new Dictionary<Vector2Int, float>();
        foreach (RoomPlan.Port port in plan.Ports)
        {
            var found = new Dictionary<Vector2Int, float>();
            var next = new Queue<Vector2Int>();
            foreach (Vector2Int first in Start(port))
                if (CanStand(first, 0f, out float y))
                {
                    found[first] = y;
                    next.Enqueue(first);
                }
            while (next.Count > 0)
            {
                Vector2Int cell = next.Dequeue();
                foreach (Vector2Int side in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                {
                    Vector2Int to = cell + side;
                    if (found.ContainsKey(to) || IsBeyondPort(to) || !CanStand(to, found[cell], out float y)) continue;
                    if (Mathf.Abs(to.x * Pace) > plan.Size.x / 2f || Mathf.Abs(to.y * Pace) > plan.Size.z / 2f)
                    {
                        escapes.Add(to);
                        continue;
                    }
                    found[to] = y;
                    next.Enqueue(to);
                }
            }
            foreach (KeyValuePair<Vector2Int, float> place in found) all[place.Key] = place.Value;
            Say($"from port {port.Name} to every port, {found.Count * Pace * Pace:F0} m2 to stand on", plan.Ports.Where(o => !Start(o).Any(found.ContainsKey)).Select(o => o.Name));
        }
        Say("nobody can walk out through a wall", escapes.Select(e => $"({e.x * Pace:F1}, {e.y * Pace:F1})"));
        // As far as a hand reaches.
        Say($"{plan.Spots.Length} spots within reach", plan.Spots.Where(s => !all.Any(f => new Vector2(f.Key.x * Pace - s.At.x, f.Key.y * Pace - s.At.z).magnitude < 1.5f && Mathf.Abs(f.Value - s.At.y) < 2.2f)).Select(s => s.Name));
        return all;
    }

    // Under every place to stand there must be something to see, at the same height as the box.
    static void Floor(Dictionary<Vector2Int, float> places, RoomRays room)
    {
        var gaps = new List<string>();
        var uneven = new List<string>();
        foreach (KeyValuePair<Vector2Int, float> place in places)
            foreach (Vector2 off in new[] { Vector2.zero, new Vector2(0.097f, 0.043f) })
            {
                var from = new Vector3(place.Key.x * Pace + off.x, place.Value + 0.4f, place.Key.y * Pace + off.y);
                if (!room.Shoot(from, Vector3.down, 1.5f, out RoomRays.Hit hit) || hit.IsBack) gaps.Add($"({from.x:F1}, {from.z:F1})");
                else if (Mathf.Abs(hit.Far - 0.4f) > 0.15f) uneven.Add($"({from.x:F1}, {from.z:F1}) {0.4f - hit.Far:+0.00;-0.00} m {room.Part[hit.Side]}");
            }
        Say("floor without gaps", gaps);
        // A small thing to step over is no mistake.
        if (uneven.Count > places.Count / 25) Say("the floor you see is the floor you stand on", uneven);
        else Say(true, $"the floor you see is the floor you stand on, but for {uneven.Count} of {places.Count * 2} places");
    }

    // From many places to all sides: every look must end on the front of something of the shell.
    static void Leaks(RoomPlan plan, Dictionary<Vector2Int, float> places, RoomRays walls)
    {
        Matrix4x4[] ports = plan.Ports.Select(p => At(p).inverse).ToArray();
        var open = new List<string>();
        var backs = new Dictionary<string, int>();
        KeyValuePair<Vector2Int, float>[] stands = places.ToArray();
        for (int i = 0; i < stands.Length; i += Mathf.Max(1, stands.Length / 60))
        {
            var eye = new Vector3(stands[i].Key.x * Pace, stands[i].Value + 1.4f, stands[i].Key.y * Pace);
            for (int k = 0; k < 1500; k++)
            {
                float up = 1f - (k + 0.5f) / 750f, flat = Mathf.Sqrt(1f - up * up), angle = k * 2.3999632f + i;
                var way = new Vector3(flat * Mathf.Cos(angle), up, flat * Mathf.Sin(angle));
                bool isHit = walls.Shoot(eye, way, 200f, out RoomRays.Hit hit);
                if (isHit && !hit.IsBack) continue;
                // Out through a hole is as it should be.
                bool isThroughPort = ports.Any(p =>
                {
                    Vector3 a = p.MultiplyPoint3x4(eye), d = p.MultiplyVector(way);
                    if (d.z <= 0f) return false;
                    float far = -a.z / d.z;
                    Vector3 q = a + d * far;
                    return Mathf.Abs(q.x) < Wide + 0.05f && q.y > -0.05f && q.y < High + 0.05f && (!isHit || hit.Far > far - 0.05f);
                });
                if (isThroughPort) continue;
                if (!isHit) open.Add($"from {eye:F1} to {way:F2}");
                else backs[walls.Part[hit.Side]] = backs.TryGetValue(walls.Part[hit.Side], out int old) ? old + 1 : 1;
            }
        }
        Say("nowhere a look past the walls", open);
        Say("no part of the shell seen from behind", backs.OrderByDescending(b => b.Value).Select(b => $"{b.Key} {b.Value} x"));
    }

    // From every port at the height of the big one's eyes, and one from above with the roof cut off. Gives the files.
    public static string Look(string name)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Not while the game runs.");
        GameObject prefab = Prefab(name, out RoomPlan plan);
        // Far above everything else, so that no other lamp shines in.
        var stage = new GameObject("Stage") { hideFlags = HideFlags.DontSave };
        stage.transform.position = Vector3.up * 500f;
        var files = new List<string>();
        try
        {
            Object.Instantiate(prefab, stage.transform);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            (camera.nearClipPlane, camera.farClipPlane, camera.fieldOfView) = (0.05f, 60f, 68f);
            (camera.clearFlags, camera.backgroundColor) = (CameraClearFlags.SolidColor, Color.black);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            foreach (RoomPlan.Port port in plan.Ports)
            {
                camera.transform.localPosition = At(port).MultiplyPoint3x4(new Vector3(0f, 1.4f, -0.8f));
                Vector3 middle = new Vector3(0f, 1.6f, 0f) - camera.transform.localPosition, inward = Quaternion.Euler(0f, port.Turn, 0f) * Vector3.back;
                // In a bend the middle lies behind the wall: then rather straight on.
                camera.transform.localRotation = Quaternion.LookRotation(Vector3.Angle(middle, inward) < 40f ? middle : inward);
                files.Add(Picture(camera, $"{plan.Name} {port.Name}"));
            }
            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(plan.Size.z / 2f, plan.Size.x / 2f / 1.7778f) + 1f;
            float high = plan.Size.y + 5f;
            camera.transform.SetLocalPositionAndRotation(Vector3.up * high, Quaternion.Euler(90f, 0f, 0f));
            (camera.nearClipPlane, camera.farClipPlane) = (high - Mathf.Min(3.4f, plan.Size.y * 0.7f), high + 5f);
            files.Add(Picture(camera, $"{plan.Name} above"));
        }
        finally
        {
            Object.DestroyImmediate(stage);
        }
        return string.Join("\n", files);
    }

    static string Picture(Camera camera, string name)
    {
        const int wide = 1280, high = 720;
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var picture = new Texture2D(wide, high, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            picture.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
            string path = $"Temp/Shots/{name}.png";
            System.IO.Directory.CreateDirectory("Temp/Shots");
            System.IO.File.WriteAllBytes(path, picture.EncodeToPNG());
            return path;
        }
        finally
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(picture);
        }
    }
}
