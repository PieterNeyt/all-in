using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the hoods in the woods. After WoodsRobes.Models; Add is called by WoodsSetup.
public static class WoodsRobesSetup
{
    const int Hoods = 24;

    public static WoodsPart[] Add(Transform woods) => new WoodsPart[] { Robes(woods) };

    static Transform Group(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }

    static Material Look(string name, string shader)
    {
        string path = $"{Model.Folder}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find(shader)), path);
        return material;
    }

    static WoodsHoods Robes(Transform woods)
    {
        var hoods = Group("Hoods", woods).gameObject.AddComponent<WoodsHoods>();
        hoods.Robes = Enumerable.Range(0, Hoods).Select(i =>
        {
            Transform one = CastleSetup.Put(WoodsRobes.NameOf(i * 5 % 7 % WoodsRobes.Kinds), hoods.transform);
            // Nobody is as tall as his neighbour, and all of them are a little too tall.
            one.localScale = new Vector3(1f, 1f + 0.05f * Mathf.Sin(i * 2.3f), 1f) * (1.04f + 0.05f * Mathf.Sin(i * 4.1f));
            return one;
        }).ToArray();
        // Its own cloth, with the folds and the filth that are too small for triangles.
        Material cloth = Look("Woods hood cloth", "All In/Woods hood");
        foreach (MeshRenderer part in hoods.GetComponentsInChildren<MeshRenderer>(true)) part.sharedMaterial = cloth;
        hoods.Cowls = hoods.Robes.Select(r => r.Find("Cowl")).ToArray();
        (hoods.Models, hoods.Barks) = (Enumerable.Range(0, Crew.Most).Select(i => AssetDatabase.LoadAssetAtPath<GameObject>(CrewSetup.ModelOf((Speaker)i))).ToArray(), WoodsBarkModel.Barks());
        return hoods;
    }
}
