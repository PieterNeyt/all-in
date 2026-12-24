using System;
using UnityEngine;

public partial class Slim
{
    struct Answer
    {
        public float Cost, Far;
        public int To;
        // The versions it was given for: of the place, of where it goes, and of all its neighbours together.
        public int Own, Other;
        public long All;
    }

    // Everything around one place, laid ready for calculating. Every thread has its own.
    class Ring
    {
        const float Never = float.PositiveInfinity;
        // Of a triangle in one pose: three corners, the two sides from the first corner, and the direction it looks with its length.
        const int Wide = 19, AB = 9, AC = 12, Out = 15, Long = 18;
        // Of a wedge in one pose: how far it is from what stays, and what normal and paints add.
        const int Terms = 5;

        readonly Slim s;
        readonly int[] nearMark, toMark;
        int marks;
        int from, count, wedges, neighbours;
        // For each triangle: its first corner, which corner is ours, the two other places, and which wedge it has.
        int[] tri = new int[16], at = new int[16], one = new int[16], two = new int[16], kind = new int[16];
        int[] near = new int[16], owns = new int[16], heirs = new int[64];
        float[] shape = new float[Wide * 16], terms = new float[Terms * 64], rough = new float[16];
        readonly float[] fresh = new float[Wide];
        readonly bool[] isThin;   // in which poses a triangle is almost a line or a point
        bool isAnyThin;
        float wx, wy, wz;
        int loose, looseOne, looseTwo;
        float border;
        long all;

        public Ring(Slim slim)
        {
            s = slim;
            nearMark = new int[s.many.Length];
            toMark = new int[s.many.Length];
            isThin = new bool[s.poses.Length];
        }

        public int[] Neighbours(int p)
        {
            Meet(p);
            var found = new int[neighbours];
            Array.Copy(near, found, neighbours);
            return found;
        }

        // The last answer, when nothing around has changed since.
        public Answer Again(int p, Answer last)
        {
            Meet(p);
            return last.All == all && last.Own == s.version[p] ? last : Best();
        }

        public Answer Best(int p)
        {
            Meet(p);
            return Best();
        }

        // How far the surface moves when this place goes over into that one; infinite when it cannot.
        public float Cost(int p, int to, out float far)
        {
            Meet(p);
            Lay();
            far = 0f;
            return float.IsPositiveInfinity(Rough(0, to)) ? Never : Whole(0, to, Never, out far);
        }

        // The neighbour it can go to with the least harm, the first one when there are more. First what every neighbour costs at least,
        // because that is quick, and then exactly, until the others cannot be better any more.
        Answer Best()
        {
            Lay();
            var best = new Answer { Cost = Never, To = -1, Own = s.version[from], All = all };
            for (int n = 0; n < neighbours; n++) rough[n] = Rough(n, near[n]);
            for (int won = -1; ;)
            {
                int next = -1;
                float least = Never;
                for (int n = 0; n < neighbours; n++) if (rough[n] < least) (least, next) = (rough[n], n);
                if (next < 0 || least > best.Cost || least == best.Cost && next > won) return best;
                rough[next] = Never;
                int to = near[next];
                float cost = Whole(next, to, least < 0f ? Never : best.Cost, out float far);
                if (cost < best.Cost || cost == best.Cost && cost < Never && next < won) (won, best.Cost, best.Far, best.To, best.Other) = (next, cost, far, to, s.version[to]);
            }
        }

        // The triangles around a place and its neighbours, in the order in which they are met.
        void Meet(int p)
        {
            from = p;
            count = s.many[p];
            neighbours = 0;
            marks++;
            all = 0;
            if (tri.Length < count) (tri, at, one, two, kind, owns) = (new int[count * 2], new int[count * 2], new int[count * 2], new int[count * 2], new int[count * 2], new int[count * 2]);
            if (near.Length < count * 2) (near, rough) = (new int[count * 4], new float[count * 4]);
            int first = s.start[p];
            int[] spot = s.spot, around = s.around;
            for (int i = 0; i < count; i++)
            {
                int t = tri[i] = around[first + i] * 3, x = spot[t], y = spot[t + 1], z = spot[t + 2];
                int a = x, b = z;
                if (x == p) { at[i] = 0; a = y; }
                else if (y == p) at[i] = 1;
                else { at[i] = 2; b = y; }
                one[i] = a;
                two[i] = b;
                if (nearMark[a] != marks) { nearMark[a] = marks; all += s.version[a]; near[neighbours++] = a; }
                if (nearMark[b] != marks) { nearMark[b] = marks; all += s.version[b]; near[neighbours++] = b; }
            }
        }

