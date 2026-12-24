using System;
using System.Collections.Generic;

// Solid boxes that stand in any direction, and upright capsules for people. Distances are exact; what moves goes forward by the distance that is free, until it touches.
namespace UnityEngine
{
    public enum QueryTriggerInteraction { UseGlobal, Ignore }
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public struct RaycastHit { public Vector3 point, normal; public float distance; public Collider collider; }

    public abstract class Collider : Component
    {
        public bool enabled = true;
        public Rigidbody attachedRigidbody => null;
        // A ball around it, for a quick no.
        public Vector3 Middle; public float Round;
        public abstract Bounds bounds { get; }
        // From an upright line of this height: how far to the surface, and the way out of it. Below zero inside.
        public abstract float Gap(Vector3 low, float high, out Vector3 away);
        public abstract float Ray(Vector3 from, Vector3 way, float far, out Vector3 normal);
        public abstract Vector3 ClosestPoint(Vector3 p);
    }

    public class BoxCollider : Collider
    {
        public Vector3 center, size;
        Quaternion back = Quaternion.identity, turn = Quaternion.identity;
        Vector3 at, half;
        bool isUpright;

        public void Bake()
        {
            turn = transform.rotation;
            back = Quaternion.Inverse(turn);
            at = Middle = transform.TransformPoint(center);
            half = size * 0.5f;
            Round = half.magnitude;
            isUpright = MathF.Abs((back * Vector3.up).y) > 0.99999f;
        }

        public override Bounds bounds
        {
            get
            {
                Vector3 x = turn * new Vector3(half.x, 0f, 0f), y = turn * new Vector3(0f, half.y, 0f), z = turn * new Vector3(0f, 0f, half.z);
                return new Bounds(at, new Vector3(MathF.Abs(x.x) + MathF.Abs(y.x) + MathF.Abs(z.x), MathF.Abs(x.y) + MathF.Abs(y.y) + MathF.Abs(z.y), MathF.Abs(x.z) + MathF.Abs(y.z) + MathF.Abs(z.z)) * 2f);
            }
        }

        public override Vector3 ClosestPoint(Vector3 p) { Vector3 q = back * (p - at); return at + turn * Vector3.Max(-half, Vector3.Min(half, q)); }

        float To(Vector3 q, out Vector3 way)
        {
            Vector3 c = Vector3.Max(-half, Vector3.Min(half, q)), off = q - c;
            float far = off.magnitude;
            if (far > 1e-6f) { way = off / far; return far; }
            float x = half.x - MathF.Abs(q.x), y = half.y - MathF.Abs(q.y), z = half.z - MathF.Abs(q.z);
            way = x < y && x < z ? new Vector3(Mathf.Sign(q.x), 0f, 0f) : y < z ? new Vector3(0f, Mathf.Sign(q.y), 0f) : new Vector3(0f, 0f, Mathf.Sign(q.z));
            return -MathF.Min(x, MathF.Min(y, z));
        }

        public override float Gap(Vector3 low, float high, out Vector3 away)
        {
            Vector3 a = back * (low - at);
            float far;
            if (high <= 0f) { far = To(a, out away); away = turn * away; return far; }
            if (isUpright)
            {
                float bottom = MathF.Max(a.y, -half.y), top = MathF.Min(a.y + high, half.y);
                float y = bottom <= top ? (bottom + top) / 2f : a.y > half.y ? a.y : a.y + high;
                far = To(new Vector3(a.x, y, a.z), out away);
                if (far < 0f)
                {
                    // Out over the top or below the bottom goes past the whole line.
                    float x = half.x - MathF.Abs(a.x), z = half.z - MathF.Abs(a.z), over = half.y - a.y, under = a.y + high + half.y, least = MathF.Min(MathF.Min(x, z), MathF.Min(over, under));
                    far = -least;
                    away = least == over ? Vector3.up : least == under ? Vector3.down : least == x ? new Vector3(Mathf.Sign(a.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(a.z));
                }
                away = turn * away;
                return far;
            }
            Vector3 b = back * (low + Vector3.up * high - at);
            float t0 = 0f, t1 = 1f;
            for (int i = 0; i < 14; i++)
            {
                float u = t0 + (t1 - t0) / 3f, v = t1 - (t1 - t0) / 3f;
                if (To(a + (b - a) * u, out _) < To(a + (b - a) * v, out _)) t1 = v; else t0 = u;
            }
            far = To(a + (b - a) * ((t0 + t1) / 2f), out away);
            away = turn * away;
            return far;
        }

        public override float Ray(Vector3 from, Vector3 way, float far, out Vector3 normal)
        {
            Vector3 o = back * (from - at), d = back * way;
            float t0 = float.NegativeInfinity, t1 = far; int axis = 0;
            normal = default;
            for (int k = 0; k < 3; k++)
            {
                if (MathF.Abs(d[k]) < 1e-9f) { if (MathF.Abs(o[k]) > half[k]) return -1f; continue; }
                float u = (-half[k] - o[k]) / d[k], v = (half[k] - o[k]) / d[k];
                if (u > v) (u, v) = (v, u);
                if (u > t0) (t0, axis) = (u, k);
                t1 = MathF.Min(t1, v);
                if (t0 > t1) return -1f;
            }
            // Nothing is hit from the inside.
            if (t0 < 0f) return -1f;
            Vector3 n = default; n[axis] = -Mathf.Sign(d[axis]);
            normal = turn * n;
            return t0;
        }
    }

