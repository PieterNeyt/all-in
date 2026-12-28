using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// The behind of Gerald on the run. Chase: thousands of chases without playing. Moves: sheets of moments. Play and Guest: in the scene Night while it plays.
public static class TryBehind
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Far(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // ---- Chases without a scene

    struct Thing
    {
        public Vector3 At;
        public float Turn;
        public bool IsCord;
    }

    static Thing A(float x, float z, bool isCord = false, float turn = 0f) => new Thing { At = V(x, 0f, z), IsCord = isCord, Turn = turn };

    // The measures of the plan of the throne room: 13 by 17 metres, three steps, two rows of pillars, and cords along the carpet.
    static NpcRoomGround Hall(out Bounds bounds, out Vector3 seat, out Thing[] things)
    {
        const float x = 6.5f, z = 8.5f;
        var boxes = new List<NpcBox>();
        void Box(float atX, float y, float atZ, float wide, float high, float deep) => boxes.Add(NpcBox.Of(V(atX, y + high / 2f, atZ), V(wide, high, deep), Vector3.zero));
        Box(0f, -0.5f, 0f, 14f, 0.5f, 18f);
        foreach (float side in new[] { -1f, 1f })
        {
            Box(side * (x + 0.15f), 0f, 0f, 0.3f, 6f, 18f);
            Box(0f, 0f, side * (z + 0.15f), 14f, 6f, 0.3f);
            foreach (float row in new[] { -5.6f, -1.4f, 2.8f, 7f }) Box(side * 4.4f, 0f, row, 0.8f, 6f, 0.8f);
            foreach (float at in new[] { -7.6f, -6f, -1.1f, 0.4f, 1.95f, 3.2f, 4.6f, 6f, 7.5f }) Box(side * (x - 0.28f), 0f, at, 0.56f, 1.2f, 1.1f);
            Box(side * 2.35f, 0.54f, 5.35f, 0.3f, 1.5f, 0.3f);
            Box(side * 3.55f, 0f, 3.55f, 0.3f, 1.5f, 0.3f);
        }
        foreach ((float half, float front, float top) in new[] { (3.5f, 3.9f, 0.18f), (3.15f, 4.3f, 0.36f), (2.8f, 4.7f, 0.54f) }) Box(0f, 0f, (front + z) / 2f, 2f * half, top, z - front);
        Box(0f, 0.54f, 7.05f, 1.1f, 2.4f, 0.9f);
        things = new[] { A(-2.9f, 2.75f), A(2.9f, 2.75f), A(-2.9f, -3.1f), A(2.9f, -3.1f) }.Concat(new[] { -4.55f, 1.45f }.SelectMany(at => new[] { A(-1.72f, at, true, 90f), A(1.72f, at, true, 90f) })).ToArray();
        foreach (Thing one in things) boxes.Add(NpcBox.Of(one.At + Vector3.up * 0.5f, one.IsCord ? V(1.71f, 1f, 0.12f) : V(0.4f, 1f, 0.4f), V(0f, one.Turn, 0f)));
        (bounds, seat) = (new Bounds(V(0f, 4.7f, 0f), V(13.6f, 9.4f, 17.6f)), V(0f, 1.35f, 6.93f));
        return new NpcRoomGround("Throne room of boxes", boxes, new[] { V(-6.8f, 0f, -3.5f), V(6.8f, 0f, -3.5f), V(0f, 0f, -8.8f) }, new[] { Vector3.left, Vector3.right, Vector3.back });
    }

    // The same as House.MakeGround, of the prefab.
    static NpcRoomGround Of(string name, out Bounds bounds)
    {
        var made = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Rooms/{name}.prefab"));
        made.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Physics.SyncTransforms();
        Room room = made.GetComponent<Room>();
        bounds = room.Bounds;
        BoxCollider[] boxes = made.transform.Find("Solid").GetComponentsInChildren<BoxCollider>().Where(b => !b.isTrigger).ToArray();
        var ground = new NpcRoomGround(name, boxes.Select(b =>
        {
            Vector3 half = Vector3.Scale(b.size, b.transform.lossyScale) / 2f;
            return new NpcBox { Middle = b.transform.TransformPoint(b.center), Half = Vector3.Max(half, Vector3.one * 0.125f), X = b.transform.right, Y = b.transform.up, Z = b.transform.forward };
        }).ToArray(), room.Ports.Select(p => p.At.position).ToArray(), room.Ports.Select(p => p.At.forward).ToArray());
        Object.DestroyImmediate(made);
        return ground;
    }

    // How: 0 runs straight at it and grabs whenever he can, 1 the same and pushes over what is near, 2 only stands there, 3 only grabs when it is shut in.
    public static string Chase(string where, int players, int how, int seeds)
    {
        Bounds bounds;
        Vector3 seat;
        Thing[] pillars;
        NpcRoomGround ground;
        if (where == "") ground = Hall(out bounds, out seat, out pillars);
        else
        {
            ground = Of(where, out bounds);
            (seat, pillars) = (V(0f, 1f, 8.95f), new[] { A(-2.6f, -10.6f), A(2.8f, -12.2f, true, 60f), A(-3.6f, -3f), A(3.7f, 1f, true), A(-3.6f, 4.6f), A(3.7f, 5f, true) });
        }
        const float delta = 1f / 50f, longest = 180f;
        var times = new List<float>();
        var wrongs = new Dictionary<string, int>();
        void Wrong(string what) => wrongs[what] = wrongs.TryGetValue(what, out int n) ? n + 1 : 1;
        int caught = 0, shutIn = 0, tired = 0, hit = 0, cells = 0;
        float slips = 0f, most = 0f;
        for (int seed = 0; seed < seeds; seed++)
        {
            var chance = new System.Random(seed * 7919 + players);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
            var state = new BehindState();
            var rules = new BehindRules(state, ground, bounds, seat, 180f, seed);
            cells = rules.Cells;
            var people = new Vector3[players];
            var again = new float[players];
            var paths = new List<Vector3>[players];
            var untilPath = new float[players];
            var fell = new List<BehindBlock>();
            var stands = Enumerable.Repeat(true, pillars.Length).ToArray();
            for (int i = 0; i < players; i++) (people[i], paths[i], again[i]) = (V(-0.9f + 0.6f * i, 0f, seat.z - 3.2f), new List<Vector3>(), R(0.2f, 1f));
            for (int i = 0; i < players; i++) { for (int k = 0; k < 40 && !ground.Stands(people[i], 0.3f, out _); k++) people[i] = V(R(bounds.min.x, bounds.max.x), 0f, R(bounds.min.z, bounds.max.z)); }
            rules.Step(delta, people);
            rules.Grab(people);
            Vector3 before = state.At.At;
            float still = 0f, time = 0f;
            bool isCaught = false;
            for (; time < longest && !isCaught; time += delta)
            {
                Vector3 it = state.At.At;
                for (int i = 0; i < players; i++)
                {
                    if (how == 2) break;
                    // With more of them each comes from another side.
                    Vector3 goal = it;
                    if (players > 1 && Far(people[i], it) > 2.2f) goal += Quaternion.Euler(0f, 360f / players * i + state.At.Turn, 0f) * Vector3.forward * 1.8f;
                    if ((untilPath[i] -= delta) <= 0f)
                    {
                        untilPath[i] = R(0.2f, 0.35f);
                        paths[i].Clear();
                        if (!ground.Stands(goal, 0.3f, out _)) goal = it;
                        ground.Route(people[i], goal, paths[i]);
                    }
                    float left = (Far(people[i], it) > 3f ? 4.7f : 3.6f) * delta;
                    while (left > 0f && paths[i].Count > 0)
                    {
                        Vector3 way = paths[i][0] - people[i];
                        if (way.magnitude <= left) { left -= way.magnitude; people[i] = paths[i][0]; paths[i].RemoveAt(0); continue; }
                        // They cannot run through it either.
                        if (Far(people[i] + way.normalized * left, it) < 0.45f && Far(people[i], it) > 0.4f) break;
                        people[i] += way.normalized * left;
                        break;
                    }
                    again[i] -= delta;
                    if (how == 1)
                        for (int p = 0; p < pillars.Length; p++)
                            if (stands[p] && Far(people[i], pillars[p].At) < 1.6f && Far(it, pillars[p].At) < 4f)
                            {
                                stands[p] = false;
                                Vector3 way = pillars[p].At - people[i], front = Quaternion.Euler(0f, pillars[p].Turn, 0f) * Vector3.forward;
                                way.y = 0f;
                                way = pillars[p].IsCord ? front * Mathf.Sign(Vector3.Dot(way, front)) : way.normalized;
                                var block = new BehindBlock { Middle = pillars[p].At + way * (pillars[p].IsCord ? 0.665f : 0.76f), Along = way, Long = pillars[p].IsCord ? 0.51f : 0.56f, Wide = pillars[p].IsCord ? 0.855f : 0.2f };
                                fell.Add(block);
                                int acts = state.Acts;
                                rules.Fall(fell, block);
                                if (state.Act == BehindAct.Lies && acts != state.Acts) hit++;
                            }
                    if (again[i] > 0f || Far(people[i], state.At.At) > 1.7f || how == 3 && !state.IsShutIn && !state.IsTired) continue;
                    again[i] = R(0.5f, 0.9f);
                    bool wasShut = state.IsShutIn && !state.IsTired, wasTired = state.IsTired;
                    if (!rules.Grab(people)) continue;
                    isCaught = true;
                    if (wasShut) shutIn++;
                    if (wasTired) tired++;
                    break;
                }
                if (isCaught) break;
                rules.Step(delta, people);
                Vector3 now = state.At.At;
                if (!rules.IsRight(out string why)) Wrong(why);
                bool walks = rules.Since > 0.03f && state.Act is (BehindAct.Runs or BehindAct.Goes);
                if (walks)
                {
                    float step = Far(now, before);
                    if (step > 6.6f * delta) Wrong("a jump of " + step.ToString("0.0"));
                    foreach (Vector3 one in people) if (Far(now, one) < 0.3f && Far(now, one) < Far(before, one) - 0.001f) Wrong("into a person");
                }
                foreach (Vector3 port in ground.Ports) if (Far(now, port) < 1f) Wrong("in a door");
                still = walks && Far(now, before) < 0.2f * delta ? still + delta : 0f;
                if (still > 1.5f) { Wrong("stuck 1.5 s"); still = 0f; }
                before = now;
            }
            if (isCaught) caught++;
            times.Add(time);
            slips += state.Slips;
            most = Mathf.Max(most, time);
        }
        times.Sort();
        return $"{(where == "" ? "Throne room" : where)}, {cells} cells, {players} players, how {how}: caught {caught} of {seeds} (shut in {shutIn}, tired {tired}, else {caught - shutIn - tired}), hit by a pillar {hit}, half within {times[seeds / 2]:0.0} s, nine of ten {times[seeds * 9 / 10]:0.0} s, longest {most:0.0} s, slips {slips / seeds:0.0}. Wrong: {(wrongs.Count == 0 ? "nothing" : string.Join(", ", wrongs.Select(w => $"{w.Key} x{w.Value}")))}";
    }

    public static string Chases(int seeds) => string.Join("\n", new[] { "", "Dining hall" }.SelectMany(w => new[] { (1, 0), (1, 1), (1, 3), (2, 0), (4, 0), (4, 3), (1, 2) }.Select(c => Chase(w, c.Item1, c.Item2, seeds))));

    // What a guest sees of a chase, with messages that come 0 to 70 thousandths late: the speed between two pictures, beside that on the host.
    public static string Guest(int seeds)
    {
        NpcRoomGround ground = Hall(out Bounds bounds, out Vector3 seat, out _);
        float mostHost = 0f, mostGuest = 0f, apart = 0f, sharpHost = 0f, sharpGuest = 0f;
        int still = 0, pictures = 0;
        for (int seed = 0; seed < seeds; seed++)
        {
            var chance = new System.Random(seed);
            var state = new BehindState();
            var rules = new BehindRules(state, ground, bounds, seat, 180f, seed);
            var one = new[] { V(0f, 0.54f, 4.6f) };
            rules.Grab(one);
            var told = new List<BehindRun.Told>();
            var onItsWay = new Queue<(float at, string words)>();
            const float delta = 1f / 60f;
            float untilTell = 0f, arrives = 0f;
            Vector3 host = seat, guest = seat, hostSpeed = Vector3.zero, guestSpeed = Vector3.zero;
            for (float time = 0f; time < 20f; time += delta)
            {
                int acts = state.Acts;
                one[0] = Vector3.MoveTowards(one[0], new Vector3(state.At.At.x, one[0].y, state.At.At.z), 2.7f * delta);
                rules.Step(delta, one);
                if ((untilTell -= delta) <= 0f || acts != state.Acts)
                {
                    untilTell = 0.1f;
                    // Never one before the other.
                    arrives = Mathf.Max(arrives, time + 0.04f + (float)chance.NextDouble() * 0.07f);
                    onItsWay.Enqueue((arrives, JsonUtility.ToJson(state)));
                }
                while (onItsWay.Count > 0 && onItsWay.Peek().at <= time)
                {
                    var heard = JsonUtility.FromJson<BehindState>(onItsWay.Dequeue().words);
                    told.Add(new BehindRun.Told { Time = time, Act = heard.Act, Acts = heard.Acts, Slips = heard.Slips, IsTired = heard.IsTired, At = heard.At });
                }
                if (told.Count == 0) continue;
                Vector3 seen = BehindRun.Between(told, time - 0.16f).At.At, now = state.At.At;
                if (time > 1.2f)
                {
                    Vector3 speedA = (now - host) / delta, speedB = (seen - guest) / delta;
                    (mostHost, mostGuest, apart) = (Mathf.Max(mostHost, speedA.magnitude), Mathf.Max(mostGuest, speedB.magnitude), Mathf.Max(apart, Far(seen, now)));
                    (sharpHost, sharpGuest) = (sharpHost + (speedA - hostSpeed).magnitude, sharpGuest + (speedB - guestSpeed).magnitude);
                    if (speedB.magnitude < 0.01f && speedA.magnitude > 1f && guestSpeed.magnitude > 1f) still++;
                    pictures++;
                    (hostSpeed, guestSpeed) = (speedA, speedB);
                }
                (host, guest) = (now, seen);
            }
        }
        return $"{pictures} pictures: fastest {mostHost:0.0} m/s on the host, {mostGuest:0.0} for a guest; change of speed between two pictures {sharpHost / pictures:0.00} and {sharpGuest / pictures:0.00} m/s; stood still at once {still} times; at most {apart:0.0} m apart";
    }

    // Everybody walks off: it has to be back on its throne.
    public static string Home(int seeds)
    {
        NpcRoomGround ground = Hall(out Bounds bounds, out Vector3 seat, out _);
        int back = 0;
        string said = "";
        float longest = 0f;
        for (int seed = 0; seed < seeds; seed++)
        {
            var state = new BehindState();
            var rules = new BehindRules(state, ground, bounds, seat, 180f, seed);
            var one = new[] { V(0f, 0.54f, 5.2f) };
            rules.Step(0.02f, one);
            rules.Grab(one);
            for (float t = 0f; t < 6f; t += 0.02f) { one[0] = Vector3.MoveTowards(one[0], state.At.At, 0.05f); rules.Step(0.02f, one); }
            float time = 0f;
            for (; time < 60f && state.Act != BehindAct.Sits; time += 0.02f) rules.Step(0.02f, new Vector3[0]);
            if (state.Act == BehindAct.Sits && (state.At.At - seat).magnitude < 0.01f && Mathf.Abs(Mathf.DeltaAngle(state.At.Turn, 180f)) < 1f) back++;
            else said += $"\n{seed}: {state.Act} at {state.At.At:0.00} turn {state.At.Turn:0} for {rules.Since:0.0} s";
            longest = Mathf.Max(longest, time);
        }
        return said + $"\nback on the throne {back} of {seeds}, longest {longest:0.0} s";
    }

    // ---- Sheets of moments, in an empty scene

    static Camera Stage()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        void Lamp(Vector3 way, Color color, float bright)
        {
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            (lamp.type, lamp.color, lamp.intensity, lamp.shadows) = (LightType.Directional, color, bright, LightShadows.Soft);
            lamp.transform.rotation = Quaternion.LookRotation(way);
        }
        Lamp(V(0.6f, -0.8f, 0.7f), new Color(1f, 0.82f, 0.6f), 1.9f);
        Lamp(V(-1f, -0.3f, 0.3f), new Color(0.5f, 0.65f, 1f), 0.6f);
        (RenderSettings.skybox, RenderSettings.ambientMode, RenderSettings.ambientLight) = (null, UnityEngine.Rendering.AmbientMode.Flat, Color.white * 0.25f);
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        (floor.transform.position, floor.transform.localScale) = (V(0f, -0.05f, 0f), V(60f, 0.1f, 60f));
        var paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.32f, 0.27f, 0.27f) };
        floor.GetComponent<MeshRenderer>().sharedMaterial = paint;
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (32f, 0.02f, CameraClearFlags.SolidColor, new Color(0.12f, 0.11f, 0.13f));
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        return camera;
    }

    static Texture2D Take(Camera camera, int wide, int high)
    {
        // Unity bends a skin once a frame, and all of this is one frame: bent by hand.
        var bent = new List<GameObject>();
        foreach (SkinnedMeshRenderer skin in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
        {
            var mesh = new Mesh();
            skin.BakeMesh(mesh, true);
            var one = new GameObject("Bent", typeof(MeshFilter), typeof(MeshRenderer));
            one.transform.SetParent(skin.transform, false);
            one.GetComponent<MeshFilter>().sharedMesh = mesh;
            one.GetComponent<MeshRenderer>().sharedMaterial = skin.sharedMaterial;
            skin.forceRenderingOff = true;
            bent.Add(one);
        }
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(wide, high, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        image.Apply();
        RenderTexture.active = null;
        camera.targetTexture = null;
        target.Release();
        foreach (GameObject one in bent)
        {
            Object.DestroyImmediate(one.GetComponent<MeshFilter>().sharedMesh);
            Object.DestroyImmediate(one);
        }
        return image;
    }

    static string Sheet(string name, List<Texture2D> all, int across)
    {
        int wide = all[0].width, high = all[0].height, up = (all.Count + across - 1) / across;
        var sheet = new Texture2D(wide * across, high * up, TextureFormat.RGB24, false);
        for (int i = 0; i < all.Count; i++) sheet.SetPixels(i % across * wide, (up - 1 - i / across) * high, wide, high, all[i].GetPixels());
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllBytes($"Temp/Shots/{name}.png", sheet.EncodeToPNG());
        foreach (Texture2D one in all) Object.DestroyImmediate(one);
        return name;
    }

    // The model from eight sides, with its legs out or not.
    public static string Model(bool hasLegs)
    {
        Camera camera = Stage();
        GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Gerald behind.prefab"));
        var look = one.GetComponent<BehindLook>();
        look.SendMessage("Awake");
        // It needs the mixer only for sounds, and standing still makes none.
        if (hasLegs) for (int i = 0; i < 5; i++) look.Show(BehindAct.Looks, 1, 0.6f + i * 0.01f, 0f, 0f, false, 1, 0.01f);
        else look.Show(BehindAct.Sits, 1, 0f, 0f, 0f, false, 0, 0.01f);
        var all = new List<Texture2D>();
        for (int i = 0; i < 8; i++)
        {
            Vector3 middle = V(0f, 0.3f, 0f), from = middle + Quaternion.Euler(i % 2 == 0 ? 12f : 28f, i * 45f, 0f) * V(0f, 0f, -1.6f);
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from));
            all.Add(Take(camera, 480, 480));
        }
        return Sheet(hasLegs ? "behind_legs" : "behind_sits", all, 4);
    }

    // Any models beside each other.
    public static string Things(string names)
    {
        Camera camera = Stage();
        var all = new List<Texture2D>();
        foreach (string name in names.Split('|'))
        {
            GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{name}.prefab"));
            Bounds box = one.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            for (int i = 0; i < 2; i++)
            {
                Vector3 from = box.center + Quaternion.Euler(14f, 25f + i * 150f, 0f) * V(0f, 0f, -box.size.magnitude * 1.7f);
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(box.center - from));
                all.Add(Take(camera, 700, 700));
            }
            Object.DestroyImmediate(one);
        }
        return Sheet("behind_things", all, 4);
    }

    // It makes its sounds as it moves; here they go nowhere.
    static void Quiet()
    {
        const System.Reflection.BindingFlags own = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var mixer = new GameObject("No sounds").AddComponent<Mixer>();
        typeof(Mixer).GetProperty("Here").SetValue(null, mixer);
        typeof(Mixer).GetField("rooms", own)?.SetValue(mixer, new Room[0]);
        var groups = (Dictionary<string, AudioClip[]>)typeof(Mixer).GetField("groups", own).GetValue(mixer);
        foreach (string name in new[] { "Behind squeaks", "Behind slaps", "Behind slips", "Behind pants", "Box rattles" }) groups[name] = new[] { AudioClip.Create(name, 100, 1, 24000, false) };
    }

    // One act from beside and behind it: every so many seconds a picture, played at 60 frames a second.
    public static string Moves(string act, float every, int count, float pace, float bend, bool isTired, int slips, float side)
    {
        Camera camera = Stage();
        Quiet();
        GameObject one = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Gerald behind.prefab"));
        var look = one.GetComponent<BehindLook>();
        look.SendMessage("Awake");
        var what = (BehindAct)Enum.Parse(typeof(BehindAct), act);
        var all = new List<Texture2D>();
        float since = 0f, turn = 0f;
        const float delta = 1f / 60f;
        // Some of what came before, so that everything swings already.
        bool isFlight = what is BehindAct.Leaps or BehindAct.Slips or BehindAct.Climbs;
        BehindAct first = what == BehindAct.Leaps ? BehindAct.Sits : isTired && what == BehindAct.Looks || what is BehindAct.Looks or BehindAct.Slips or BehindAct.Lies or BehindAct.Shakes ? BehindAct.Runs : what;
        Vector3 at = Vector3.zero;
        void Step(BehindAct now, int acts, float fast)
        {
            turn += bend * delta;
            at += Quaternion.Euler(0f, turn, 0f) * Vector3.back * (fast * delta);
            float time = now == BehindAct.Leaps ? BehindRules.LeapTime : now == BehindAct.Climbs ? BehindRules.ClimbTime : BehindRules.SlipTime, t = Mathf.Clamp01(since / time);
            bool flies = now is BehindAct.Leaps or BehindAct.Slips or BehindAct.Climbs;
            one.transform.SetPositionAndRotation(at + Vector3.up * (flies ? 4f * (now == BehindAct.Slips ? 0.3f : 0.55f) * t * (1f - t) + (now == BehindAct.Leaps ? 1f - t : now == BehindAct.Climbs ? t : 0f) : now == BehindAct.Sits ? 1f : 0f), Quaternion.Euler(0f, turn + (now == BehindAct.Leaps ? 180f * Mathf.SmoothStep(0f, 1f, t * 1.3f) - 180f : now == BehindAct.Sits ? -180f : 0f), 0f));
            look.Show(now, acts, since, fast, bend, isTired, slips, delta);
            since += delta;
        }
        float ran = first == BehindAct.Sits ? 0f : isTired ? BehindRules.TiredSpeed : BehindRules.RunSpeed;
        for (int i = 0; i < 40; i++) Step(first, 1, first == what ? pace : ran);
        if (first != what) since = 0f;
        for (int i = 0; i < count; i++)
        {
            Vector3 middle = one.transform.position + V(0f, 0.32f, 0f), from = middle + Quaternion.Euler(0f, turn + side, 0f) * V(0f, 0.3f, 1.75f);
            camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(middle - from));
            all.Add(Take(camera, 330, 330));
            for (int k = 0; k < Mathf.RoundToInt(every / delta); k++) Step(what, 2, isFlight ? 2.2f : what is BehindAct.Looks or BehindAct.Lies or BehindAct.Shakes ? Mathf.Max(0f, ran - 9f * since) : pace);
        }
        return Sheet($"behind_{act}{(isTired ? "_tired" : "")}_{side:0}", all, 6);
    }

    // ---- While it plays

    static BagThing It => Bags.Now.State.Things.Single(t => t.What == Good.Behind);
    static BehindState State => BehindRun.Now.State;
    static Player Mine => Crew.Now.Mine;

    static void Shot(string name) => ScreenCapture.CaptureScreenshot($"Temp/Shots/behind_play_{name}.png");

    static async Task Wait(float seconds) { for (float t = 0f; t < seconds; t += Time.deltaTime) await Task.Yield(); }

    static async Task Begin()
    {
        for (float t = 0f; t < 60f && !(NightHands.IsPlaying && Mine.HasControl); t += Time.unscaledDeltaTime) await Task.Yield();
        await Wait(1f);
        // He stays away, so that the rest can be tried in peace.
        Hunter.Now.enabled = false;
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        Night.Now.Look(NightHands.State.KeyPlace);
        Night.Now.TakeKey();
        await Wait(0.5f);
        (NightHands.State.Phase, NightHands.State.Left) = (NightPhase.Out, Night.Length);
    }

    static Vector3 Eye(Vector3 place)
    {
        Vector3 way = place - Mine.Eye.position;
        Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg - Mine.State.Up));
        return way;
    }

    // One player: touches it, runs after it over the ground, grabs whenever he can, and carries it home. Then dropped, a new night, and what a save gives back.
    public static async Task<string> Play(int players)
    {
        var log = new StringBuilder();
        Directory.CreateDirectory("Temp/Shots");
        await Begin();
        int room = BehindRun.Now.Seat.Room;
        for (float t = 0f; t < 30f && Bags.Now.State.Things.All(b => b.What != Good.Behind); t += Time.deltaTime) await Task.Yield();
        log.AppendLine($"lies in {House.Now.Rooms[It.At.Room].Name} at {It.At.At}, wild {BehindRun.Now.IsWild(It)}");
        await Wait(1.5f);
        Vector3 Now() => House.Now.World(State.At);
        // Before the throne.
        House.Now.Bring(NightHands.FreeAt(room, new Vector3(1.75f, 0f, State.At.At.z)));
        await Wait(0.6f);
        Eye(Now() + Vector3.up * 0.3f);
        await Wait(0.3f);
        Shot("0_sits");
        await Wait(0.2f);
        log.AppendLine($"prompt: {Bags.Now.ThingOf(It.Id).Prompt}");
        Bags.Now.Take(Bags.Now.ThingOf(It.Id));
        for (int i = 1; i <= 5; i++) { await Wait(0.16f); Eye(Now() + Vector3.up * 0.4f); Shot($"1_leaps{i}"); }
        log.AppendLine($"after the touch: {State.Act}");
        float started = Time.time, again = 0f, stuck = 0f;
        int shots = 0, wrong = 0;
        BehindAct shown = State.Act;
        Vector3 before = State.At.At;
        NpcGround ground = House.Now.Ground(room);
        var way = new List<Vector3>();
        while (!It.IsCarried && Time.time - started < 90f)
        {
            NightHands.State.Left = Night.Length;
            Vector3 me = Crew.Now.At(Crew.Now.Me).At, it = State.At.At;
            way.Clear();
            ground.Route(me, it, way);
            Vector3 to = way.Count > 0 ? House.Now.Rooms[room].transform.TransformPoint(way[0]) : Now();
            Eye(Now() + Vector3.up * 0.25f);
            Vector3 steer = Mine.transform.InverseTransformDirection(to - Mine.transform.position);
            steer.y = 0f;
            if (Far(me, it) > 1.1f) Mine.Move(new Vector2(steer.x, steer.z).normalized, true, false, Time.deltaTime);
            again -= Time.deltaTime;
            if (Far(me, it) < 1.9f && again <= 0f) { again = 0.8f; Bags.Now.Take(Bags.Now.ThingOf(It.Id)); }
            if (State.Act != shown) { shown = State.Act; log.Append($"{Time.time - started:0.0} {shown}, "); if (shots < 14) { await Wait(0.12f); Shot($"2_{shots++:00}_{shown}"); } }
            stuck = shown == BehindAct.Runs && Far(before, State.At.At) < 0.001f ? stuck + Time.deltaTime : 0f;
            if (stuck > 1f) { wrong++; stuck = 0f; }
            before = State.At.At;
            await Task.Yield();
        }
        log.AppendLine($"\ncaught {It.IsCarried} after {Time.time - started:0.0} s, slips {State.Slips}, stuck {wrong}");
        if (!It.IsCarried) return log.ToString();
        await Wait(0.8f);
        Shot("3_carried");
        await Wait(3f);
        Shot("3_carried_later");
        await Wait(0.3f);
        // Fell from his arms: it does not run any more.
        Bags.Now.DropAll(Crew.Now.Me);
        await Wait(1.2f);
        Eye(Bags.Now.ThingOf(It.Id).transform.position + Vector3.up * 0.2f);
        await Wait(0.2f);
        Shot("4_dropped");
        log.AppendLine($"dropped in {House.Now.Rooms[It.At.Room].Name}, wild {BehindRun.Now.IsWild(It)}, prompt: {Bags.Now.ThingOf(It.Id).Prompt}");
        Bags.Now.Take(Bags.Now.ThingOf(It.Id));
        await Wait(0.5f);
        log.AppendLine($"taken again {It.IsCarried}");
        Bags.Now.DropAll(Crew.Now.Me);
        // Left there: the next night it sits on the throne, rested.
        Night.Now.State.Seed++;
        await Wait(1f);
        log.AppendLine($"next night: wild {BehindRun.Now.IsWild(It)}, {State.Act}, slips {State.Slips}, tired {State.IsTired}, pillars that lie {State.Fell.Count(f => f >= 0)}");
        // A night that ends while it runs.
        House.Now.Bring(NightHands.FreeAt(room, new Vector3(1.75f, 0f, State.At.At.z)));
        await Wait(0.6f);
        Bags.Now.Take(Bags.Now.ThingOf(It.Id));
        await Wait(2f);
        BehindAct ran = State.Act;
        Night.Now.State.Seed++;
        await Wait(1f);
        log.AppendLine($"it was {ran}, and in the next night {State.Act}, wild {BehindRun.Now.IsWild(It)}, there is {Bags.Now.State.Things.Count(t => t.What == Good.Behind)}");
        // A save while it runs.
        Bags.Now.Take(Bags.Now.ThingOf(It.Id));
        await Wait(2f);
        string kept = Bags.Now.Keep();
        Bags.Now.GiveBack(kept);
        await Wait(0.5f);
        log.AppendLine($"given back while it ran: {State.Act}, wild {BehindRun.Now.IsWild(It)}, there is {Bags.Now.State.Things.Count(t => t.What == Good.Behind)}");
        // Everybody goes away: back to its throne.
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        for (float t = 0f; t < 40f && State.Act != BehindAct.Sits; t += Time.deltaTime) await Task.Yield();
        log.AppendLine($"alone: {State.Act} at {State.At.At}");
        return log.ToString();
    }

    // How much his body goes up and down while he does nothing.
    static async Task<string> Still(string what)
    {
        await Wait(1f);
        float low = float.MaxValue, high = float.MinValue;
        for (int i = 0; i < 60; i++) { await Task.Yield(); float y = Mine.Eye.position.y; (low, high) = (Mathf.Min(low, y), Mathf.Max(high, y)); }
        string on = string.Join(" ", Physics.OverlapSphere(Mine.transform.position, 0.35f, ~0, QueryTriggerInteraction.Ignore).Select(c => c.name));
        return $"{what}: eye {low:0.00} to {high:0.00}, above it {(Physics.SphereCast(Mine.transform.position + Vector3.up * 0.35f, 0.3f, Vector3.up, out RaycastHit hit, 1.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.name : "nothing")} at {Crew.Now.At(Crew.Now.Me).At}, around {on}\n";
    }

    // Only in his arms, and laid down.
    public static async Task<string> Hold()
    {
        await Begin();
        string before = "";
        for (int i = 0; i < 25 && !It.IsCarried; i++)
        {
            RoomSpot at = State.At;
            House.Now.Bring(NightHands.FreeAt(at.Room, new Vector3(at.At.x + (i == 0 ? 1.75f : 0.9f), 0f, at.At.z)));
            await Wait(0.3f);
            if (i == 0) House.Now.Bring(NightHands.FreeAt(BehindRun.Now.Seat.Room, V(5f, 0f, -6f)));
            if (i == 0) before = await Still("nothing");
            Bags.Now.Take(Bags.Now.ThingOf(It.Id));
            State.IsTired = true;
            await Wait(0.8f);
        }
        House.Now.Bring(NightHands.FreeAt(BehindRun.Now.Seat.Room, V(5f, 0f, -1f)));
        Mine.Look(new Vector2(0f, -28f));
        await Wait(0.5f);
        for (int i = 0; i < 8; i++) { await Wait(0.23f); Shot($"hold{i}"); }
        var log = new StringBuilder(await Still("in his arms"));
        House.Now.Bring(NightHands.FreeAt(BehindRun.Now.Seat.Room, V(5f, 0f, -1f)));
        log.Append(await Still("in his arms, elsewhere"));
        await Wait(0.2f);
        Bags.Now.DropAll(Crew.Now.Me);
        await Wait(1f);
        BagThing thing = It;
        House.Now.Bring(NightHands.FreeAt(thing.At.Room, thing.At.At + V(0.6f, 0f, -1.1f)));
        await Wait(0.4f);
        Eye(Bags.Now.ThingOf(thing.Id).transform.position + Vector3.up * 0.2f);
        for (int i = 0; i < 4; i++) { await Wait(0.3f); Shot($"laid{i}"); }
        await Wait(0.3f);
        return before + log + $"carried and laid down in {House.Now.Rooms[thing.At.Room].Name}";
    }

    // Pushes over what stands there, one after the other.
    public static async Task<string> Pillars()
    {
        var log = new StringBuilder();
        await Begin();
        int room = BehindRun.Now.Seat.Room;
        for (int i = 0; i < BehindRun.Now.Pillars.Length; i++)
        {
            ThronePillar one = BehindRun.Now.Pillars[i];
            RoomSpot from = NightHands.FreeAt(room, one.At + V(i % 3 == 0 ? 1.3f : -1.2f, 0f, i % 2 == 0 ? 0.5f : -1.1f));
            House.Now.Bring(from);
            await Wait(0.7f);
            Eye(one.transform.position + Vector3.up * 0.6f);
            await Wait(0.2f);
            Shot($"pillar{i}_a");
            await Wait(0.1f);
            one.Use(Mine);
            await Wait(0.42f);
            Shot($"pillar{i}_b");
            await Wait(0.6f);
            Eye(one.Model.position);
            await Wait(0.2f);
            Shot($"pillar{i}_c");
            await Wait(0.2f);
            log.AppendLine($"{i}: fell {State.Fell[i]}, solid {one.Solid.enabled} {one.Solid.bounds.size}");
        }
        return log.ToString();
    }
}