        void Lay()
        {
            wedges = 0;
            for (int i = 0; i < count; i++)
            {
                int own = s.corner[tri[i] + at[i]], k = 0;
                while (k < wedges && owns[k] != own) k++;
                if (k == wedges) owns[wedges++] = own;
                kind[i] = k;
            }
            int poses = s.poses.Length, parts = Math.Max(neighbours, 1) * wedges;
            if (shape.Length < Wide * count * poses) shape = new float[Wide * count * poses * 2];
            if (heirs.Length < parts) heirs = new int[parts * 2];
            if (terms.Length < Terms * parts * poses) terms = new float[Terms * parts * poses * 2];
            isAnyThin = false;
            for (int pose = 0, o = 0; pose < poses; pose++)
            {
                Vector3[] points = s.poses[pose];
                float large = 0f, thin = float.MaxValue;
                for (int i = 0; i < count; i++, o += Wide)
                {
                    for (int k = 0; k < 3; k++) Put(shape, o + k * 3, points[s.corner[tri[i] + k]]);
                    Finish(shape, o);
                    float ab = Square(shape, o + AB), ac = Square(shape, o + AC), area = shape[o + Long] * shape[o + Long];
                    large = Mathf.Max(large, Mathf.Max(ab, ac));
                    thin = Mathf.Min(thin, area * area / (ab * ac + 1e-30f));
                }
                isAnyThin |= isThin[pose] = thin <= large * large * 1e-11f;
            }
            Borders();
        }

        static void Put(float[] into, int o, Vector3 p)
        {
            into[o] = p.x;
            into[o + 1] = p.y;
            into[o + 2] = p.z;
        }

        static void Finish(float[] f, int o)
        {
            float ax = f[o], ay = f[o + 1], az = f[o + 2];
            float bx = f[o + 3] - ax, by = f[o + 4] - ay, bz = f[o + 5] - az, cx = f[o + 6] - ax, cy = f[o + 7] - ay, cz = f[o + 8] - az;
            float x = by * cz - bz * cy, y = bz * cx - bx * cz, z = bx * cy - by * cx;
            f[o + AB] = bx;
            f[o + AB + 1] = by;
            f[o + AB + 2] = bz;
            f[o + AC] = cx;
            f[o + AC + 1] = cy;
            f[o + AC + 2] = cz;
            f[o + Out] = x;
            f[o + Out + 1] = y;
            f[o + Out + 2] = z;
            f[o + Long] = Mathf.Sqrt(x * x + y * y + z * z);
        }

        static float Square(float[] f, int o) => f[o] * f[o] + f[o + 1] * f[o + 1] + f[o + 2] * f[o + 2];

        // A loose edge stays where it is: a hole would close over and a wall would grow over what stands before it.
        void Borders()
        {
            loose = 0;
            looseOne = looseTwo = -1;
            for (int n = 0; n < neighbours; n++)
            {
                int p = near[n], third = -1;
                bool isInside = false;
                for (int i = 0; i < count && !isInside; i++)
                {
                    if (one[i] != p && two[i] != p) continue;
                    int other = one[i] == p ? two[i] : one[i];
                    isInside = third >= 0 && other != third;
                    third = other;
                }
                if (isInside) continue;
                loose++;
                (looseOne, looseTwo) = (p, looseOne);
            }
            border = 0f;
            if (loose != 2) return;
            foreach (Vector3[] pose in s.poses)
            {
                Vector3 along = pose[looseTwo] - pose[looseOne], off = pose[from] - pose[looseOne];
                border = Mathf.Max(border, (off - along * Mathf.Clamp01(Vector3.Dot(off, along) / Mathf.Max(along.sqrMagnitude, 1e-12f))).magnitude);
            }
        }

