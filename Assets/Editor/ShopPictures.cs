using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Editor: one picture of everything there is to buy and to sell, made in one go from the models themselves. For ShopPage.
public static class ShopPictures
{
    const string Path = "Assets/Models/Shop pictures.asset";
    const int Cell = 128;
    // How much of its cell a thing fills.
    const float Fills = 0.86f;
    // Up: the mist of the shader gets thicker below its floor.
    static readonly Vector3 Far = new Vector3(0f, 3000f, 0f);

    // Models by Good; nothing for None, and luggage has a model for every kind and never lies in a slot or a shop.
    public static Texture2D Make(GameObject[] models)
    {
        int across = Shop.PicturesAcross, up = Shop.PicturesUp, wide = across * Cell, high = up * Cell;
        var stage = new GameObject("Shop pictures");
        stage.transform.position = Far;
        for (int i = 1; i < models.Length; i++) if ((Good)i != Good.Proof) Put(models[i], (Good)i, stage.transform, new Vector3(i % across - (across - 1) / 2f, i / across - (up - 1) / 2f, 0f));
        AddLamp(stage.transform, new Vector3(35f, 30f, 0f), 2.6f, new Color(1f, 0.93f, 0.82f));
        AddLamp(stage.transform, new Vector3(-10f, -55f, 0f), 1.1f, new Color(0.8f, 0.88f, 1f));
        var eye = new GameObject("Eye").AddComponent<Camera>();
        eye.transform.SetParent(stage.transform, false);
        eye.transform.localPosition = Vector3.back * 5f;
        (eye.orthographic, eye.orthographicSize, eye.aspect, eye.nearClipPlane, eye.farClipPlane, eye.allowHDR) = (true, up / 2f, across / (float)up, 0.1f, 10f, false);
        (eye.clearFlags, eye.backgroundColor) = (CameraClearFlags.SolidColor, Color.clear);
        eye.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        eye.targetTexture = target;
        eye.Render();
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = target;
        var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { name = "Shop pictures", wrapMode = TextureWrapMode.Clamp };
        picture.ReadPixels(new Rect(0f, 0f, wide, high), 0, 0);
        RenderTexture.active = before;
        picture.Apply();
        eye.targetTexture = null;
        Object.DestroyImmediate(stage);
        Object.DestroyImmediate(target);
        EditorUtility.CompressTexture(picture, TextureFormat.DXT5, TextureCompressionQuality.Best);
        AssetDatabase.DeleteAsset(Path);
        AssetDatabase.CreateAsset(picture, Path);
        return picture;
    }

    static void AddLamp(Transform stage, Vector3 turn, float power, Color color)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(stage, false);
        lamp.transform.localRotation = Quaternion.Euler(turn);
        (lamp.type, lamp.intensity, lamp.color, lamp.shadows) = (LightType.Directional, power, color, LightShadows.None);
    }

    // From its front, a little from the side and from above, as large as the cell.
    static void Put(GameObject model, Good good, Transform stage, Vector3 middle)
    {
        Transform turned = new GameObject(good.ToString()).transform;
        turned.SetParent(stage, false);
        Object.Instantiate(model, turned).transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        turned.localRotation = Quaternion.Euler(-18f, 0f, 0f) * Quaternion.Euler(0f, 205f, 0f);
        Bounds all = Around(turned);
        turned.localScale = Vector3.one * (Fills / Mathf.Max(all.size.x, all.size.y));
        turned.position += stage.TransformPoint(middle) - Around(turned).center;
    }

    // Around the points themselves: the box of a turned box is too big.
    static Bounds Around(Transform root)
    {
        Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
        foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>())
            foreach (Vector3 corner in part.sharedMesh.vertices)
            {
                Vector3 point = part.transform.TransformPoint(corner);
                (low, high) = (Vector3.Min(low, point), Vector3.Max(high, point));
            }
        var all = new Bounds();
        all.SetMinMax(low, high);
        return all;
    }
}
