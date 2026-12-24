using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Editor: makes the scene of "Don't look away" from the finished hall. Everything of the story goes out, the light stays the one that is already baked.
// Again after every HallScene.Build, because that makes a new hall and new light.
public static class HuntSetup
{
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Hunt.unity", BouncePath = "Assets/Settings/Hall bounce.asset", WorldPath = "Assets/Net/World.prefab", LinesPath = "Assets/Resources/hunt.json";
    // What stays of the hall. "Door upstairs" holds the leaves that keep the way into the castle shut.
    static readonly string[] Kept = { "Hall", "Bounced light", "ProbeVolumePerSceneData", "Night", "Dust", "Look", "Mirror", "Player", "Second player", "Chain", "Partner", "Pause", "Mixer", "Door upstairs", "Host", "Screen" };
    static readonly string[] Sounds = { "Breath", "Camera flash", "Bell", "Iron maiden shuts", "Cage rattles", "Key picked up", "Door lock", "Blink", "Scare jumps", "Muffled scream", "Hook rail", "Body dragged", "Music won", "Music lost", "Host close", "Bone cracks", "Wet slap", "Cutlery" };

    [MenuItem("Hotel/Hunt/Scene")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(LinesPath) == null) throw new FileNotFoundException($"Put hunt.json at {LinesPath} first.");
        HuntThings.MakeAll();
        AddNet();

        // Over the old one, so that the scene keeps its number.
        var scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (string name in Kept) if (!roots.Any(r => r.name == name)) throw new InvalidOperationException($"The hall has no {name} any more.");
        GameObject[] kept = roots.Where(r => Kept.Contains(r.name)).ToArray();
        foreach (GameObject root in roots.Except(kept)) Object.DestroyImmediate(root);
        GameObject Root(string name) => kept.First(r => r.name == name);
        Transform hall = Root("Hall").transform;
        Transform[] parts = hall.GetComponentsInChildren<Transform>(true);
        Transform In(string name) => parts.First(t => t.name == name);

        // Nothing answers to a touch but the hunt itself.
        foreach (ShutDoor door in Object.FindObjectsByType<ShutDoor>(FindObjectsInactive.Include)) Object.DestroyImmediate(door);
        foreach (Bell bell in Object.FindObjectsByType<Bell>(FindObjectsInactive.Include)) Object.DestroyImmediate(bell);
        Object.DestroyImmediate(Root("Door upstairs").GetComponent<Door>());
        ClearScreen(Root("Screen"));
        var shadows = hall.gameObject.AddComponent<LampShadows>();
        (shadows.Rooms, shadows.Viewer) = (new[] { hall.GetComponent<Room>() }, Root("Partner").GetComponent<Partner>().View.transform);

        // The figure on the gallery would be a second host, but Unease wants one.
        var unease = hall.GetComponent<Unease>();
        unease.Figure = new GameObject("No figure", typeof(MeshFilter), typeof(MeshRenderer));
        unease.Figure.transform.SetParent(hall, false);
        unease.Figure.SetActive(false);

        var host = Root("Host").GetComponent<Gait>();
        // HuntGame puts him in his poses, and nobody hears or sees him walk.
        host.enabled = false;

        NetStage stage = NetSetup.AddStage(Root("Partner").GetComponent<Partner>(), new Door[0], new (Gait, Behaviour)[0], null);
        // For a guest NetStage switches the thoughts of the friends off. Nobody is here, so it gets a head that never wakes up.
        var nobody = new GameObject("No friends");
        nobody.SetActive(false);
        stage.Cast = nobody.AddComponent<NpcCast>();