        // Otherwise a tube would fold shut or two sheets would grow together.
        bool CanGo(int to)
        {
            if (s.many[to] == 0 || loose != 0 && (loose != 2 || to != looseOne && to != looseTwo)) return false;
            int shared = 0, thirds = 0, both = 0;
            for (int i = 0; i < count; i++)
            {
                if (one[i] != to && two[i] != to) continue;
                shared++;
                int third = one[i] == to ? two[i] : one[i];
                bool isKnown = false;
                for (int j = 0; j < i && !isKnown; j++) isKnown = one[j] == to && two[j] == third || two[j] == to && one[j] == third;
                if (!isKnown) thirds++;
            }
            if (count <= shared) return false;
            marks++;
            for (int n = 0; n < neighbours; n++) nearMark[near[n]] = marks;
            int[] spot = s.spot, around = s.around;
            for (int i = s.start[to], end = i + s.many[to]; i < end; i++)
            {
                int t = around[i] * 3;
                for (int k = t; k < t + 3; k++)
                {
                    int p = spot[k];
                    if (nearMark[p] != marks || p == to || toMark[p] == marks) continue;
                    toMark[p] = marks;
                    both++;
                }
            }
            return both == thirds;
        }

        // A tile or a brick that sinks into its wall is a hole in the pattern, however little it moves: only when it is a few pixels itself. Nails may.
        float Added(float worst)
        {
            float whole = s.groupSize[s.group[from]];
            return whole > 0.06f && worst > whole * 0.05f ? Mathf.Max(worst, whole * 0.25f) : worst;
        }

        // What it costs at least, or -1 when that cannot be said.
        float Rough(int n, int to)
        {
            if (!CanGo(to)) return Never;
            int poses = s.poses.Length;
            float worst = border;
            bool isOdd = isAnyThin;
            for (int w = 0, o = n * wedges * poses * Terms; w < wedges; w++)
            {
                int heir = heirs[n * wedges + w] = s.Heir(owns[w], to);
                if (heir < 0) return Never;
                for (int pose = 0; pose < poses; pose++, o += Terms)
                {
                    float cost = Missed(w, heir, to, pose, o);
                    // In a shape that is shut a triangle can be a point. Then this may not be a number, and Max forgets what came before it.
                    isOdd |= float.IsNaN(cost);
                    worst = Mathf.Max(worst, cost);
                }
                if (float.IsPositiveInfinity(worst) && !isAnyThin) return Never;
            }
            return isOdd ? -1f : Added(worst + s.moved[from]);
        }

