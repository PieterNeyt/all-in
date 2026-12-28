using UnityEngine;
using UnityEngine.Rendering;

// The old drawing of his body beside the shop. What Gerald has back fills with red ink, from one spot outwards.
public class BodyChart : MonoBehaviour
{
    // Seconds: he looks at what he got and puts it on first, and then the ink takes its time.
    const float After = 6f, Flows = 5f;

    // By part, from Good.Brain. Its triangles stand in the order in which the ink reaches them.
    public MeshFilter[] Inks;
    public Material Clay;
    public Transform CountAt;

    readonly Mesh[] meshes = new Mesh[GeraldGrowth.All];
    readonly int[] corners = new int[GeraldGrowth.All];
    readonly float[] flowed = new float[GeraldGrowth.All];
    Scribble count;
    int deals, written = -1;

    void Awake()
    {
        for (int i = 0; i < Inks.Length; i++)
        {
            // Inks of its own: how much of it is drawn changes while the game runs.
            meshes[i] = Inks[i].mesh;
            corners[i] = (int)meshes[i].GetIndexCount(0);
            Inks[i].gameObject.SetActive(false);
        }
        count = Scribble.Make(CountAt, Clay, 0.0052f);
        count.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
    }

    void OnDestroy()
    {
        foreach (Mesh mesh in meshes) Destroy(mesh);
    }

    void Update()
    {
        ShopState shop = Shop.Now.State;
        bool isSeen = House.Now.Here == Night.Now.Bedroom, isJustNow = shop.Deals != deals && shop.Deal == ShopDeal.Part;
        deals = shop.Deals;
        for (int i = 0; i < Inks.Length; i++)
        {
            bool isHis = (shop.Parts >> i & 1) != 0;
            if (isHis && isJustNow && isSeen && shop.With == Good.Brain + (byte)i) flowed[i] = -After / Flows;
            else if (isHis && flowed[i] == 0f) flowed[i] = 1f;
            else if (isHis && flowed[i] < 1f) flowed[i] = isSeen ? Mathf.Min(1f, flowed[i] + Time.deltaTime / Flows) : 1f;
            else if (!isHis) flowed[i] = 0f;
            Show(i, Mathf.Clamp01(flowed[i]));
        }
        int whole = 0;
        foreach (float one in flowed) if (one > 0.5f) whole++;
        if (whole == written) return;
        written = whole;
        count.Say($"{whole} / {GeraldGrowth.All} parts");
    }

    readonly int[] shown = new int[GeraldGrowth.All];

    void Show(int part, float much)
    {
        // Slower the wider it gets, as ink in paper does.
        int now = Mathf.RoundToInt(corners[part] / 3 * Mathf.Sin(much * Mathf.PI / 2f)) * 3;
        if (now == shown[part]) return;
        shown[part] = now;
        Inks[part].gameObject.SetActive(now > 0);
        if (now > 0) meshes[part].SetSubMesh(0, new SubMeshDescriptor(0, now), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
    }
}
