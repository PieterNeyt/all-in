using UnityEngine;
using UnityEngine.Rendering;

// A few words by hand that can change. Read from -z.
public class Scribble : MonoBehaviour
{
    const float Lasts = 1.8f;
    static readonly Pen Gold = new Pen { Color = new Color(0.95f, 0.62f, 0.16f), Shake = 0.2f, Wide = 0.85f };

    Mesh mesh;
    Pen pen = Pen.Round;
    float size, left = float.PositiveInfinity;

    public static Scribble Make(Transform parent, Material clay, float size)
    {
        var scribble = new GameObject("Scribble", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<Scribble>();
        scribble.transform.SetParent(parent, false);
        (scribble.size, scribble.mesh) = (size, new Mesh { name = "Scribble" });
        scribble.GetComponent<MeshFilter>().sharedMesh = scribble.mesh;
        var look = scribble.GetComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (clay, ShadowCastingMode.Off);
        return scribble;
    }

    // What a piece was worth: it floats up in front of whoever looks, and is gone.
    public static void Rise(Transform parent, Material clay, string words, Vector3 place, Transform eye)
    {
        Scribble scribble = Make(parent, clay, 0.016f);
        (scribble.pen, scribble.left) = (Gold, Lasts);
        scribble.Say(words);
        scribble.transform.SetPositionAndRotation(place, Quaternion.LookRotation(place - eye.position));
    }

    public void Say(string words)
    {
        var ink = new Ink(words.Length + 3);
        float wide = Ink.Wide(words) * size;
        ink.Write(pen, words, new Vector2(-wide / 2f, Ink.LineHigh * size / 2f), size, wide + size, false);
        ink.ToMesh(mesh);
    }

    void Update()
    {
        if (left == float.PositiveInfinity) return;
        left -= Time.deltaTime;
        transform.position += Vector3.up * 0.16f * Time.deltaTime;
        transform.localScale = Vector3.one * Mathf.Clamp01(left / 0.3f);
        if (left <= 0f) Destroy(gameObject);
    }

    void OnDestroy() => Destroy(mesh);
}
