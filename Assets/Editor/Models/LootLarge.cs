using System.Linq;
using UnityEngine;

// What takes both arms.
public static partial class LootModels
{
    // Two sides and an edge in front, all that anybody sees of it.
    static void Tooth(Sculpt s, Paint paint, Vector3 middle, Vector3 half, Quaternion turn)
    {
        foreach (float side in Sides)
        {
            Vector3 normal = turn * V(side * 0.5f, 0f, 1f).normalized;
            int a = s.Add(middle + turn * V(0f, -half.y, half.z), normal, paint), b = s.Add(middle + turn * V(0f, half.y, half.z), normal, paint), c = s.Add(middle + turn * V(side * half.x, half.y, -half.z * 0.5f), normal, paint), d = s.Add(middle + turn * V(side * half.x, -half.y, -half.z * 0.5f), normal, paint);
            s.Triangle(a, b, c);
            s.Triangle(a, c, d);
        }
    }

}
