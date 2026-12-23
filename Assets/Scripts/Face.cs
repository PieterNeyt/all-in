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
        Mesh copy;
        Vector3[] rest, now, first, second;

        public void Show(float one, float two)
        {
            if (copy == null)
            {
                copy = Instantiate(Source);
                Filter.sharedMesh = copy;
                rest = Source.vertices;
                (now, first, second) = (new Vector3[rest.Length], new Vector3[rest.Length], new Vector3[rest.Length]);
                Source.GetBlendShapeFrameVertices(0, 0, first, null, null);
                Source.GetBlendShapeFrameVertices(1, 0, second, null, null);
            }
            for (int i = 0; i < rest.Length; i++) now[i] = rest[i] + first[i] * one + second[i] * two;
            copy.SetVertices(now);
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
