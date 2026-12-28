using System;
using UnityEngine;
using UnityEngine.Rendering;

// Everybody who was here before, in a few draws. The nearer you come, the more heads have turned to you.
public class DollShelf : MonoBehaviour
{
    [Serializable]
    public struct Doll
    {
        // Head is -1 for whoever has lost it. Starts: from how far away it looks at you, in metres of the world.
        public int Body, Head;
        public Vector3 At;
        public Vector3 Turn;
        public float Size, Starts;
    }

    const int Levels = 3;
    const float NearTo = 8f, MiddleTo = 24f, Slowly = 6f, MostYaw = 78f, MostPitch = 50f;

    public Material Clay;
    // Necks: where the head stands on each body.
    public Mesh[] Bodies, Heads;
    public Vector3[] Necks;
    public Doll[] Dolls;
    public Bounds Bounds;

    Matrix4x4[] bodies, heads, ready;
    int[] levels;

    void LateUpdate() => Draw(Camera.main.transform.position);

    public void Draw(Vector3 eye)
    {
        if (bodies == null || bodies.Length != Dolls.Length) (bodies, heads, ready, levels) = (new Matrix4x4[Dolls.Length], new Matrix4x4[Dolls.Length], new Matrix4x4[Dolls.Length], new int[Dolls.Length]);
        Matrix4x4 shelf = transform.localToWorldMatrix;
        Vector3 from = transform.InverseTransformPoint(eye);
        float metre = transform.lossyScale.x;
        for (int i = 0; i < Dolls.Length; i++)
        {
            Doll doll = Dolls[i];
            Quaternion turn = Quaternion.Euler(doll.Turn);
            Vector3 neck = doll.At + turn * Necks[doll.Body] * doll.Size, way = Quaternion.Inverse(turn) * (from - neck);
            float far = way.magnitude * metre, looks = Mathf.SmoothStep(0f, 1f, (doll.Starts - far) / Slowly);
            Quaternion look = Quaternion.Euler(looks * Mathf.Clamp(-Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -MostPitch, MostPitch), looks * Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -MostYaw, MostYaw), 0f);
            bodies[i] = shelf * Matrix4x4.TRS(doll.At, turn, Vector3.one * doll.Size);
            heads[i] = shelf * Matrix4x4.TRS(neck, turn * look, Vector3.one * doll.Size);
            levels[i] = far < NearTo ? 0 : far < MiddleTo ? 1 : 2;
        }
        var look3 = new RenderParams(Clay) { receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(transform.TransformPoint(Bounds.center), Bounds.size * metre) };
        for (int level = 0; level < Levels; level++)
        {
            for (int kind = 0; kind < Bodies.Length; kind++) Row(look3, Bodies[kind], kind, level, false);
            for (int kind = 0; kind < Heads.Length; kind++) Row(look3, Heads[kind], kind, level, true);
        }
    }

    void Row(RenderParams look, Mesh mesh, int kind, int level, bool isHead)
    {
        int count = 0;
        for (int i = 0; i < Dolls.Length; i++) if (levels[i] == level && (isHead ? Dolls[i].Head : Dolls[i].Body) == kind) ready[count++] = isHead ? heads[i] : bodies[i];
        if (count == 0) return;
        look.forceMeshLod = Mathf.Min(level * 2, mesh.lodCount - 1);
        Graphics.RenderMeshInstanced(look, mesh, 0, ready, count);
    }
}
