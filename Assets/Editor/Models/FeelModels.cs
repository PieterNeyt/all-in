using System.Linq;
using UnityEditor;
using UnityEngine;

// What falls from the ceiling at his steps: a handful of grit, thrown about many times over.
public static class FeelModels
{
    const string Name = "Falling dust";
    const int Specks = 14;
    static readonly Paint Lime = Paint.Of("#b3a68f", 0.05f, 0f, 0.03f);

    [MenuItem("Hotel/Parts/Falling dust")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make()
    {
        var chance = new System.Random(5);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());
        var sculpt = new Sculpt();
        for (int i = 0; i < Specks; i++)
        {
            float half = R(0.002f, 0.0055f) * (i == 0 ? 1.8f : 1f);
            Vector3 foot = new Vector3(R(-0.03f, 0.03f), R(-0.09f, 0.09f), R(-0.03f, 0.03f));
            sculpt.Prism(Lime.Times(R(0.7f, 1.15f)), foot, new Vector2(half, half), foot + new Vector3(half * 0.4f, half * R(1.2f, 2.4f), 0f), new Vector2(half * 0.5f, half * 0.7f), Quaternion.Euler(R(0f, 360f), R(0f, 360f), 0f));
        }
        var model = new Model(Name);
        model.Living("Dust", null, sculpt, sculpt);
        model.Save();
        return $"dust {Mesh().GetIndexCount(0) / 3} triangles";
    }

    public static Mesh Mesh() => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Name}.prefab").GetComponentsInChildren<MeshFilter>().First().sharedMesh;
}