        // The place of the wedge against the triangles that stay behind on its side of the seam.
        float Missed(int w, int heir, int to, int pose, int o)
        {
            float nearest = float.MaxValue, bx = 0f, by = 0f, bz = 0f;
            int best = -1;
            Vector3 h = s.poses[pose][heir];
            for (int i = 0, f = pose * count * Wide; i < count; i++, f += Wide)
            {
                if (kind[i] != w || one[i] == to || two[i] == to) continue;
                for (int k = 0; k < 9; k++) fresh[k] = shape[f + k];
                int own = at[i] * 3;
                float px = fresh[own], py = fresh[own + 1], pz = fresh[own + 2];
                Put(fresh, own, h);
                Finish(fresh, 0);
                // No triangle turns over or becomes a line. In a mouth that is shut they all are lines.
                if (pose == 0)
                {
                    float x = fresh[Out], y = fresh[Out + 1], z = fresh[Out + 2];
                    if (shape[f + Out] * x + shape[f + Out + 1] * y + shape[f + Out + 2] * z < 0.35f * shape[f + Long] * fresh[Long] || x * x + y * y + z * z < 1e-16f) return Only(o, Never);
                }
                float far = Mathf.Sqrt(Nearest(fresh, 0, px, py, pz));
                if (far < nearest) (nearest, best, bx, by, bz) = (far, i, wx, wy, wz);
            }
            // Everything this wedge had was between the two places: a strip along a seam or an edge goes.
            if (best < 0) return Only(o, Slot(w, pose));
            int a = s.corner[tri[best]], b = s.corner[tri[best] + 1], c = s.corner[tri[best] + 2];
            if (at[best] == 0) a = heir; else if (at[best] == 1) b = heir; else c = heir;
            float wide = Longest(s.poses[pose][a], s.poses[pose][b], s.poses[pose][c]);
            float[] looks = s.looks;
            a *= Looks;
            b *= Looks;
            c *= Looks;
            int me = owns[w] * Looks;
            float nx = looks[a] * bx + looks[b] * by + looks[c] * bz, ny = looks[a + 1] * bx + looks[b + 1] * by + looks[c + 1] * bz, nz = looks[a + 2] * bx + looks[b + 2] * by + looks[c + 2] * bz;
            float size = Mathf.Sqrt(nx * nx + ny * ny + nz * nz);
            if (size > 1e-5f) { nx /= size; ny /= size; nz /= size; }
            else nx = ny = nz = 0f;
            nx -= looks[me];
            ny -= looks[me + 1];
            nz -= looks[me + 2];
            terms[o] = nearest;
            float cost = nearest + (terms[o + 1] = Mathf.Sqrt(nx * nx + ny * ny + nz * nz) * wide * NormalWeight);
            for (int k = 3, n = o + 2; k < Looks; k += 4, n++)
            {
                float x = looks[a + k] * bx + looks[b + k] * by + looks[c + k] * bz - looks[me + k], y = looks[a + k + 1] * bx + looks[b + k + 1] * by + looks[c + k + 1] * bz - looks[me + k + 1];
                float z = looks[a + k + 2] * bx + looks[b + k + 2] * by + looks[c + k + 2] * bz - looks[me + k + 2], v = looks[a + k + 3] * bx + looks[b + k + 3] * by + looks[c + k + 3] * bz - looks[me + k + 3];
                cost += terms[n] = Mathf.Sqrt(x * x + y * y + z * z + v * v) * wide * PaintWeight;
            }
            return cost;
        }

        // Nothing to compare with.
        float Only(int o, float cost)
        {
            terms[o + 1] = -1f;
            return terms[o] = cost;
        }

        // What it costs exactly, after Rough; infinite as soon as it is more than the limit.
        float Whole(int n, int to, float limit, out float far)
        {
            int poses = s.poses.Length;
            float worst = border;
            for (int w = 0, o = n * wedges * poses * Terms; w < wedges; w++)
            {
                for (int pose = 0; pose < poses; pose++, o += Terms)
                {
                    float cost = terms[o];
                    if (terms[o + 1] >= 0f)
                    {
                        float astray = 0f;
                        Vector3 heir = s.poses[pose][heirs[n * wedges + w]];
                        for (int i = 0; i < count; i++) if (kind[i] == w && one[i] != to && two[i] != to) astray = Mathf.Max(astray, Astray(i, heir, pose, Mathf.Max(cost, astray)));
                        cost = Mathf.Max(cost, astray) + terms[o + 1] + terms[o + 2] + terms[o + 3] + terms[o + 4];
                    }
                    worst = Mathf.Max(worst, cost);
                    if (Added(worst + s.moved[from]) > limit) { far = 0f; return Never; }
                }
                if (float.IsPositiveInfinity(worst)) { far = 0f; return Never; }
            }
            far = worst + s.moved[from];
            return Added(far);
        }

        // How far a new triangle lies from what was there: otherwise it covers the hole of a ring. Less than the floor does not matter.
        float Astray(int i, Vector3 heir, int pose, float floor)
        {
            int first = pose * count * Wide, f = first + i * Wide, own = at[i];
            float hx = heir.x, hy = heir.y, hz = heir.z;
            float ax = shape[f], ay = shape[f + 1], az = shape[f + 2], bx = shape[f + 3], by = shape[f + 4], bz = shape[f + 5], cx = shape[f + 6], cy = shape[f + 7], cz = shape[f + 8];
            if (own == 0) { ax = hx; ay = hy; az = hz; }
            else if (own == 1) { bx = hx; by = hy; bz = hz; }
            else { cx = hx; cy = hy; cz = hz; }
            float mx = (ax + bx + cx) / 3f, my = (ay + by + cy) / 3f, mz = (az + bz + cz) / 3f;
            float gx = (mx * 3f - hx) / 2f, gy = (my * 3f - hy) / 2f, gz = (mz * 3f - hz) / 2f;
            // A little lower, so that a square never rounds to the wrong side.
            float low = isThin[pose] ? -1f : floor * floor * 0.999999f;
            return Mathf.Sqrt(Mathf.Max(Closest(first, i, mx, my, mz, low), Closest(first, i, (hx + gx) / 2f, (hy + gy) / 2f, (hz + gz) / 2f, low)));
        }

