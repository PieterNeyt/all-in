using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// A friend printed on card: pressed flat, cut out with a white edge, and creased where he is going to fold.
public static partial class TripSkinsMaker
{
    const float Border = 0.012f, Pressed = 0.01f, Lip = 0.089f;
    // The chest folds away behind the mouth, not before it.
    const float Behind = -0.008f;
    static readonly Paint White = Paint.Of("#d9d0ba", 0.12f), Grey = Paint.Of("#a59a82", 0.06f), Rim = Paint.Of("#8f846c", 0.05f), Red = Paint.Of("#4d0a0c", 0.35f), Tooth = Paint.Of("#e4d9b8", 0.3f);

    // What is kept of the card lies on the side of all planes.
    class Piece
    {
        public string Name;
        public int Parent;
        public Vector3 Hinge;
        public Transform[] From;
        public (Vector3 at, Vector3 way)[] Planes;
        public float Deep;
    }

    static TripSkins.Card CardOf(Transform friend, string name)
    {
        foreach (Transform joint in friend.GetComponentsInChildren<Transform>(true)) if (TripDouble.Flat(joint.name, joint.localRotation) is Quaternion turn) joint.localRotation = turn;
        Transform body = Named(friend, "Body"), head = Named(friend, "Head");
        float neck = head.position.y, lip = head.TransformPoint(0f, Lip, 0f).y, low = body.position.y - 0.075f, tall = (neck - low) / 3f;
        var pieces = new List<Piece>
        {
            new Piece { Name = "Face", Parent = -1, Hinge = V(0f, neck + 0.17f * head.localScale.y), From = new[] { head }, Planes = new[] { (V(0f, lip), Vector3.up) } },
            new Piece { Name = "Jaw", Hinge = V(0f, neck), From = new[] { head }, Planes = new[] { (V(0f, lip), Vector3.down), (V(0f, neck), Vector3.up) } },
        };
        string[] trunk = { "Chest", "Belly", "Hips" };
        for (int i = 0; i < 3; i++)
        {
            float top = neck - i * tall;
            var planes = new List<(Vector3, Vector3)>();
            if (i > 0) planes.Add((V(0f, top), Vector3.down));
            if (i < 2) planes.Add((V(0f, top - tall), Vector3.up));
            pieces.Add(new Piece { Name = trunk[i], Parent = i == 0 ? 0 : i + 1, Hinge = V(0f, top, i == 0 ? Behind : 0f), From = new[] { body }, Planes = planes.ToArray(), Deep = 0.0006f });
        }
        var tips = new List<Vector3>();
        foreach (string kind in new[] { "arm", "leg" })
            foreach (string side in new[] { " L", " R" })
            {
                Transform upper = Named(friend, $"Upper {kind}{side}"), lower = Named(friend, $"Lower {kind}{side}"), end = Named(friend, (kind == "arm" ? "Hand" : "Foot") + side);
                Vector3 Card(Vector3 p) => V(p.x, p.y);
                Vector3 a = Card(upper.position), b = Card(lower.position), c = Card(end.position), along = (c - a).normalized;
                Vector3 Across(Vector3 way) => V(-way.y, way.x).normalized;
                // An elbow is never quite on the line from shoulder to hand.
                Vector3[] across = { Across(b - a), Across(c - b), Across(c - b) };
                float last = kind == "arm" ? 0.17f : 0.09f;
                // Every arm and every leg is cut lengthwise, so there are eight.
                foreach (float half in new[] { 1f, -1f })
                {
                    Vector3[] on = { a, b, c };
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 way = across[i] * half;
                        var planes = new List<(Vector3, Vector3)> { (i == 0 ? a : b, way) };
                        if (i > 0) planes.Add((on[i], along));
                        if (i < 2) planes.Add((on[i + 1], -along));
                        pieces.Add(new Piece { Name = $"{kind}{side} {(half > 0f ? "a" : "b")}{i}", Parent = i > 0 ? pieces.Count - 1 : kind == "arm" ? 2 : 4, Hinge = on[i] + way * 0.022f, From = new[] { upper, lower, end }, Planes = planes.ToArray(), Deep = 0.0012f });
                    }
                    tips.Add(c + across[2] * (half * 0.022f) + along * last);
                }
            }