    public class CharacterController : Collider
    {
        public float radius, height, skinWidth, stepOffset, minMoveDistance;
        public Vector3 center;
        public bool isGrounded { get; private set; }
        public CollisionFlags collisionFlags { get; private set; }

        public void Bake() { Middle = transform.position + center; Round = height / 2f + 0.05f; }
        Vector3 Low => transform.position + center - Vector3.up * MathF.Max(0f, height / 2f - radius);
        float High => MathF.Max(0f, height - 2f * radius);
        public override Bounds bounds => new Bounds(transform.position + center, new Vector3(radius * 2f, height, radius * 2f));
        public override Vector3 ClosestPoint(Vector3 p) => bounds.ClosestPoint(p);
        public override float Gap(Vector3 low, float high, out Vector3 away)
        {
            Vector3 mine = Low, off = low - mine;
            off.y = low.y > mine.y + High ? low.y - mine.y - High : low.y + high < mine.y ? low.y + high - mine.y : 0f;
            float far = off.magnitude;
            away = far > 1e-6f ? off / far : Vector3.up;
            return far - radius;
        }
        public override float Ray(Vector3 from, Vector3 way, float far, out Vector3 normal)
        {
            float t = 0f; normal = default;
            if (Gap(from, 0f, out _) < 0f) return -1f;
            for (int i = 0; i < 40 && t <= far; i++) { float g = Gap(from + way * t, 0f, out normal); if (g < 0.002f) return t; t += g; }
            return -1f;
        }

        // As Unity does it: up a step, aside along what is in the way, down again.
        public CollisionFlags Move(Vector3 motion)
        {
            Vector3 at = transform.position, aside = new Vector3(motion.x, 0f, motion.z);
            float wide = radius + skinWidth, tall = MathF.Max(0f, height + 2f * skinWidth - 2f * wide), lift = 0f;
            Vector3 foot = center - Vector3.up * (height / 2f + skinWidth) + Vector3.up * wide;
            CollisionFlags flags = CollisionFlags.None;
            at += Free(at + foot, tall, wide);
            if (motion.y > 0f)
            {
                float far = Physics.Slide(this, at + foot, tall, wide, Vector3.up, motion.y, out _);
                if (far < motion.y - 1e-4f) flags |= CollisionFlags.Above;
                at.y += far;
            }
            if (aside.sqrMagnitude > 1e-12f && isGrounded) { lift = Physics.Slide(this, at + foot, tall, wide, Vector3.up, stepOffset, out _); at.y += lift; }
            Vector3 left = aside, first = default;
            for (int i = 0; i < 4 && left.sqrMagnitude > 1e-10f; i++)
            {
                float want = left.magnitude, far = Physics.Slide(this, at + foot, tall, wide, left / want, want, out Vector3 normal);
                at += left / want * far;
                if (far >= want - 1e-5f) break;
                flags |= CollisionFlags.Sides;
                normal.y = 0f;
                normal = normal.normalized;
                left = Vector3.ProjectOnPlane(left / want * (want - far), normal);
                left.y = 0f;
                // Between two walls that come together, or back where it came from.
                if (i > 0 && Vector3.Dot(left, first) < 0f || Vector3.Dot(left, aside) <= 0f) break;
                first = normal;
            }
            float down = lift + MathF.Max(0f, -motion.y);
            isGrounded = false;
            if (down > 0f)
            {
                float far = Physics.Slide(this, at + foot, tall, wide, Vector3.down, down, out _);
                at.y -= far;
                isGrounded = far < down - 1e-5f;
                if (isGrounded) flags |= CollisionFlags.Below;
            }
            transform.position = at;
            Bake();
            return collisionFlags = flags;
        }

