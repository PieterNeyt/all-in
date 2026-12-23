using System.IO;
using UnityEditor;
using UnityEngine;

// Editor: puts the host who comes for you himself in the castle, with everything he needs. For CastleSetup.Build.
public static class CatchSetup
{
    public static void Add(Moving castle, HostActor actor, Gait host)
    {
        var late = castle.gameObject.AddComponent<LateCatch>();
        (late.Castle, late.Actor, late.Host) = (castle, actor, host);
        late.Candle = ((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/Models/Puzzle candle.prefab"), castle.transform)).transform;
        foreach (Collider solid in late.Candle.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(solid);
        var lamp = new GameObject("Light of the late host").AddComponent<Light>();
        lamp.transform.SetParent(castle.transform, false);
        (lamp.type, lamp.color, lamp.range, lamp.shadows, lamp.enabled) = (LightType.Point, new Color(1f, 0.62f, 0.32f), 7f, LightShadows.None, false);
        late.Lamp = lamp;
        (late.Scream, late.Hit) = (Everywhere(castle, "He comes"), Everywhere(castle, "He has you"));
    }

    static AudioSource Everywhere(Moving castle, string clip)
    {
        var source = new GameObject(clip).AddComponent<AudioSource>();
        source.transform.SetParent(castle.transform, false);
        (source.clip, source.playOnAwake, source.spatialBlend, source.priority) = (Load<AudioClip>($"Assets/Sounds/{clip}.wav"), false, 0f, 0);
        return source;
    }

    static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException(path);
}
