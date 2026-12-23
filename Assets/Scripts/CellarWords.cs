using UnityEngine;

// A few words by hand on a thing: a name on a sandwich, a card on a table, a sign. Read from -z of this object.
public class CellarWords : MonoBehaviour
{
    [TextArea] public string Words;
    // Metres in one unit of Ink, and how wide the lines may become.
    public float Size, Wide;
    public bool IsOfHost;
    public Material Clay;

    Mesh mesh;

    void Awake()
    {
        var ink = new Ink(Words.Length * 7 + 3);
        float y = 0f;
        foreach (string line in Words.Split('\n')) y -= ink.Write(IsOfHost ? Pen.Host : Pen.Round, line, new Vector2(-Wide / 2f, y), Size, Wide, true);
        // In the middle of its place.
        for (int i = 0; i < ink.Points.Count; i++) ink.Points[i] -= new Vector3(0f, y / 2f, 0f);
        mesh = ink.ToMesh(null);
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var part = gameObject.AddComponent<MeshRenderer>();
        (part.sharedMaterial, part.shadowCastingMode) = (Clay, UnityEngine.Rendering.ShadowCastingMode.Off);
    }

    void OnDestroy() => Destroy(mesh);
}