        // Out of what it stands in.
        Vector3 Free(Vector3 low, float tall, float wide)
        {
            Vector3 moved = default;
            for (int i = 0; i < 4; i++)
            {
                Collider worst = null; float most = -0.002f; Vector3 way = default;
                foreach (Collider c in Physics.All)
                {
                    if (!Physics.IsMet(this, c) || !Physics.IsClose(c, low + moved, tall, wide, 0f)) continue;
                    float gap = c.Gap(low + moved, tall, out Vector3 away) - wide;
                    if (gap < most) (worst, most, way) = (c, gap, away);
                }
                if (worst == null) break;
                moved += way * MathF.Min(-most, 0.05f);
            }
            return moved;
        }
    }

    public static class Physics
    {
        public const int DefaultRaycastLayers = 0;
        public static readonly List<Collider> All = new List<Collider>();
        public static long Casts;
        static readonly HashSet<(Collider, Collider)> ignored = new HashSet<(Collider, Collider)>();

        public static void Forget() { All.Clear(); ignored.Clear(); }
        public static void IgnoreCollision(Collider a, Collider b, bool isIgnored = true) { if (isIgnored) { ignored.Add((a, b)); ignored.Add((b, a)); } else { ignored.Remove((a, b)); ignored.Remove((b, a)); } }
        public static bool GetIgnoreCollision(Collider a, Collider b) => ignored.Contains((a, b));
        // People walk through each other in every scene, and through a leaf that lets them pass.
        public static bool IsMet(Collider me, Collider c) => c.enabled && c is BoxCollider && !(c.name[0] == 'L' && ignored.Contains((me, c)));

        public static bool IsClose(Collider c, Vector3 low, float tall, float wide, float far)
        {
            Vector3 off = c.Middle - low - Vector3.up * (tall / 2f);
            float most = c.Round + tall / 2f + wide + far;
            return off.sqrMagnitude < most * most;
        }

        // How far a capsule goes before it touches. What it touches already does not hold it back when it goes away from it.
        public static float Slide(CharacterController me, Vector3 low, float tall, float wide, Vector3 way, float far, out Vector3 normal)
        {
            float best = far; normal = -way;
            foreach (Collider c in All)
            {
                if (!IsMet(me, c) || !IsClose(c, low, tall, wide, best)) continue;
                float t = March(c, low, tall, wide, way, best, true, out Vector3 n);
                if (t >= 0f && t < best) (best, normal) = (t, n);
            }
            return best;
        }

        static float March(Collider c, Vector3 low, float tall, float wide, Vector3 way, float far, bool isBody, out Vector3 normal)
        {
            float t = 0f; normal = default;
            for (int i = 0; i < 60; i++)
            {
                float gap = c.Gap(low + way * t, tall, out normal) - wide;
                if (gap < 0.0015f)
                {
                    // Along it or away from it.
                    if (isBody && -Vector3.Dot(normal, way) <= 0.001f) { t += 0.004f; if (t > far) return -1f; continue; }
                    return t;
                }
                t += gap;
                if (t > far) return -1f;
            }
            return t;
        }

        public static bool Raycast(Vector3 from, Vector3 way, float far, int layers, QueryTriggerInteraction q) => Raycast(from, way, out _, far, layers, q);
        public static bool Raycast(Vector3 from, Vector3 way, out RaycastHit hit, float far, int layers, QueryTriggerInteraction q)
        {
            Casts++;
            way = way.normalized; hit = default; float best = far; Collider which = null; Vector3 normal = default;
            foreach (Collider c in All)
            {
                if (!c.enabled || !Near(c, from, way, best, 0f)) continue;
                float t = c.Ray(from, way, best, out Vector3 n);
                if (t >= 0f && t <= best) (best, which, normal) = (t, c, n);
            }
            if (which == null) return false;
            hit = new RaycastHit { point = from + way * best, normal = normal, distance = best, collider = which };
            return true;
        }

        static bool Near(Collider c, Vector3 from, Vector3 way, float far, float wide)
        {
            Vector3 off = c.Middle - from;
            float along = Mathf.Clamp(Vector3.Dot(off, way), 0f, far), most = c.Round + wide;
            return (off - way * along).sqrMagnitude < most * most;
        }

        public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int layers, QueryTriggerInteraction q) => Raycast(a, b - a, out hit, (b - a).magnitude, layers, q);
        public static bool Linecast(Vector3 a, Vector3 b, int layers, QueryTriggerInteraction q) => Raycast(a, b - a, out _, (b - a).magnitude, layers, q);