        var card = new Snips();
        var owner = new List<int>();
        for (int n = 0; n < pieces.Count; n++)
        {
            Piece piece = pieces[n];
            Snips print = Printed(friend, piece);
            foreach ((Vector3 at, Vector3 way) in piece.Planes) print = print.Cut(at, way);
            if (print.Triangles == 0) throw new InvalidOperationException($"{name}: nothing on {piece.Name}");
            Vector2[] edge = Hull(Hull(print.Corners.Select(c => (Vector2)c.Point)).SelectMany(p => Enumerable.Range(0, 12).Select(k => p + new Vector2(Mathf.Cos(k * Mathf.PI / 6f), Mathf.Sin(k * Mathf.PI / 6f)) * Border)));
            foreach ((Vector3 at, Vector3 way) in piece.Planes) edge = Clip(edge, at, way);
            print.Add(Sheet(edge, -0.0032f - piece.Deep, 0.0014f, White, Grey));
            if (n == 0) print.Add(Mouth(neck, lip, 0.05f * head.localScale.x));
            if (n == 1) print.Add(Teeth(lip, 0.05f * head.localScale.x, -1f, -0.0051f));
            card.Add(print);
            for (int i = 0; i < print.Triangles; i++) owner.Add(n);
        }
        return new TripSkins.Card { Mesh = Boned(card, owner, pieces, name + " card"), Flaps = pieces.ConvertAll(p => new TripSkins.Flap { Name = p.Name, Parent = p.Parent, Hinge = p.Hinge }).ToArray(), Tips = tips.ToArray(), Tall = neck + 0.33f * head.localScale.y };
    }

    // The light of the photograph is in the print, because card has none of its own.
    static Snips Printed(Transform friend, Piece piece)
    {
        var all = new Snips();
        foreach (Transform joint in piece.From)
            foreach (MeshFilter part in joint.name == "Head" ? PartsOf(joint) : new[] { joint.GetComponent<MeshFilter>() })
                all.Add(part.sharedMesh, part.name == "Face" ? 0 : 1, friend.worldToLocalMatrix * part.transform.localToWorldMatrix);
        Vector3 lamp = new Vector3(-0.35f, 0.6f, 0.72f).normalized;
        return all.Where((_, normal) => normal.z > 0.04f).Each(c =>
        {
            float light = 0.5f + 1.05f * Mathf.Max(0f, Vector3.Dot(c.Normal, lamp));
            Color.RGBToHSV(c.Color, out float hue, out float full, out float bright);
            c.Color = Color.HSVToRGB(hue, Mathf.Min(1f, full * 1.2f), bright) * (light * 1.7f);
            c.Second = new Vector4(c.Second.x * light * 1.7f, c.Second.y * light * 1.7f, c.Second.z * light * 1.7f, c.Second.w);
            c.Surface.x = 0.32f;
            c.Surface.y = 0f;
            c.Point.z *= Pressed;
            c.Normal = Vector3.Lerp(Vector3.forward, c.Normal, 0.18f).normalized;
            return c;
        });
    }

    static Snips Sheet(Vector2[] edge, float front, float thick, Paint face, Paint back)
    {
        var sheet = new Snips();
        Vector3 At(Vector2 p, float z) => V(p.x, p.y, z);
        for (int i = 2; i < edge.Length; i++)
        {
            sheet.Add(Snips.Corner.Of(face, At(edge[0], front), Vector3.forward), Snips.Corner.Of(face, At(edge[i - 1], front), Vector3.forward), Snips.Corner.Of(face, At(edge[i], front), Vector3.forward));
            sheet.Add(Snips.Corner.Of(back, At(edge[0], front - thick), Vector3.back), Snips.Corner.Of(back, At(edge[i], front - thick), Vector3.back), Snips.Corner.Of(back, At(edge[i - 1], front - thick), Vector3.back));
        }
        for (int i = 0; i < edge.Length; i++)
        {
            Vector2 a = edge[i], b = edge[(i + 1) % edge.Length];
            Vector3 way = V(b.y - a.y, a.x - b.x).normalized;
            Snips.Corner fa = Snips.Corner.Of(Rim, At(a, front), way), fb = Snips.Corner.Of(Rim, At(b, front), way), ba = Snips.Corner.Of(Rim, At(a, front - thick), way), bb = Snips.Corner.Of(Rim, At(b, front - thick), way);
            sheet.Add(fa, ba, bb);
            sheet.Add(fa, bb, fb);
        }
        return sheet;
    }

    // Behind the jaw: dark red, and teeth like a paper saw.
    static Snips Mouth(float neck, float lip, float half)
    {
        Snips mouth = Sheet(new[] { new Vector2(-half * 1.25f, lip + 0.01f), new Vector2(half * 1.25f, lip + 0.01f), new Vector2(half * 1.1f, neck + 0.012f), new Vector2(-half * 1.1f, neck + 0.012f) }.Reverse().ToArray(), -0.0056f, 0.0008f, Red, Grey);
        return mouth.Add(Teeth(lip, half, 1f, -0.0048f));
    }

    static Snips Teeth(float lip, float half, float down, float z)
    {
        var teeth = new Snips();
        const int Many = 7;
        for (int i = 0; i < Many; i++)
        {
            float wide = half * 2f / Many, x = -half + i * wide, deep = 0.026f * (0.75f + 0.25f * Mathf.Sin(i * 2.6f));
            Vector3 a = V(x, lip, z), b = V(x + wide, lip, z), c = V(x + wide / 2f, lip - down * deep, z);
            Snips.Corner Of(Vector3 p) => Snips.Corner.Of(Tooth, p, Vector3.forward);
            if (down > 0f) teeth.Add(Of(a), Of(c), Of(b)); else teeth.Add(Of(a), Of(b), Of(c));
        }
        return teeth;
    }

    // Around the outside, against the clock seen from +z.
    static Vector2[] Hull(IEnumerable<Vector2> points)
    {
        Vector2[] all = points.OrderBy(p => p.x).ThenBy(p => p.y).ToArray();
        float Side(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
        List<Vector2> Half(IEnumerable<Vector2> row)
        {
            var kept = new List<Vector2>();
            foreach (Vector2 p in row)
            {
                while (kept.Count > 1 && Side(kept[kept.Count - 2], kept[kept.Count - 1], p) <= 1e-9f) kept.RemoveAt(kept.Count - 1);
                kept.Add(p);
            }
            kept.RemoveAt(kept.Count - 1);
            return kept;
        }
        return Half(all).Concat(Half(all.Reverse())).ToArray();
    }

    static Vector2[] Clip(Vector2[] edge, Vector2 at, Vector2 way)
    {
        var kept = new List<Vector2>();
        for (int i = 0; i < edge.Length; i++)
        {
            Vector2 a = edge[i], b = edge[(i + 1) % edge.Length];
            float da = Vector2.Dot(a - at, way), db = Vector2.Dot(b - at, way);
            if (da >= 0f) kept.Add(a);
            if (da >= 0f != db >= 0f) kept.Add(Vector2.Lerp(a, b, da / (da - db)));
        }
        return kept.ToArray();
    }

    static Mesh Boned(Snips card, List<int> owner, List<Piece> pieces, string name)
    {
        // Welded flap by flap, one after the other.
        var mesh = new Mesh { name = name };
        var points = new List<Snips.Corner>();
        var bones = new List<BoneWeight>();
        var triangles = new List<int>();
        for (int n = 0; n < pieces.Count; n++)
        {
            var one = new Snips();
            for (int i = 0; i < owner.Count; i++) if (owner[i] == n) one.Add(card.Corners[i * 3], card.Corners[i * 3 + 1], card.Corners[i * 3 + 2]);
            var part = new Mesh();
            int from = points.Count;
            points.AddRange(one.Into(part));
            triangles.AddRange(part.triangles.Select(t => t + from));
            while (bones.Count < points.Count) bones.Add(new BoneWeight { boneIndex0 = n, weight0 = 1f });
            UnityEngine.Object.DestroyImmediate(part);
        }
        Fill(mesh, points, triangles);
        mesh.boneWeights = bones.ToArray();
        mesh.bindposes = pieces.ConvertAll(p => Matrix4x4.Translate(-p.Hinge)).ToArray();
        return mesh;
    }

    static void Fill(Mesh mesh, List<Snips.Corner> points, List<int> triangles)
    {
        mesh.SetVertices(points.ConvertAll(c => c.Point));
        mesh.SetNormals(points.ConvertAll(c => c.Normal));
        mesh.SetColors(points.ConvertAll(c => c.Color));
        mesh.SetUVs(0, points.ConvertAll(c => c.Surface));
        mesh.SetUVs(2, points.ConvertAll(c => c.Second));
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
    }
}
