using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Trunk and head of a friend as a coat: cut open from the crown to the belt, with a lining, and bones that fold both halves away.
public static partial class TripSkinsMaker
{
    const int HeadRows = 5, BodyRows = 7;
    const float ToothApart = 0.0155f, LiningDeep = 0.007f;
    static readonly Paint Lining = Paint.Of("#6b1420", 0.5f), LiningDark = Paint.Of("#1c0508", 0.3f);

    static TripSkins.Suit SuitOf(Transform friend, string name)
    {
        Transform body = Named(friend, "Body"), head = Named(friend, "Head");
        Vector3 skull = head.TransformPoint(0f, 0.17f, -0.002f);
        float neck = head.position.y + 0.015f, low = body.position.y + 0.02f, middle = body.position.z;
        float AxisAt(float y) => y > neck ? skull.z : middle;

        Snips One(IEnumerable<MeshFilter> parts, int level)
        {
            var all = new Snips();
            foreach (MeshFilter part in parts) all.Add(part.sharedMesh, level, friend.worldToLocalMatrix * part.transform.localToWorldMatrix);
            return all;
        }
        MeshFilter[] trunk = { body.GetComponent<MeshFilter>() }, face = PartsOf(head).Where(p => p.name == "Face").ToArray();

        // Every triangle that crosses the seam becomes two.
        Snips Opened(Snips whole)
        {
            bool IsBack(Vector3 p) => p.y > low - 0.08f && p.z < AxisAt(p.y);
            Snips back = whole.Where((p, _) => IsBack(p));
            return whole.Where((p, _) => !IsBack(p)).Add(back.Cut(Vector3.zero, Vector3.right).Each(c => Beside(c, 1f))).Add(back.Cut(Vector3.zero, Vector3.left).Each(c => Beside(c, -1f)));
        }
        // So that the two sides of the seam are never the same point.
        Snips.Corner Beside(Snips.Corner c, float side)
        {
            if (Mathf.Abs(c.Point.x) < 0.0006f) c.Point.x = side * 0.0006f;
            return c;
        }
        // Without the thread round the neck, that would hang across the opening.
        float thread = head.position.y - 0.006f * head.localScale.y;
        Snips Threadless(Snips whole)
        {
            var kept = new Snips();
            for (int i = 0; i < whole.Corners.Count; i += 3) if (Mathf.Abs(whole.Corners[i].Point.y - thread) > 0.03f || whole.Corners[i].Color.maxColorComponent > 0.0125f) for (int k = 0; k < 3; k++) kept.Corners.Add(whole.Corners[i + k]);
            return kept;
        }
        var skins = new[] { Opened(One(trunk, 0)), Opened(Threadless(One(face, 0))) };
        var insides = new[] { Opened(One(trunk, 2)), Opened(Threadless(One(face, 2))) }.Select(s => s.Turned().Each(c =>
        {
            Snips.Corner inside = Snips.Corner.Of(Lining, c.Point - c.Normal * LiningDeep, -c.Normal);
            float deep = Mathf.Clamp01((c.Point.z - AxisAt(c.Point.y)) / 0.05f + 0.35f);
            inside.Color = Color.Lerp(Lining.Color, LiningDark.Color, deep);
            inside.Surface.x = Mathf.Lerp(Lining.Gloss, 0.08f, deep);
            return inside;
        })).ToArray();

        // Rows from the crown down.
        float crown = skins[1].Corners.Where(c => Mathf.Abs(c.Point.x) < 0.02f).Max(c => c.Point.y);
        float[] rows = Enumerable.Range(0, HeadRows).Select(i => Mathf.Lerp(crown - 0.02f, neck - 0.01f, i / (HeadRows - 1f))).Concat(Enumerable.Range(0, BodyRows).Select(i => Mathf.Lerp(neck - 0.02f, low, i / (BodyRows - 1f)))).ToArray();
        float collar = 0f;
        var bones = new List<Vector3> { body.position, head.position };
        for (int r = 0; r < rows.Length; r++)
        {
            bool isHead = r < HeadRows;
            float axis = isHead ? skull.z : middle;
            Snips.Corner[] near = skins[isHead ? 1 : 0].Corners.Where(c => Mathf.Abs(c.Point.y - rows[r]) < 0.035f && c.Point.z < axis + 0.02f).ToArray();
            float wide = near.Max(c => Mathf.Abs(c.Point.x)) * 0.94f, deep = near.Max(c => axis - c.Point.z);
            // At the shoulders only the collar folds away.
            if (isHead) collar = wide;
            else wide = Mathf.Min(wide, collar * (1.35f + 0.5f * (r - HeadRows)));
            foreach (float side in new[] { -1f, 1f })
            {
                bones.Add(V(side * wide, rows[r], axis));
                bones.Add(V(side * wide * 0.74f, rows[r], axis - deep * 0.72f));
            }
        }

        var points = new List<Snips.Corner>();
        var weights = new List<BoneWeight>();
        var triangles = new List<int>();
        foreach (Snips[] pair in new[] { skins, insides })
            for (int k = 0; k < 2; k++)
            {
                var part = new Mesh();
                int from = points.Count;
                List<Snips.Corner> own = pair[k].Into(part);
                points.AddRange(own);
                triangles.AddRange(part.triangles.Select(t => t + from));
                weights.AddRange(own.Select(c => WeightOf(c.Point, k == 1, rows, low, k == 1 ? skull.z : middle)));
                UnityEngine.Object.DestroyImmediate(part);
            }
        var mesh = new Mesh { name = name + " coat", indexFormat = points.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
        Fill(mesh, points, triangles);
        mesh.boneWeights = weights.ToArray();
        mesh.bindposes = bones.ConvertAll(b => Matrix4x4.Translate(-b)).ToArray();
        (Vector3[] seam, Vector3[] outside) = SeamOver(skins, skull, neck, low, middle);
        return new TripSkins.Suit { Mesh = mesh, Bones = bones.ToArray(), HeadRows = HeadRows, HeadTeeth = seam.Count(p => p.y > neck), Seam = seam, Out = outside };
    }

    static BoneWeight WeightOf(Vector3 p, bool isHead, float[] rows, float low, float axis)
    {
        int still = isHead ? 1 : 0;
        var none = new BoneWeight { boneIndex0 = still, weight0 = 1f };
        float back = axis - p.z;
        if (back <= 0f || p.y < low) return none;
        float turn = Mathf.Atan2(Mathf.Abs(p.x), back) * Mathf.Rad2Deg, free = (1f - Mathf.SmoothStep(0f, 1f, (turn - 22f) / 62f)) * Mathf.SmoothStep(0f, 1f, back / 0.04f) * Mathf.SmoothStep(0f, 1f, (p.y - low) / 0.05f);
        if (free <= 0f) return none;
        int first = isHead ? 0 : HeadRows, last = isHead ? HeadRows - 1 : rows.Length - 1, r = first;
        while (r < last - 1 && p.y < rows[r + 1]) r++;
        float down = Mathf.Clamp01(Mathf.InverseLerp(rows[r], rows[r + 1], p.y));
        int side = p.x < 0f ? 0 : 2;
        int Bone(int row, int kind) => 2 + row * 4 + side + kind;
        // First from what stands still to the hinge, then from the hinge to the edge.
        bool isEdge = free > 0.5f;
        float share = isEdge ? free * 2f - 1f : free * 2f;
        if (!isEdge) return new BoneWeight { boneIndex0 = still, weight0 = 1f - share, boneIndex1 = Bone(r, 0), weight1 = share * (1f - down), boneIndex2 = Bone(r + 1, 0), weight2 = share * down };
        return new BoneWeight { boneIndex0 = Bone(r, 0), weight0 = (1f - share) * (1f - down), boneIndex1 = Bone(r + 1, 0), weight1 = (1f - share) * down, boneIndex2 = Bone(r, 1), weight2 = share * (1f - down), boneIndex3 = Bone(r + 1, 1), weight3 = share * down };
    }

    // Where the skin crosses the middle of the back: round the skull, down the neck, down the trunk. A place for every tooth.
    static (Vector3[] seam, Vector3[] outside) SeamOver(Snips[] skins, Vector3 skull, float neck, float low, float middle)
    {
        var walls = new List<(Vector2 a, Vector2 b)>();
        foreach (Snips skin in skins)
            for (int i = 0; i < skin.Corners.Count; i += 3)
            {
                var on = new List<Vector2>();
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = skin.Corners[i + k].Point;
                    if (Mathf.Abs(p.x) < 0.0007f) on.Add(new Vector2(p.z, p.y));
                }
                if (on.Count == 2) walls.Add((on[0], on[1]));
            }
        float Far(Vector2 from, Vector2 way)
        {
            float far = 0f;
            foreach ((Vector2 a, Vector2 b) in walls)
            {
                Vector2 e = b - a, d = a - from;
                float cross = way.x * e.y - way.y * e.x;
                if (Mathf.Abs(cross) < 1e-9f) continue;
                float t = (d.x * e.y - d.y * e.x) / cross, u = (d.x * way.y - d.y * way.x) / cross;
                if (u >= -0.01f && u <= 1.01f && t < 0.45f) far = Mathf.Max(far, t);
            }
            return far;
        }
        var path = new List<Vector2>();
        void Touch(Vector2 from, Vector2 way)
        {
            float far = Far(from, way);
            if (far > 0f) path.Add(from + way * far);
        }
        for (int i = 0; i <= 12; i++)
        {
            float a = (4f + i * 86f / 12f) * Mathf.Deg2Rad;
            Touch(new Vector2(skull.z, skull.y), new Vector2(-Mathf.Sin(a), Mathf.Cos(a)));
        }
        for (float y = skull.y - 0.02f; y > low; y -= 0.02f) Touch(new Vector2(y > neck ? skull.z : middle, y), Vector2.left);
        for (int smooth = 0; smooth < 3; smooth++)
            for (int i = 1; i < path.Count - 1; i++) path[i] = (path[i - 1] + path[i] * 2f + path[i + 1]) / 4f;
        List<Vector3> seam = new List<Vector3>(), outside = new List<Vector3>();
        float gone = 0f, next = 0f;
        for (int i = 1; i < path.Count; i++)
        {
            Vector2 way = path[i] - path[i - 1];
            for (; next < gone + way.magnitude; next += ToothApart)
            {
                Vector2 at = path[i - 1] + way.normalized * (next - gone);
                Vector3 out1 = new Vector3(0f, way.x, -way.y).normalized;
                // Away from the inside, whichever way the path runs.
                if (Vector3.Dot(out1, new Vector3(0f, at.y - (at.y > neck ? skull.y : at.y), at.x - (at.y > neck ? skull.z : middle))) < 0f) out1 = -out1;
                seam.Add(new Vector3(0f, at.y, at.x));
                outside.Add(out1);
            }
            gone += way.magnitude;
        }
        return (seam.ToArray(), outside.ToArray());
    }
}