        public static int RaycastNonAlloc(Vector3 from, Vector3 way, RaycastHit[] hits, float far, int layers, QueryTriggerInteraction q)
        {
            Casts++;
            way = way.normalized; int count = 0;
            foreach (Collider c in All)
            {
                if (count == hits.Length) break;
                if (!c.enabled || !Near(c, from, way, far, 0f)) continue;
                float t = c.Ray(from, way, far, out Vector3 n);
                if (t >= 0f && t <= far) hits[count++] = new RaycastHit { point = from + way * t, normal = n, distance = t, collider = c };
            }
            return count;
        }
        static readonly RaycastHit[] many = new RaycastHit[64];
        public static RaycastHit[] RaycastAll(Vector3 from, Vector3 way, float far, int layers, QueryTriggerInteraction q) => many.AsSpan(0, RaycastNonAlloc(from, way, many, far, layers, q)).ToArray();

        public static bool SphereCast(Vector3 from, float wide, Vector3 way, out RaycastHit hit, float far, int layers, QueryTriggerInteraction q) => Cast(from, 0f, wide, way, out hit, far);
        public static bool CapsuleCast(Vector3 low, Vector3 high, float wide, Vector3 way, float far, int layers, QueryTriggerInteraction q) => Cast(low, high.y - low.y, wide, way, out _, far);
        public static bool CapsuleCast(Vector3 low, Vector3 high, float wide, Vector3 way, out RaycastHit hit, float far, int layers, QueryTriggerInteraction q) => Cast(low, high.y - low.y, wide, way, out hit, far);

        static bool Cast(Vector3 low, float tall, float wide, Vector3 way, out RaycastHit hit, float far)
        {
            Casts++;
            way = way.normalized; hit = default; float best = far; Collider which = null; Vector3 normal = default;
            if (way == Vector3.zero) return false;
            foreach (Collider c in All)
            {
                // What it stands in at the start is not found, as in Unity.
                if (!c.enabled || !Near(c, low + Vector3.up * (tall / 2f), way, best, wide + tall / 2f) || c.Gap(low, tall, out _) < wide) continue;
                float t = March(c, low, tall, wide, way, best, false, out Vector3 n);
                if (t >= 0f && t <= best) (best, which, normal) = (t, c, n);
            }
            if (which == null) return false;
            hit = new RaycastHit { point = low + way * best - normal * wide, normal = normal, distance = best, collider = which };
            return true;
        }

        public static int CapsuleCastNonAlloc(Vector3 low, Vector3 high, float wide, Vector3 way, RaycastHit[] hits, float far, int layers, QueryTriggerInteraction q)
        {
            Casts++;
            way = way.normalized; int count = 0; float tall = high.y - low.y;
            foreach (Collider c in All)
            {
                if (count == hits.Length) break;
                if (!c.enabled || !Near(c, low + Vector3.up * (tall / 2f), way, far, wide + tall / 2f)) continue;
                float t = c.Gap(low, tall, out Vector3 n) < wide ? 0f : March(c, low, tall, wide, way, far, false, out n);
                if (t >= 0f && t <= far) hits[count++] = new RaycastHit { point = low + way * t - n * wide, normal = n, distance = t, collider = c };
            }
            return count;
        }

        public static int OverlapCapsuleNonAlloc(Vector3 low, Vector3 high, float wide, Collider[] found, int layers = 0, QueryTriggerInteraction q = 0)
        {
            Casts++;
            int count = 0;
            foreach (Collider c in All)
                if (count < found.Length && c.enabled && IsClose(c, low, high.y - low.y, wide, 0f) && c.Gap(low, high.y - low.y, out _) < wide) found[count++] = c;
            return count;
        }
        static readonly Collider[] few = new Collider[1];
        public static bool CheckCapsule(Vector3 low, Vector3 high, float wide, int layers, QueryTriggerInteraction q) => OverlapCapsuleNonAlloc(low, high, wide, few) > 0;
        public static int OverlapSphereNonAlloc(Vector3 at, float wide, Collider[] found, int layers = 0, QueryTriggerInteraction q = 0) => OverlapCapsuleNonAlloc(at, at, wide, found);

        // Only people: in the doors that is all that is asked.
        public static int OverlapBoxNonAlloc(Vector3 middle, Vector3 half, Collider[] found, Quaternion turn, int layers = 0, QueryTriggerInteraction q = 0)
        {
            int count = 0;
            foreach (Collider c in All)
            {
                if (!(c is CharacterController person) || !person.enabled) continue;
                Vector3 p = Quaternion.Inverse(turn) * (person.transform.position + person.center - middle), e = new Vector3(half.x, half.y + person.height / 2f, half.z);
                if ((p - Vector3.Max(-e, Vector3.Min(e, p))).magnitude < person.radius) found[count++] = c;
            }
            return count;
        }
    }
}
