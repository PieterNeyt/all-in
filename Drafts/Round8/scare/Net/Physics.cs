using System;
using System.Collections.Generic;
// Boxes only: enough of Unity's physics for CatchNet.
namespace UnityEngine
{
    public enum QueryTriggerInteraction { Ignore }
    public class Collider { public Vector3 Low, High; public bool IsDoor; public T GetComponentInParent<T>() where T : class => IsDoor ? new global::Door() as T : null; }
    public class CharacterController : Collider { }
    public struct RaycastHit { public Collider collider; public Vector3 point; }
    public static class Physics
    {
        public const int DefaultRaycastLayers = -5;
        public static List<Collider> All = new List<Collider>();
        static float Get(Vector3 v, int i) => i == 0 ? v.x : i == 1 ? v.y : v.z;
        public static int RaycastNonAlloc(Vector3 from, Vector3 way, RaycastHit[] hits, float far, int layers, QueryTriggerInteraction q)
        {
            int n = 0;
            foreach (Collider c in All)
            {
                float a = 0f, b = far; bool isInside = true, isHit = true;
                for (int i = 0; i < 3; i++)
                {
                    float o = Get(from, i), d = Get(way, i), l = Get(c.Low, i), h = Get(c.High, i);
                    if (o < l || o > h) isInside = false;
                    if (MathF.Abs(d) < 1e-7f) { if (o < l || o > h) isHit = false; continue; }
                    float s = (l - o) / d, e = (h - o) / d; if (s > e) (s, e) = (e, s);
                    a = MathF.Max(a, s); b = MathF.Min(b, e);
                }
                if (isInside || !isHit || a > b || n == hits.Length) continue;
                hits[n++] = new RaycastHit { collider = c, point = from + way * a };
            }
            return n;
        }
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] found, int layers, QueryTriggerInteraction q)
        {
            int n = 0;
            foreach (Collider c in All)
                for (int k = 0; k <= 8; k++)
                {
                    Vector3 p = a + (b - a) * (k / 8f), near = new Vector3(Math.Clamp(p.x, c.Low.x, c.High.x), Math.Clamp(p.y, c.Low.y, c.High.y), Math.Clamp(p.z, c.Low.z, c.High.z));
                    if ((p - near).magnitude >= r || n == found.Length) continue;
                    found[n++] = c; break;
                }
            return n;
        }
    }
}
public class Door { }
