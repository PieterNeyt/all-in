using UnityEngine;

// The chain of a minion: from the floor to his hands, up through the ring of a hook and down to an ankle. One mesh, thick and thin in turns like links.
public class MinionChain
{
    const int Rows = 150, Around = 5, Link = 3;
    const float Thick = 0.012f, Thin = 0.005f, Arc = 0.35f, Most = 12f;
    static readonly Color Iron = new Color(0.13f, 0.11f, 0.1f);

    readonly RopeMesh links = new RopeMesh(new[] { (Rows, Around, Iron) }, new Bounds(Vector3.zero, Vector3.one * Most));
    readonly Transform root;
    readonly MeshRenderer drawn;
    readonly Vector3[] corners = new Vector3[4];

    public MinionChain(Transform under, Material material, int room)
    {
        root = new GameObject("Minion chain").transform;
        root.SetParent(under, false);
        root.gameObject.AddComponent<MeshFilter>().sharedMesh = links.Mesh;
        drawn = root.gameObject.AddComponent<MeshRenderer>();
        drawn.sharedMaterial = material;
        for (int r = 0; r < Rows; r++) links.Cords[0].Wide[r] = r / Link % 2 == 0 ? Thick : Thin;
        House.Mark(root, room);
    }

    public void Remove()
    {
        Object.Destroy(links.Mesh);
        Object.Destroy(root.gameObject);
    }

    // Flies and falls go from 0 to 1: the end of it on its way up to the ring, and from there down to the ankle.
    public void Show(Vector3 hands, Vector3 ring, Vector3 ankle, float floor, float flies, float falls)
    {
        drawn.enabled = flies > 0f;
        if (!drawn.enabled) return;
        Vector3 thrown = Vector3.Lerp(hands, ring, flies) + Vector3.up * (Arc * Mathf.Sin(flies * Mathf.PI));
        (corners[0], corners[1], corners[2], corners[3]) = (new Vector3(hands.x, floor + Thick, hands.z), hands, thrown, Vector3.Lerp(thrown, ankle, falls));
        root.SetPositionAndRotation(hands, Quaternion.identity);
        float length = 0f, gone = 0f;
        for (int i = 1; i < corners.Length; i++) length += (corners[i] - corners[i - 1]).magnitude;
        Vector3[] path = links.Cords[0].Path;
        for (int r = 0, i = 1; r < Rows; r++)
        {
            float at = length * r / (Rows - 1f), part = (corners[i] - corners[i - 1]).magnitude;
            while (i < corners.Length - 1 && at > gone + part)
            {
                gone += part;
                i++;
                part = (corners[i] - corners[i - 1]).magnitude;
            }
            path[r] = Vector3.Lerp(corners[i - 1], corners[i], part < 0.001f ? 1f : (at - gone) / part) - hands;
        }
        links.Show();
    }
}