        // The square of the distance to what was there, or something below the floor.
        float Closest(int first, int i, float x, float y, float z, float low)
        {
            float least = float.MaxValue;
            // Something that is not a number wipes out what came before it, so then the order counts.
            if (low < 0f)
            {
                for (int j = 0; j < count; j++) least = Mathf.Min(least, Nearest(shape, first + j * Wide, x, y, z));
                return least;
            }
            least = Nearest(shape, first + i * Wide, x, y, z);
            for (int j = 0; j < count && least > low; j++) if (j != i) least = Mathf.Min(least, Nearest(shape, first + j * Wide, x, y, z));
            return least;
        }

        // How wide the strip was that vanishes.
        float Slot(int w, int pose)
        {
            float wide = 0f;
            Vector3[] points = s.poses[pose];
            for (int i = 0, f = pose * count * Wide; i < count; i++, f += Wide)
                if (kind[i] == w) wide += shape[f + Long] / Longest(points[s.corner[tri[i]]], points[s.corner[tri[i] + 1]], points[s.corner[tri[i] + 2]]);
            return wide;
        }

        static float Longest(Vector3 a, Vector3 b, Vector3 c) => Mathf.Sqrt(Mathf.Max((a - b).sqrMagnitude, Mathf.Max((b - c).sqrMagnitude, (c - a).sqrMagnitude)));

        // The square of the distance from a triangle to a point, and in wx, wy and wz where on it.
        float Nearest(float[] f, int o, float px, float py, float pz)
        {
            float abx = f[o + AB], aby = f[o + AB + 1], abz = f[o + AB + 2], acx = f[o + AC], acy = f[o + AC + 1], acz = f[o + AC + 2];
            float ox = f[o], oy = f[o + 1], oz = f[o + 2], ax = px - ox, ay = py - oy, az = pz - oz;
            float d1 = abx * ax + aby * ay + abz * az, d2 = acx * ax + acy * ay + acz * az;
            if (d1 <= 0f && d2 <= 0f)
            {
                wx = 1f;
                wy = wz = 0f;
                return ax * ax + ay * ay + az * az;
            }
            float qx = f[o + 3], qy = f[o + 4], qz = f[o + 5], bx = px - qx, by = py - qy, bz = pz - qz;
            float d3 = abx * bx + aby * by + abz * bz, d4 = acx * bx + acy * by + acz * bz;
            if (d3 >= 0f && d4 <= d3)
            {
                wy = 1f;
                wx = wz = 0f;
                return bx * bx + by * by + bz * bz;
            }
            float rx = f[o + 6], ry = f[o + 7], rz = f[o + 8], cx = px - rx, cy = py - ry, cz = pz - rz;
            float d5 = abx * cx + aby * cy + abz * cz, d6 = acx * cx + acy * cy + acz * cz;
            if (d6 >= 0f && d5 <= d6)
            {
                wz = 1f;
                wx = wy = 0f;
                return cx * cx + cy * cy + cz * cz;
            }
            float va = d3 * d6 - d5 * d4, vb = d5 * d2 - d1 * d6, vc = d1 * d4 - d3 * d2, u, v, w;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) { v = d1 / (d1 - d3); u = 1f - v; w = 0f; }
            else if (vb <= 0f && d2 >= 0f && d6 <= 0f) { w = d2 / (d2 - d6); u = 1f - w; v = 0f; }
            else if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) { w = (d4 - d3) / (d4 - d3 + d5 - d6); v = 1f - w; u = 0f; }
            else { float sum = 1f / (va + vb + vc); u = va * sum; v = vb * sum; w = vc * sum; }
            wx = u;
            wy = v;
            wz = w;
            float x = px - ox * u - qx * v - rx * w, y = py - oy * u - qy * v - ry * w, z = pz - oz * u - qz * v - rz * w;
            return x * x + y * y + z * z;
        }
    }
}
