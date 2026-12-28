using UnityEditor;
using UnityEngine;

// Editor: puts the cleaning lady together: her body, cart, mop and the sign in her hands, as one prefab.
public static class MaidMake
{
    public const string Path = Model.Folder + "/Cleaning lady.prefab";

    [MenuItem("Hotel/Night/Maid put together")]
    public static void Build()
    {
        var root = new GameObject("Cleaning lady");
        var look = root.AddComponent<MaidLook>();
        Transform Add(string name) => ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab"), root.transform)).transform;
        (look.Body, look.Cart, look.Mop, look.Sign) = (Add(MaidModel.Name), Add(MaidThings.CartName), Add(MaidThings.MopName), Add(MaidThings.SignName));
        look.Sign.gameObject.SetActive(false);
        look.Lamp = look.Cart.Find("Tilt/Lantern/Light").gameObject.AddComponent<Light>();
        // From below, on her chin. No shadows: it is one more lamp in every room.
        (look.Lamp.type, look.Lamp.range, look.Lamp.color, look.Lamp.intensity, look.Lamp.shadows) = (LightType.Point, 3.4f, new Color(1f, 0.72f, 0.36f), 1.15f, LightShadows.None);
        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
    }
}
