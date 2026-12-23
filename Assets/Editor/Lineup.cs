using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The room where new models stand next to each other to be judged. Always the same scene file.
public static class Lineup
{
    const string ScenePath = "Assets/Scenes/Lineup.unity";
    const string Look = "Assets/Settings/Lineup.asset";

    public static string Room()
    {
        Directory.CreateDirectory("Assets/Scenes");
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.34f, 0.36f, 0.4f);
        RenderSettings.ambientEquatorColor = new Color(0.25f, 0.24f, 0.25f);
        RenderSettings.ambientGroundColor = new Color(0.13f, 0.11f, 0.1f);
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;

        var studio = new Model("Studio");
        var walls = new Sculpt();
        Paint wall = Paint.Of("#77787c", 0.15f);
        walls.Box(wall, new Vector3(9f, -0.05f, 0f), new Vector3(17f, 0.05f, 5f));
        walls.Box(wall, new Vector3(9f, 2f, -2.4f), new Vector3(17f, 2.1f, 0.05f));
        studio.Part("Walls", null, Vector3.zero, walls);
        PrefabUtility.InstantiatePrefab(studio.Save());

        // The models look along +z, towards the camera.
        Shine("Key", new Vector3(38f, 205f, 0f), new Color(1f, 0.95f, 0.88f), 1.5f).shadows = LightShadows.Soft;
        Shine("Rim", new Vector3(25f, 40f, 0f), new Color(0.6f, 0.75f, 1f), 0.6f);

        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.transform.SetPositionAndRotation(new Vector3(1.8f, 1.25f, 4.2f), Quaternion.Euler(4f, 180f, 0f));
        camera.fieldOfView = 45f;
        camera.backgroundColor = Color.black;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.gameObject.AddComponent<AudioListener>();
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        AssetDatabase.DeleteAsset(Look);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, Look);
        var tone = profile.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.Neutral);
        AssetDatabase.AddObjectToAsset(tone, profile);
        new GameObject("Look").AddComponent<UnityEngine.Rendering.Volume>().sharedProfile = profile;

        EditorSceneManager.SaveScene(scene, ScenePath);
        return ScenePath;
    }

    static Light Shine(string name, Vector3 turn, Color color, float intensity)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(turn);
        light.color = color;
        light.intensity = intensity;
        return light;
    }

    // Puts a finished model in its place, instead of the previous try, and looks at it.
    public static string Show(GameObject prefab, Vector3 place, int budget, float turn = 0f)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open the lineup first.");
        foreach (GameObject old in scene.GetRootGameObjects().Where(o => o.name == prefab.name || o.name == prefab.name + " label").ToArray()) Object.DestroyImmediate(old);
        var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        item.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));

        var label = new GameObject(prefab.name + " label").AddComponent<TextMesh>();
        label.font = Fonts.Words;
        label.GetComponent<MeshRenderer>().sharedMaterial = label.font.material;
        label.text = prefab.name;
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 60;
        label.characterSize = 0.011f;
        label.transform.SetPositionAndRotation(new Vector3(place.x, 0.06f, 0.75f), Quaternion.Euler(35f, 180f, 0f));

        EditorSceneManager.SaveScene(scene);
        SceneView view = SceneView.lastActiveSceneView;
        if (view != null)
        {
            Bounds bounds = item.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            view.sceneLighting = true;
            view.LookAt(bounds.center, Quaternion.Euler(6f, 195f, 0f), bounds.extents.magnitude * 1.15f, false);
        }
        return Model.Report(prefab, budget);
    }
}
