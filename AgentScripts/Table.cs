using UnityEditor;
using UnityEngine;
// A photo table: puts models in the air, away from everything, and takes them away again.
public static class Table
{
    static GameObject root;
    public static void Put(string names)
    {
        root = new GameObject("Table");
        string[] all = names.Split('|');
        for (int i = 0; i < all.Length; i++)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{all[i]}.prefab"));
            item.transform.SetParent(root.transform);
            item.transform.SetPositionAndRotation(new Vector3(i * 4f, 300f, 0f), Quaternion.Euler(0f, 25f, 0f));
        }
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(root.transform);
        light.type = LightType.Directional;
        light.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
        light.intensity = 1.5f;
    }
    // The holiday picture of the only reviewer, in front of the door.
    public static void Portrait()
    {
        root = new GameObject("Table");
        var item = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/The Reviewer before film.prefab"));
        item.transform.SetParent(root.transform);
        item.transform.SetPositionAndRotation(new Vector3(0.5f, 51.2f, -34f), Quaternion.Euler(0f, 186f, 0f));
        var light = new GameObject("Light").AddComponent<Light>();
        light.transform.SetParent(root.transform);
        light.transform.position = new Vector3(1.2f, 52.4f, -36.2f);
        light.range = 6f;
        light.intensity = 2f;
    }
    public static void Clear() => Object.DestroyImmediate(GameObject.Find("Table"));
}