        var game = new GameObject("Hunt").AddComponent<HuntGame>();
        Transform Put(string model)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
            if (prefab == null) throw new FileNotFoundException($"There is no model {model}.");
            Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            item.SetParent(game.transform, false);
            return item;
        }
        (game.Stage, game.Clock, game.Host) = (stage, In("Great clock").GetComponent<Midnight>(), host);
        game.KeyModels = HuntThings.KeyNames.Select(Put).ToArray();
        game.Portraits = Enumerable.Range(1, 4).Select(i => In($"Portrait {i}")).ToArray();
        // Now and then they hang upside down.
        foreach (Transform part in game.Portraits.SelectMany(p => p.GetComponentsInChildren<Transform>())) part.gameObject.isStatic = false;
        (game.Candle, game.Camera, game.Bell) = (Put("Hunt candle"), Put("Hunt camera"), Put("Desk bell"));
        game.Flame = game.Candle.GetComponentsInChildren<Transform>().First(t => t.name == "Flame");
        game.Moons = parts.Where(t => t.name == "Moon").Select(t => t.GetComponent<Light>()).ToArray();
        // From the underside of the landing.
        Put("Hunt hook").position = HuntRules.Hook + Vector3.up * 4.98f;
        CheckPortraits(game.Portraits);

        var mixer = Root("Mixer").GetComponent<Mixer>();
        foreach (string sound in Sounds)
            if (!mixer.Clips.Any(c => c.name.TrimEnd(' ', '1', '2', '3', '4') == sound)) throw new FileNotFoundException($"The mixer has no sound {sound}.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        ShareLight();
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        // Once more, now with the light of the hall.
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
    }

    static void ClearScreen(GameObject screen)
    {
        foreach (MonoBehaviour part in screen.GetComponents<MonoBehaviour>()) if (part is Arrive || part is Stage) Object.DestroyImmediate(part);
        // HuntScreen brings its own words. The player still writes its hint, even when nobody reads it.
        foreach (Graphic part in screen.GetComponentsInChildren<Graphic>(true)) part.gameObject.SetActive(false);
    }

    // Better now than when somebody hangs there.
    static void CheckPortraits(Transform[] portraits)
    {
        for (int i = 0; i < portraits.Length; i++)
            if (Vector3.Distance(portraits[i].position, HuntRules.Portraits[i].place) > 0.4f) throw new InvalidOperationException($"{portraits[i].name} hangs at {portraits[i].position}, the rules say {HuntRules.Portraits[i].place}.");
    }

    // One more part on the thing that already travels between the computers.
    static void AddNet()
    {
        GameObject world = PrefabUtility.LoadPrefabContents(WorldPath);
        if (world.GetComponent<HuntNet>() == null) world.AddComponent<HuntNet>();
        PrefabUtility.SaveAsPrefabAsset(world, WorldPath);
        PrefabUtility.UnloadPrefabContents(world);
        AssetDatabase.ImportAsset(WorldPath, ImportAssetOptions.ForceUpdate);
    }

    // The bounced light is kept per scene. Both halls stand in the same place, so the new one points to the same cells.
    static void ShareLight()
    {
        var set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(BouncePath);
        string old = AssetDatabase.AssetPathToGUID(HallPath), made = AssetDatabase.AssetPathToGUID(ScenePath);
        if (!set.sceneGUIDs.Contains(made) && !set.TryAddScene(made)) throw new InvalidOperationException("The hunt is already in another set of light.");
        var data = new SerializedObject(set);
        SerializedProperty Find(string path) => data.FindProperty(path) ?? throw new InvalidOperationException($"The set of light has no {path}: this Unity keeps it differently.");
        SerializedProperty cells = Find("m_SerializedPerSceneCellList");
        int from = -1, to = -1;
        for (int i = 0; i < cells.arraySize; i++)
        {
            string scene = cells.GetArrayElementAtIndex(i).FindPropertyRelative("sceneGUID").stringValue;
            if (scene == old) from = i;
            if (scene == made) to = i;
        }
        if (from < 0) throw new InvalidOperationException("The hall has no bounced light yet.");
        if (to < 0)
        {
            // A copy of the hall, with all its cells.
            cells.InsertArrayElementAtIndex(from);
            cells.GetArrayElementAtIndex(from).FindPropertyRelative("sceneGUID").stringValue = made;
        }
        SerializedProperty names = Find("m_SceneBakeData.m_Keys"), values = Find("m_SceneBakeData.m_Values");
        for (int i = 0; i < names.arraySize; i++) if (names.GetArrayElementAtIndex(i).stringValue == made) values.GetArrayElementAtIndex(i).FindPropertyRelative("hasProbeVolume").boolValue = true;
        data.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
    }
}
