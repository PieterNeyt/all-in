using UnityEngine;

// The soul of Gerald: his own body (GeraldBody moves it), made of light, with a veil instead of legs. Its origin lies at his hips. SoulCage has it first, SoulFlight takes it along.
public class SoulBody : MonoBehaviour
{
    static readonly int Hips = Shader.PropertyToID("_Hips"), Up = Shader.PropertyToID("_Up"), Heart = Shader.PropertyToID("_Heart"), Strength = Shader.PropertyToID("_Strength");
    static readonly Vector3 HeartAt = new Vector3(0.03f, 0.36f, 0.06f);

    // Moved in the space of the window that he was made for: He stands so that the hips are in the origin.
    public Transform He;
    public GeraldBody Body;
    public Renderer[] Parts;
    public SoulVeil Veil;
    public Renderer VeilLook;

    // From 0 to 1: how much of him there is, how warm his heart burns, and how strong the veil is.
    [System.NonSerialized] public float Seen = 1f, Warm = 0.5f, Veiled = 1f;

    readonly Vector3[] hangs = new Vector3[SoulVeil.Points];
    Material[] looks;
    Material veil;
    (int, int) marked = (-2, -2);

    public float Size => transform.lossyScale.x;
    public Vector3 HeadAt => Body.Head.TransformPoint(0f, 0.17f, 0.08f);
    public Vector3 HeartPlace => Body.Body.TransformPoint(HeartAt);

    // Of a place in the world, for the poses.
    public Vector3 InWindow(Vector3 world) => He.InverseTransformPoint(world);

    void Awake()
    {
        // His own copies: they carry where he is.
        var copies = new System.Collections.Generic.Dictionary<Material, Material>();
        Material Own(Material of) => copies.TryGetValue(of, out Material own) ? own : copies[of] = new Material(of);
        foreach (Renderer part in Parts) part.sharedMaterials = System.Array.ConvertAll(part.sharedMaterials, Own);
        looks = new Material[copies.Count];
        copies.Values.CopyTo(looks, 0);
        VeilLook.sharedMaterial = veil = new Material(VeilLook.sharedMaterial);
    }

    void OnDestroy()
    {
        foreach (Material look in looks) Destroy(look);
        Destroy(veil);
    }

    // The room whose doorway cuts him, -1 for nothing; his light belongs to the room it is in.
    public void Mark(int cut, int lit)
    {
        if (marked == (cut, lit)) return;
        marked = (cut, lit);
        House.Mark(this, cut);
        House.MarkLamp(Body.Lamp, lit);
    }

    public void Show(in GeraldPose pose, float delta)
    {
        Body.Show(pose, delta);
        Vector3 at = Body.Body.position, up = Body.Body.up, heart = HeartPlace;
        foreach (Material look in looks)
        {
            look.SetVector(Hips, new Vector4(at.x, at.y, at.z, Size));
            look.SetVector(Up, up);
            look.SetVector(Heart, new Vector4(heart.x, heart.y, heart.z, Warm));
            look.SetFloat(Strength, Seen);
        }
        veil.SetFloat(Strength, Seen * Veiled);
    }

    // Straight down, slower and slower, and at the bottom it creeps away over whatever is there.
    public void HangVeil(float time, float length, Vector3 eye)
    {
        Vector3 at = Body.Body.TransformPoint(0f, 0.1f, 0f);
        for (int k = 0; k < hangs.Length; k++)
        {
            float d = k / (hangs.Length - 1f);
            hangs[k] = at + Size * (Vector3.down * (length * (1f - Mathf.Pow(1f - d, 1.8f))) + new Vector3(Mathf.Sin(time * 0.7f - d * 3f), 0f, Mathf.Cos(time * 0.53f - d * 2.6f)) * (0.07f * d));
        }
        Veil.Show(hangs, transform.right, Size, new Vector2(0.09f, 0.3f), time, eye, 1f);
    }

    // Mouth and brows, from 0 to 1.
    public void Speak(float open, float round)
    {
        Body.Face.Mouth.Show(open, round);
        Body.Face.Skin.Show(open, Mathf.Clamp01(Body.Brows));
    }
}
