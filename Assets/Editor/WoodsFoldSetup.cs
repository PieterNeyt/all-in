using System.Linq;
using UnityEditor;
using UnityEngine;
using static CastleSetup;

// Editor: everything of the woods that bends and grows. Models first (All, after the friends and the dead), then WoodsSetup calls Add.
public static class WoodsFoldSetup
{
    public static GameObject[] All() => WoodsThroatModel.All().Concat(WoodsBarkModel.All()).Concat(WoodsFoldModel.All()).ToArray();

    [MenuItem("Hotel/Woods/What bends")]
    static void Again() => Debug.Log(string.Join("\n", All().Select(m => Model.Report(m, 110000))));

    public static WoodsPart[] Add(Transform woods) => new WoodsPart[] { Throat(woods), Bark(woods), Fold(woods) };

    static T Part<T>(Transform woods, string name) where T : WoodsPart
    {
        var part = new GameObject(name).AddComponent<T>();
        part.transform.SetParent(woods, false);
        return part;
    }

    static Light Lamp(string name, Transform parent, Vector3 place, string color, float intensity, float range, bool hasShadow)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.localPosition = place;
        ColorUtility.TryParseHtmlString(color, out Color shade);
        (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (LightType.Point, shade, intensity, range, hasShadow ? LightShadows.Soft : LightShadows.None);
        lamp.shadowNearPlane = 0.1f;
        return lamp;
    }

    static Renderer Glow(Transform parent, Vector3 place)
    {
        string path = Model.Folder + "/Woods throat glow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/WoodsThroatGlow.shader")), path);
        var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.name = "Glow";
        glow.transform.SetParent(parent, false);
        (glow.transform.localPosition, glow.transform.localScale) = (place, Vector3.one * 6f);
        var shown = glow.GetComponent<MeshRenderer>();
        (shown.sharedMaterial, shown.shadowCastingMode, shown.receiveShadows) = (material, UnityEngine.Rendering.ShadowCastingMode.Off, false);
        return shown;
    }

    static WoodsThroat Throat(Transform woods)
    {
        var throat = Part<WoodsThroat>(woods, "Throat");
        (throat.Inside, throat.Mouth, throat.Middle) = (Put(WoodsThroatModel.Inside, throat.transform), Put(WoodsThroatModel.Mouth, throat.transform), WoodsThroatFlesh.Middle);
        Transform[] Both(string name) => new[] { Named(throat.Inside, name + " L"), Named(throat.Inside, name + " R") };
        (throat.Sleeper, throat.Balls, throat.UpperLids, throat.LowerLids) = (Named(throat.Inside, WoodsThroatModel.Awake), Both("Ball"), Both("Upper"), Both("Lower"));
        throat.Lips = throat.Mouth.GetComponentInChildren<SkinnedMeshRenderer>();
        (throat.Jaw, throat.Gullet) = (Named(throat.Mouth, WoodsThroatModel.Jaw), Named(throat.Mouth, WoodsThroatModel.Gullet));
        (throat.Ahead, throat.Near) = (Lamp("Ahead", throat.Inside, Vector3.zero, "#ff5a34", 1.5f, 6.5f, true), Lamp("Near", throat.Inside, Vector3.zero, "#ffc09a", 0.45f, 3.5f, false));
        throat.Deep = Lamp("Deep", throat.Mouth, new Vector3(0f, 1.15f, 0.1f), "#ff5a24", 9f, 24f, false);
        throat.Beam = Lamp("Beam", throat.Mouth, new Vector3(0f, 1.3f, 1.4f), "#ff7a30", 260f, 75f, false);
        (throat.Beam.type, throat.Beam.spotAngle, throat.Beam.innerSpotAngle) = (LightType.Spot, 44f, 12f);
        throat.Glow = Glow(throat.Mouth, new Vector3(0f, 1.4f, 1.6f));
        throat.Leave();
        return throat;
    }

    static WoodsBark Bark(Transform woods)
    {
        var bark = Part<WoodsBark>(woods, "Bark");
        var dead = new GameObject("Bark on the dead").AddComponent<WoodsBarkDead>();
        bark.Barks = dead.Barks = WoodsBarkModel.Barks();
        return bark;
    }

    static WoodsFold Fold(Transform woods)
    {
        var fold = Part<WoodsFold>(woods, "Fold");
        var fire = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{WoodsFoldModel.Name}.prefab");
        Mesh Of(string name) => fire.transform.Find(name).GetComponent<MeshFilter>().sharedMesh;
        (fold.Ember, fold.Seam, fold.Clay) = (Of(WoodsFoldModel.Ember), Of(WoodsFoldModel.Seam), Model.Clay());
        fold.Fire = Lamp("Burning crease", fold.transform, Vector3.zero, "#ff6a24", 14f, 16f, false);
        fold.Fire.enabled = false;
        return fold;
    }
}
