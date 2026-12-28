using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor: the trip in the scene of the nights, and a scene to try it alone.
public static class TripSetup
{
    public const string RoomName = "Drug room";
    const string ScenePath = "Assets/Scenes/Trip.unity", LookPath = "Assets/Scenes/Trip look.asset";
    // How big the one in the hand is.
    const float LeastSolid = 0.16f, BiteSize = 0.075f;
    // By TripWhat: the class of the act, and the editor method that makes it with everything in it.
    static readonly (string act, string maker)[] Acts =
    {
        ("FingerAct", "TripPoser.Fingers"), ("MeltAct", "TripPoser.Melt"), ("ThroatAct", "ThroatModels.Add"), ("BalloonAct", null), ("PaperAct", null),
        ("AllFacesAct", null), ("FoldAct", "TripSetup.Fold"), ("TinyAct", null), ("TripFinale", "TripFinaleSetup.Build"), ("ZipperAct", null), ("LandAct", null)
    };

    // After LootSetup and HunterSetup.
    public static void Add(House house, Crew crew)
    {
        var trips = new GameObject("Trips").AddComponent<Trips>();
        trips.Plan = AddPlan(trips.gameObject, crew.View, true, out _);
        trips.gameObject.AddComponent<TripGlow>().Trip = trips.Plan.Trip;
        trips.Shrooms = AddShrooms(house.Rooms[NightRing.Drug]);
        trips.gameObject.AddComponent<TripBody>().Bites = Enumerable.Range(0, Crew.Most * TripRules.Kinds).Select(i =>
        {
            GameObject bite = UnityEngine.Object.Instantiate(trips.Shrooms.First(s => (int)s.Kind == i % TripRules.Kinds).Model, trips.transform);
            bite.name = "Bite";
            Vector3 size = bite.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; }).size;
            bite.transform.localScale *= BiteSize / Mathf.Max(size.x, size.y, size.z);
            UnityEngine.Object.DestroyImmediate(bite.GetComponent<Collider>());
            bite.SetActive(false);
            return bite;
        }).ToArray();
    }

    static Shroom[] AddShrooms(Room room)
    {
        return DrugRoom.Shrooms.Select((one, i) =>
        {
            string path = $"{Model.Folder}/{DrugShrooms.NameOf(one.kind)}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) throw new InvalidOperationException($"No {path}.");
            Transform spot = CastleSetup.Named(room, DrugRoom.ShroomSpot(i));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, spot);
            foreach (Collider old in model.GetComponentsInChildren<Collider>()) UnityEngine.Object.DestroyImmediate(old);
            Bounds all = model.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            var box = model.AddComponent<BoxCollider>();
            (box.center, box.size) = (model.transform.InverseTransformPoint(all.center), Vector3.Max(all.size, Vector3.one * LeastSolid));
            var shroom = spot.gameObject.AddComponent<Shroom>();
            (shroom.Number, shroom.Kind, shroom.Model) = (i, one.kind, model);
            return shroom;
        }).ToArray();
    }

    static TripPlan AddPlan(GameObject on, Camera view, bool isWhole, out string[] missing)
    {
        var plan = on.AddComponent<TripPlan>();
        plan.Trip = on.AddComponent<Tripping>();
        on.AddComponent<TripScreen>();
        (plan.Trip.View, plan.Trip.Parts) = (view, new Tripping.Part[0]);
        on.AddComponent<TripSounds>().Trip = plan.Trip;
        var wrong = new List<string>();
        plan.Acts = Array.ConvertAll(Acts, a => Make(a.act, a.maker, on.transform, wrong));
        missing = wrong.ToArray();
        if (isWhole && missing.Length > 0) throw new InvalidOperationException("The trip misses " + string.Join(", ", missing));
        return plan;
    }

    // By name, so that this compiles before they are all there. Null and a word in wrong when one is not there or misses something.
    static TripAct Make(string name, string maker, Transform parent, List<string> wrong)
    {
        Type type = TypeCache.GetTypesDerivedFrom<TripAct>().FirstOrDefault(t => t.Name == name);
        if (type == null)
        {
            wrong.Add(name);
            return null;
        }
        TripAct act;
        if (maker == null) act = (TripAct)new GameObject(name).AddComponent(type);
        else
        {
            string[] words = maker.Split('.');
            MethodInfo made = typeof(TripSetup).Assembly.GetType(words[0], true).GetMethod(words[1]) ?? throw new InvalidOperationException($"There is no {maker}.");
            act = (TripAct)made.Invoke(null, made.GetParameters().Length == 0 ? null : new object[] { parent });
        }
        act.name = name;
        act.transform.SetParent(parent, false);
        FieldInfo empty = type.GetFields(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(f => IsEmpty(f, act));
        if (empty == null) return act;
        wrong.Add($"{name}.{empty.Name}");
        UnityEngine.Object.DestroyImmediate(act.gameObject);
        return null;
    }

    // The other you is one of the friends.
    public static TripAct Fold()
    {
        Type type = TypeCache.GetTypesDerivedFrom<TripAct>().First(t => t.Name == "FoldAct");
        var act = (TripAct)new GameObject().AddComponent(type);
        type.GetField("Models").SetValue(act, Enumerable.Range(0, Crew.Most).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(CrewSetup.ModelOf((Speaker)i))).ToArray());
        return act;
    }

    // Something of Unity that nobody gave it.
    static bool IsEmpty(FieldInfo field, TripAct act)
    {
        if (field.IsDefined(typeof(NonSerializedAttribute))) return false;
        if (typeof(UnityEngine.Object).IsAssignableFrom(field.FieldType)) return (UnityEngine.Object)field.GetValue(act) == null;
        return field.FieldType.IsArray && (!(field.GetValue(act) is Array all) || all.Length == 0 || all.GetValue(0) is null || all.OfType<UnityEngine.Object>().Any(o => o == null));
    }

    [MenuItem("Hotel/Trip/Scene to try it")]
    public static string Build()
    {
        bool hasRoom = File.Exists($"Assets/Rooms/{RoomName}.prefab");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Room room = CastleSetup.Load(hasRoom ? RoomName : "Crypt");
        // Those ask for a night.
        foreach (Component needs in room.GetComponentsInChildren<Grip>(true).Cast<Component>().Concat(room.GetComponentsInChildren<HidePlace>(true)).Concat(room.GetComponentsInChildren<Stash>(true))) UnityEngine.Object.DestroyImmediate(needs);
        HallScene.Darkness(LookPath);
        MixerSetup.Add();
        Player player = HallScene.Me();
        HallScene.Words(player, out _);
        Camera view = player.Eye.GetComponent<Camera>();
        List<Vector3> free = Free(room, 4);
        (Vector3 place, float turn) = WidestView(room, free);
        player.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        Vector3 ahead = place + player.transform.forward * 3.5f;
        free = free.Where(f => f != place).OrderBy(f => (f - ahead).sqrMagnitude).ToList();
        // The camera hangs on an eye of its own, as in the night.
        Transform eye = new GameObject("Head").transform;
        eye.SetParent(player.transform, false);
        eye.localPosition = Vector3.up * player.EyeHeight;
        player.Eye = eye;
        view.name = "View";
        view.transform.SetParent(eye, false);
        view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        FriendSetup.AddOwnBody(player, CrewSetup.ModelOf(Speaker.Driver), Speaker.Driver).View = view;
        var light = room.GetComponent<RoomLight>();
        (light.Gain, light.Least) = (8f, new Color(1f, 1.1f, 1.3f) * 0.9f);
        var shadows = room.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (new[] { room }, view.transform);

        var tries = new GameObject("Trip").AddComponent<TripTry>();
        tries.Room = room;
        (tries.Player, tries.Plan) = (player, AddPlan(tries.gameObject, view, false, out string[] missing));
        tries.Friends = new[] { Speaker.Nerd, Speaker.Tourist, Speaker.Bro }.Select((who, i) => Friend(who, free[i], view.transform)).ToArray();
        EditorSceneManager.SaveScene(scene, ScenePath);
        string said = $"{ScenePath} in the {room.Name}" + (missing.Length > 0 ? ", WITHOUT " + string.Join(", ", missing) : ", with every act");
        Debug.Log(said);
        return said;
    }

    static TripWanderer Friend(Speaker who, Vector3 place, Transform viewer)
    {
        var root = new GameObject(Plan.Names[(int)who]);
        root.transform.position = place;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CrewSetup.ModelOf(who)));
        Gait gait = FriendSetup.AddGait(root, model, who, 11 + (int)who);
        gait.Face = gait.Walker.gameObject.AddComponent<Face>();
        gait.Face.Find();
        StorySetup.AddVoice(gait, who);
        var friend = root.AddComponent<TripWanderer>();
        (friend.Gait, friend.Voice, friend.Viewer) = (gait, gait.GetComponentInChildren<Voice>(), viewer);
        return friend;
    }

    // From where the most can be seen, and which way: nothing at knee or eye height for as far as possible.
    static (Vector3 place, float turn) WidestView(Room room, List<Vector3> free)
    {
        const float Far = 9f;
        float Clear(Vector3 from, float turn) => new[] { -20f, 0f, 20f }.SelectMany(side => new[] { 0.5f, 1.6f }, (side, up) => Ahead(from + Vector3.up * up, Quaternion.Euler(0f, turn + side, 0f) * Vector3.forward)).Min();
        // A shut door does not stop a ray, the end of the room does.
        float Ahead(Vector3 from, Vector3 way)
        {
            room.Bounds.IntersectRay(new Ray(from + way * 50f, -way), out float back);
            return Mathf.Min(50f - back, Physics.Raycast(from, way, out RaycastHit hit, Far) ? hit.distance : Far);
        }
        return free.SelectMany(p => Enumerable.Range(0, 24), (p, i) => (p, i * 15f)).OrderByDescending(v => Clear(v.p, v.Item2)).First();
    }

    // Where a body fits, the nearest to the middle first and not in each other.
    static List<Vector3> Free(Room room, int least)
    {
        Physics.SyncTransforms();
        var found = new List<Vector3>();
        Bounds size = room.Bounds;
        IEnumerable<Vector3> all = Enumerable.Range(0, 400).Select(i => new Vector3(size.min.x + size.size.x * (i % 20 + 0.5f) / 20f, 0f, size.min.z + size.size.z * (i / 20 + 0.5f) / 20f));
        foreach (Vector3 place in all.OrderBy(p => (p - new Vector3(size.center.x, 0f, size.center.z)).sqrMagnitude))
        {
            if (found.Any(f => (f - place).magnitude < 1.5f) || !Physics.Raycast(place + Vector3.up, Vector3.down, out RaycastHit floor, 1.2f) || Mathf.Abs(floor.point.y) > 0.1f) continue;
            if (Physics.CheckCapsule(place + Vector3.up * 0.55f, place + Vector3.up * 1.5f, 0.4f)) continue;
            found.Add(place + Vector3.up * 0.03f);
        }
        return found.Count >= least ? found : throw new InvalidOperationException($"{room.Name}: no room for {least} people.");
    }
}
