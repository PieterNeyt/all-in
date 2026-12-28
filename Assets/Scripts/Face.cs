using System.Collections.Generic;
using UnityEngine;

// A face that can talk, look and blink. Whoever uses it decides when.
public class Face : MonoBehaviour
{
    // Unity moves blend shapes once a frame, but a film asks for its own moments. So the points are moved here.
    [System.Serializable]
    public class Shape
    {
        public MeshFilter Filter;
        public Mesh Source;
        // The same points as another body has them, for whoever grows. See Become.
        public Mesh[] Others = new Mesh[0];
        Mesh copy;
        Vector3[] rest, now, first, second, normals;
        Color[] colors;
        Look[] looks;
        float shownOne, shownTwo;

        class Look
        {
            public Vector3[] Rest, First, Second, Normals;
            public Color[] Colors;
            public List<Vector4> Surfaces = new List<Vector4>(), Seconds = new List<Vector4>();

            public Look(Mesh of)
            {
                (Rest, Normals, Colors) = (of.vertices, of.normals, of.colors);
                (First, Second) = (new Vector3[Rest.Length], new Vector3[Rest.Length]);
                if (of.blendShapeCount > 0) of.GetBlendShapeFrameVertices(0, 0, First, null, null);
                if (of.blendShapeCount > 1) of.GetBlendShapeFrameVertices(1, 0, Second, null, null);
                of.GetUVs(0, Surfaces);
                of.GetUVs(2, Seconds);
            }
        }

        void Begin()
        {
            if (copy != null) return;
            copy = Instantiate(Source);
            Filter.sharedMesh = copy;
            var own = new Look(Source);
            (rest, first, second) = (own.Rest, own.First, own.Second);
            now = new Vector3[rest.Length];
        }

        public void Show(float one, float two)
        {
            Begin();
            (shownOne, shownTwo) = (one, two);
            for (int i = 0; i < rest.Length; i++) now[i] = rest[i] + first[i] * one + second[i] * two;
            copy.SetVertices(now);
        }

        // Part of the way from one of the others to another. Patterns change at once, halfway.
        public void Become(int from, int to, float part)
        {
            Begin();
            looks ??= new Look[Others.Length];
            Look a = looks[from] ??= new Look(Others[from]), b = looks[to] ??= new Look(Others[to]);
            normals ??= new Vector3[rest.Length];
            colors ??= new Color[rest.Length];
            for (int i = 0; i < rest.Length; i++)
            {
                rest[i] = Vector3.LerpUnclamped(a.Rest[i], b.Rest[i], part);
                first[i] = Vector3.LerpUnclamped(a.First[i], b.First[i], part);
                second[i] = Vector3.LerpUnclamped(a.Second[i], b.Second[i], part);
                normals[i] = Vector3.Lerp(a.Normals[i], b.Normals[i], part);
                colors[i] = Color.Lerp(a.Colors[i], b.Colors[i], part);
            }
            Show(shownOne, shownTwo);
            copy.SetNormals(normals);
            copy.SetColors(colors);
            copy.SetUVs(0, part < 0.5f ? a.Surfaces : b.Surfaces);
            copy.SetUVs(2, part < 0.5f ? a.Seconds : b.Seconds);
            copy.RecalculateBounds();
        }
    }

    public Shape Skin, Mouth;
    public Transform[] Eyes, Lids;
    public Quaternion[] EyeRest, LidRest;

    public void Find()
    {
        foreach (var part in GetComponentsInChildren<MeshFilter>())
        {
            if (part.name == "Mouth") Mouth = new Shape { Filter = part, Source = part.sharedMesh };
            if (part.name == "Face") Skin = new Shape { Filter = part, Source = part.sharedMesh };
        }
        Eyes = new[] { Named("Ball", "Eye L"), Named("Ball", "Eye R") };
        Lids = new[] { Named("Lid L", null), Named("Lid R", null) };
        EyeRest = System.Array.ConvertAll(Eyes, e => e.localRotation);
        LidRest = System.Array.ConvertAll(Lids, l => l.localRotation);
    }

    // Friends have a ball in an eye socket, the host only an eye.
    Transform Named(string name, string inside)
    {
        foreach (Transform part in GetComponentsInChildren<Transform>()) if (part.name == name && (inside == null || part.parent.name == inside)) return part;
        return Named(inside, null);
    }

    // Everything from 0 to 1, the look in degrees.
    public void Show(float open, float round, float brows, Vector2 look, float blink)
    {
        Mouth.Show(open, round);
        Skin.Show(open, brows);
        for (int i = 0; i < 2; i++)
        {
            Eyes[i].localRotation = Quaternion.Euler(-look.y, look.x, 0f) * EyeRest[i];
            Lids[i].localRotation = Quaternion.Slerp(LidRest[i], Quaternion.Euler(78f, 0f, 0f), blink);
        }
    }
}
