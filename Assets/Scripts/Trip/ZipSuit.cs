using System;
using UnityEngine;
using UnityEngine.Rendering;

// The skin of a friend as something that is worn: a zipper from the crown to the belt, and two halves that fold away behind it.
public class ZipSuit
{
    // While it runs the halves stand a little apart, this many teeth behind the slider.
    const float Behind = 15f, Ajar = 17f, HingeWide = 74f, EdgeWide = 78f;

    readonly TripSkins.Suit suit;
    readonly Transform[] bones;
    readonly int rows;
    // Which tooth lies beside each row.
    readonly float[] beside;
    readonly Matrix4x4[] teeth;
    readonly Vector3[] places;
    readonly SkinnedMeshRenderer skin;
    readonly Matrix4x4[] slider = new Matrix4x4[1], tab = new Matrix4x4[1];

    public int Teeth => suit.Seam.Length;

    // Wearer has just been made and stands as in the model.
    public ZipSuit(TripDouble wearer)
    {
        suit = TripSkins.Now.Suits[(int)wearer.Who];
        rows = (suit.Bones.Length - 2) / 4;
        Transform root = wearer.Root.transform;
        bones = new Transform[suit.Bones.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i] = new GameObject("Fold").transform;
            bones[i].SetPositionAndRotation(root.TransformPoint(suit.Bones[i]), root.rotation);
            int row = (i - 2) / 4;
            bool isEdge = i >= 2 && (i - 2) % 2 == 1;
            bones[i].SetParent(isEdge ? bones[i - 1] : i == 1 || i >= 2 && row < suit.HeadRows ? wearer.Head : wearer.Body, true);
        }
        places = Array.ConvertAll(bones, b => b.localPosition);
        skin = new GameObject("Coat").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        (skin.sharedMesh, skin.sharedMaterial, skin.bones, skin.rootBone, skin.localBounds, skin.shadowCastingMode) = (suit.Mesh, TripSkins.Now.Clay, bones, bones[0], new Bounds(Vector3.up * 0.3f, Vector3.one * 2f), ShadowCastingMode.On);
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>()) if (part.name == "Body" || part.name == "Face") part.enabled = false;
        beside = new float[rows];
        for (int r = 0; r < rows; r++) beside[r] = Mathf.Max(0, Array.FindIndex(suit.Seam, p => p.y <= suit.Bones[2 + r * 4].y));
        teeth = new Matrix4x4[suit.Seam.Length * 2];
    }

    // The slider is beside this tooth. Wide: from 0 to 1, how far the coat hangs open, from the top down.
    public void Open(float at, float wide)
    {
        for (int r = 0; r < rows; r++)
        {
            float ajar = Mathf.SmoothStep(0f, 1f, (at - beside[r]) / Behind), open = Mathf.SmoothStep(0f, 1f, wide * 1.6f - 0.6f * r / rows);
            // The belt holds it.
            if (r == rows - 1) (ajar, open) = (ajar * 0.3f, open * 0.35f);
            for (int side = 0; side < 2; side++)
            {
                float way = side == 0 ? 1f : -1f;
                bones[2 + r * 4 + side * 2].localRotation = Quaternion.Euler(0f, way * (Ajar * ajar * (1f - open) + HingeWide * open), 0f);
                bones[3 + r * 4 + side * 2].localRotation = Quaternion.Euler(0f, way * EdgeWide * open, 0f);
            }
        }
    }

    // Something inside pushes against it. Each: beside which row, from 0 left to 1 right, and how many metres.
    public void Push(Vector3[] pushes)
    {
        for (int r = 0; r < rows; r++)
            for (int side = 0; side < 2; side++)
            {
                float far = 0f;
                foreach (Vector3 push in pushes) far += push.z * Mathf.Exp(-(r - push.x) * (r - push.x) / 1.6f) * (1f - 0.85f * Mathf.Abs(side - push.y));
                int i = 2 + r * 4 + side * 2;
                bones[i].localPosition = places[i] + new Vector3(side == 0 ? -0.6f : 0.6f, 0f, -0.8f) * far;
            }
    }

    // He is in shreds from now on.
    public void Hide() => skin.enabled = false;

    // Where the edge is now beside this tooth, on the left or on the right.
    public Vector3 Edge(int tooth, int side, out Quaternion turn)
    {
        bool isHead = tooth < suit.HeadTeeth;
        Vector3 p = suit.Seam[tooth];
        int first = isHead ? 0 : suit.HeadRows, last = isHead ? suit.HeadRows - 1 : rows - 1, r = first;
        while (r < last - 1 && p.y < suit.Bones[2 + (r + 1) * 4].y) r++;
        int a = 3 + r * 4 + side * 2, b = a + 4;
        float down = Mathf.Clamp01(Mathf.InverseLerp(suit.Bones[a].y, suit.Bones[b].y, p.y));
        turn = Quaternion.Slerp(bones[a].rotation, bones[b].rotation, down);
        return Vector3.Lerp(bones[a].TransformPoint(p - suit.Bones[a]), bones[b].TransformPoint(p - suit.Bones[b]), down);
    }

    // Swing: degrees the tab is away from hanging still.
    public void Draw(RenderParams look, float at, float swing)
    {
        for (int side = 0; side < 2; side++)
        {
            Vector3 before = Edge(1, side, out _);
            for (int i = 0; i < Teeth; i++)
            {
                Vector3 here = Edge(i, side, out Quaternion turn), up = turn * suit.Out[i], along = i == 0 ? here - before : before - here;
                // The right row lies half a tooth lower, and the other way round.
                teeth[side * Teeth + i] = Matrix4x4.TRS(here - along * (side * 0.5f), Quaternion.LookRotation(side == 0 ? along : -along, up), Vector3.one);
                before = here;
            }
        }
        Graphics.RenderMeshInstanced(look, TripSkins.Now.Tooth, 0, teeth);
        int n = Mathf.Clamp(Mathf.FloorToInt(at), 1, Teeth - 2);
        Vector3 A(int tooth) => (Edge(tooth, 0, out _) + Edge(tooth, 1, out _)) / 2f;
        Vector3 place = Vector3.Lerp(A(n), A(n + 1), at - n), way = A(n - 1) - A(n + 1), out1 = bones[n < suit.HeadTeeth ? 1 : 0].rotation * suit.Out[n];
        slider[0] = Matrix4x4.TRS(place + out1 * 0.002f, Quaternion.LookRotation(way, out1), Vector3.one * 1.25f);
        // It hangs, unless the head is below it.
        Vector3 hangs = Vector3.ProjectOnPlane(Vector3.down, out1) + out1 * 0.12f;
        if (out1.y > 0.8f) hangs = -way.normalized + out1 * 0.12f;
        tab[0] = Matrix4x4.TRS(place + out1 * 0.021f, Quaternion.AngleAxis(swing, out1) * Quaternion.LookRotation(-hangs, out1), Vector3.one * 1.25f);
        Graphics.RenderMeshInstanced(look, TripSkins.Now.Slider, 0, slider);
        Graphics.RenderMeshInstanced(look, TripSkins.Now.Tab, 0, tab);
    }
}
