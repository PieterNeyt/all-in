using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The bark of WoodsBarkShapes for each of the friends, alive and dead, on the skin of their own models. After Friends and Dead friends.
public static class WoodsBarkModel
{
    const string SkinPath = Model.Folder + "/Woods bark.mat";

    public static string NameOf(int who) => $"Woods bark {who}";
    public static GameObject[] Barks() => Enumerable.Range(0, Crew.Most).Select(who => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{NameOf(who)}.prefab")).ToArray();

    // In the order of Speaker.
    static readonly Person[] Living = { People.Friends[1], People.Friends[0], People.Friends[2], People.Friends[3] };

    // Skin, and everything that is woven. Not glass, metal, eyes and hair.
    static readonly Pattern[] Soil = { Pattern.Skin, Pattern.Cloth, Pattern.Plain };

    public static GameObject[] All() => Enumerable.Range(0, Crew.Most).Select(Build).ToArray();

    [MenuItem("Hotel/Woods/Bark")]
    static void Again() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 90000))));

    static Material Skin()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(SkinPath);
        if (material != null) return material;
        material = new Material(Shader.Find("All In/Woods bark"));
        AssetDatabase.CreateAsset(material, SkinPath);
        return material;
    }

    static GameObject Build(int who)
    {
        var root = new GameObject(NameOf(who));
        var living = AssetDatabase.LoadAssetAtPath<GameObject>(CrewSetup.ModelOf((Speaker)who));
        var dead = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{Goods.Of(Goods.BodyOf(who)).Name}.prefab").GetComponent<BodyLook>();
        MeshFilter On(string name) => living.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == name);
        Grow("Face", On("Face"), WoodsBarkShapes.Place.Face);
        Grow("Body", On("Body"), WoodsBarkShapes.Place.Chest);
        foreach (string side in new[] { " L", " R" })
        {
            Grow("Lower arm" + side, On("Lower arm" + side), WoodsBarkShapes.Place.Arm);
            Grow("Hand" + side, On("Hand" + side), WoodsBarkShapes.Place.Hand);
            Transform fist = On("Hand" + side).transform.Find("Fist");
            if (fist != null) Grow("Fist" + side, fist.GetComponent<MeshFilter>(), WoodsBarkShapes.Place.Hand);
        }
        foreach (GameObject lies in new[] { dead.Lying, dead.Carried }) Grow(lies.name, lies.GetComponent<MeshFilter>(), WoodsBarkShapes.Place.Dead);
        return DollMesh.Save(root);

        void Grow(string name, MeshFilter on, WoodsBarkShapes.Place place)
        {
            Mesh skin = on.sharedMesh;
            var seconds = new System.Collections.Generic.List<Vector4>();
            skin.GetUVs(2, seconds);
            bool Grows(int i) => place == WoodsBarkShapes.Place.Face ? seconds[i].w == (float)Pattern.Skin : Array.IndexOf(Soil, (Pattern)Mathf.RoundToInt(seconds[i].w)) >= 0;
            var bark = new WoodsBarkShapes(skin.vertices, skin.normals, skin.GetTriangles(0, 0, true), Grows, place, PersonHead.EyeAt(Living[who], 1f), 100 * who + root.transform.childCount);
            Mesh mesh = bark.Shape.ToMesh(name);
            mesh.SetUVs(2, Enumerable.Range(0, mesh.vertexCount).Select(i => new Vector4(0f, 0f, 0f, i < bark.CrustEnd ? 0f : 1f)).ToArray());
            mesh.SetUVs(3, bark.Own);
            MeshRenderer look = DollMesh.Show(name, root.transform, DollMesh.Made(mesh));
            look.sharedMaterial = Skin();
            look.shadowCastingMode = place == WoodsBarkShapes.Place.Hand ? ShadowCastingMode.Off : ShadowCastingMode.On;
        }
    }
}
