using System; using UnityEngine; public static class CellarHat { static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static GameObject Hat()
    {
        var model = new Model("Cellar hat");
        var s = new Sculpt();
        Vector3 axis = V(0.05f, 0.28f, 1f).normalized, at = V(0f, -0.06f, 0.008f);
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, axis);
        Vector3 Felt(float r, float c)
        {
            // From the brim over the crown to the dent on top.
            float angle = c * 2f * Mathf.PI, brim = Mathf.Clamp01(r / 0.3f), side = Mathf.Clamp01((r - 0.3f) / 0.45f), dent = Mathf.Clamp01((r - 0.75f) / 0.25f);
            float radius = 0.15f - 0.062f * brim - 0.013f * side - 0.073f * dent, up = 0.012f * Mathf.Sin(angle * 2f) * (1f - brim) + 0.105f * side - 0.028f * dent;
            return at + turn * V(Mathf.Cos(angle) * radius, up, Mathf.Sin(angle) * radius * 1.12f);
        }
        Paint felt = Paint.Of("#3c3431", 0.12f).With(Pattern.Cloth, "#191514", 2f);
        HallFurniture.Soft(s, felt, 17, 45, Felt, (r, c) => 0.8f + 0.25f * r);
        // The lining: the same shape the other way round and a little lower, closed at the brim.
        HallFurniture.Soft(s, felt.Times(0.7f), 17, 45, (r, c) => Felt(r, 1f - c) - axis * 0.004f * Mathf.Clamp01(r * 8f), (r, c) => 1f);
        s.Sheet(Paint.Of("#5a2028", 0.3f), (r, c) =>
        {
            Vector3 way = V(Mathf.Cos(c * 2f * Mathf.PI), 0f, Mathf.Sin(c * 2f * Mathf.PI));
            return (at + turn * V(way.x * (0.0905f - r * 0.003f), 0.004f + r * 0.024f, way.z * (0.0905f - r * 0.003f) * 1.12f), turn * way);
        }, 2, 45);
        model.Part("Hat", null, Vector3.zero, s);
        return model.Save();
    }
}
public static class HallFurniture {
    public static void Soft(Sculpt s, Paint paint, int rows, int columns, Func<float, float, Vector3> at, Func<float, float, float> light)
    {
        const float e = 0.004f;
        int first = s.Count;
        var normals = new Vector3[rows, columns];
        for (int i = 0; i < rows; i++)
            for (int k = 0; k < columns; k++)
            {
                float r = i / (rows - 1f), c = k / (columns - 1f);
                normals[i, k] = Vector3.Cross((at(r + e, c) - at(r - e, c)) * 1000f, (at(r, c + e) - at(r, c - e)) * 1000f).normalized;
                s.Add(at(r, c), normals[i, k], paint.Times(light(r, c)));
            }
        for (int i = 0; i < rows - 1; i++)
            for (int k = 0; k < columns - 1; k++)
            {
                int a = first + i * columns + k, b = a + columns;
                // Cut along a fold and never across it, or the fold gets teeth.
                if (Vector3.Dot(normals[i, k], normals[i + 1, k + 1]) >= Vector3.Dot(normals[i + 1, k], normals[i, k + 1]))
                {
                    s.Triangle(a, b, b + 1);
                    s.Triangle(a, b + 1, a + 1);
                }
                else
                {
                    s.Triangle(a, b, a + 1);
                    s.Triangle(b, b + 1, a + 1);
                }
            }
    }
}
