using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

// Models of others that everybody may use (CC0, see Free/LICENCES.md), made simpler by us once. Only corners and triangles; colour and picture come from the woods.
public static class FreeModels
{
    const string Folder = "Assets/Editor/Models/Free/";

    static readonly Dictionary<string, (Vector3[] points, int[] triangles, Vector3[] normals)> read = new Dictionary<string, (Vector3[], int[], Vector3[])>();

    static (Vector3[] points, int[] triangles, Vector3[] normals) Read(string name)
    {
        if (read.TryGetValue(name, out var known)) return known;
        var points = new List<Vector3>();
        var triangles = new List<int>();
        foreach (string line in File.ReadLines($"{Folder}{name}.txt"))
        {
            string[] words = line.Split(' ');
            if (words[0] == "v") points.Add(new Vector3(Number(words[1]), Number(words[2]), Number(words[3])));
            else for (int i = 1; i <= 3; i++) triangles.Add(int.Parse(words[i]) - 1);
        }
        var normals = new Vector3[points.Count];
        for (int i = 0; i < triangles.Count; i += 3)
        {
            Vector3 facing = Vector3.Cross(points[triangles[i + 1]] - points[triangles[i]], points[triangles[i + 2]] - points[triangles[i]]);
            // Large, for Unity makes zero of a normal that is too small.
            for (int k = 0; k < 3; k++) normals[triangles[i + k]] += facing * 1e6f;
        }
        return read[name] = (points.ToArray(), triangles.ToArray(), normals);

        static float Number(string word) => float.Parse(word, CultureInfo.InvariantCulture);
    }

    public static void Put(Sculpt s, string name, Paint paint, Vector3 at, Quaternion turn, Vector3 size)
    {
        (Vector3[] points, int[] triangles, Vector3[] normals) = Read(name);
        int first = s.Count;
        for (int i = 0; i < points.Length; i++) s.Add(at + turn * Vector3.Scale(points[i], size), turn * new Vector3(normals[i].x / size.x, normals[i].y / size.y, normals[i].z / size.z).normalized, paint);
        for (int i = 0; i < triangles.Length; i += 3) s.Exactly(first + triangles[i], first + triangles[i + 1], first + triangles[i + 2]);
    }
}
