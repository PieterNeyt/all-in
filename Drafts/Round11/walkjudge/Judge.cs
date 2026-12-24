using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class JudgeMain { public static void Main(string[] a) => Look.Judge(a); }

static partial class Look
{
    const float DT = 1f / 60f;
    class Side2 { public bool Up; public float Speed, Slip, SlipTotal, Knee, Ahead, Arm, Fwd, LiftAt = -1; public Vector3 Ankle; public Vector3[] Pts; public Quaternion Thigh; public List<float> Lands = new List<float>(), Slips = new List<float>(), Airs = new List<float>(); }

    // Reads only the real bones and the real shoe, never what the gait thinks of itself.
    class Gauge
    {
        readonly Walker w; readonly MeshFilter[] shoes; readonly Side2[] s = { new Side2(), new Side2() }; readonly float leg;
        int n, both, bothFwd, none, locked, bodies; float t, hipLow = 9, hipHigh = 0, hipSum, deep, thighMost, kneeSwing = 999, kneeStance = 999; Vector3 last; bool has;
        readonly List<float>[] foot = { new List<float>(), new List<float>() }, arm = { new List<float>(), new List<float>() }; float longest, run, aside = 9f;
        readonly List<bool>[] ups = { new List<bool>(), new List<bool>() }; readonly List<float>[] slipOf = { new List<float>(), new List<float>() }, fwds = { new List<float>(), new List<float>() };
        // What lasts less than four frames is a toe that brushes the floor, not a step.
        static void Clean(List<bool> u, bool what) { for (int i = 0; i < u.Count;) { int j = i; while (j < u.Count && u[j] == u[i]) j++; if (u[i] == what && j - i < 4 && i > 0 && j < u.Count) for (int k = i; k < j; k++) u[k] = !what; i = j; } }
        void Count()
        {
            both = bothFwd = 0; longest = run = 0f;
            for (int k = 0; k < 2; k++)
            {
                Clean(ups[k], false); Clean(ups[k], true); Side2 q = s[k]; q.Lands.Clear(); q.Slips.Clear(); q.Airs.Clear(); float slid = 0f; int lift = -1;
                for (int i = 1; i < ups[k].Count; i++) { if (ups[k][i] && !ups[k][i - 1]) { q.Slips.Add(slid * 100f); lift = i; } if (!ups[k][i] && ups[k][i - 1]) { q.Lands.Add(i * DT); if (lift > 0) q.Airs.Add((i - lift) * DT); slid = 0f; } if (!ups[k][i] && !ups[k][i - 1]) slid += slipOf[k][i]; }
            }
            for (int i = 0; i < n; i++) { bool two = ups[0][i] && ups[1][i]; if (two) both++; run = two ? run + DT : 0f; longest = MathF.Max(longest, run); if (two && fwds[0][i] > 0f && fwds[1][i] > 0f) bothFwd++; }
        }
        public Gauge(Walker w, MeshFilter[] shoes) { this.w = w; this.shoes = shoes; leg = w.Legs[0].Lower.localPosition.magnitude + w.Legs[0].End.localPosition.magnitude; }
        public void See(Vector3 place, float turn, bool counts)
        {
            t += DT;
            Vector3 vel = has ? (place - last) / DT : Vector3.zero; vel.y = 0f; float pace = vel.magnitude; last = place;
            Vector3 fwd = Quaternion.Euler(0f, turn, 0f) * Vector3.forward, way = pace > 0.2f ? vel / pace : fwd;
            for (int k = 0; k < 2; k++)
            {
                Side2 q = s[k]; var pts = shoes[k].sharedMesh.points; var now = new Vector3[pts.Length]; Transform T = shoes[k].transform; float slip = 9f, low = 9f; bool on = false;
                for (int i = 0; i < pts.Length; i += 3) { now[i] = T.TransformPoint(pts[i]); float h = now[i].y; low = MathF.Min(low, h); if (h > 0.014f) continue; on = true; if (q.Pts != null && q.Pts[i].y <= 0.014f) { Vector3 d = now[i] - q.Pts[i]; d.y = 0f; slip = MathF.Min(slip, d.magnitude); } }
                Vector3 ankle = w.Legs[k].End.position, da = has ? (ankle - q.Ankle) / DT : Vector3.zero; da.y = 0f;
                bool raw = !on || slip < 9f && slip / DT > 0.4f, up = raw;
                q.Fwd = Vector3.Dot(da, way); q.Ankle = ankle; q.Pts = now;
                if (counts) deep = MathF.Max(deep, -low);
                float bend = Vector3.Angle(w.Legs[k].Upper.position - w.Legs[k].Lower.position, w.Legs[k].End.position - w.Legs[k].Lower.position);
                float ang = Quaternion.Angle(q.Thigh, w.Legs[k].Upper.rotation); q.Thigh = w.Legs[k].Upper.rotation;
                if (counts)
                {
                    if (bend > 174f) locked++;
                    if (has) thighMost = MathF.Max(thighMost, ang);
                    if (up) kneeSwing = MathF.Min(kneeSwing, bend); else kneeStance = MathF.Min(kneeStance, bend);
                    if (up && !q.Up) { q.Slips.Add(q.SlipTotal * 100f); q.LiftAt = t; }
                    if (!up && q.Up) { q.Lands.Add(t); if (q.LiftAt > 0) q.Airs.Add(t - q.LiftAt); q.SlipTotal = 0f; }
                    if (!up && slip < 9f) q.SlipTotal += slip;
                    foot[k].Add(Vector3.Dot(ankle - place, way)); arm[k].Add(Vector3.Dot(w.Arms[k].End.position - w.Arms[k].Upper.position, way));
                }
                q.Up = up; if (counts) { ups[k].Add(raw); slipOf[k].Add(slip < 9f ? slip : 0f); fwds[k].Add(MathF.Abs(0f) + q.Fwd - MathF.Max(0.3f, 1.15f * pace)); }
            }
            has = true;
            if (!counts) return;
            n++; aside = MathF.Min(aside, Vector3.Dot(w.Legs[1].End.position - w.Legs[0].End.position, Quaternion.Euler(0f, turn, 0f) * Vector3.right));
            bool two = s[0].Up && s[1].Up; if (two) both++; run = two ? run + DT : 0f; longest = MathF.Max(longest, run);
            // Both overtake the body at the same moment: that is a hop.
            if (MathF.Min(s[0].Fwd, s[1].Fwd) > MathF.Max(0.3f, 1.15f * pace)) bothFwd++;
            float hip = (w.Legs[0].Upper.position.y + w.Legs[1].Upper.position.y) / 2f - place.y; hipSum += hip; hipLow = MathF.Min(hipLow, hip); hipHigh = MathF.Max(hipHigh, hip);
        }
        static float Cor(List<float> a, List<float> b) { float ma = a.Average(), mb = b.Average(), x = 0, y = 0, z = 0; for (int i = 0; i < a.Count; i++) { x += (a[i] - ma) * (b[i] - mb); y += (a[i] - ma) * (a[i] - ma); z += (b[i] - mb) * (b[i] - mb); } return x / MathF.Sqrt(y * z + 1e-9f); }
        public string Row()
        {
            Count();
            var L = s[0].Lands; var R = s[1].Lands; var ph = new List<float>();
            for (int i = 0; i + 1 < L.Count; i++) { var m = R.Where(r => r >= L[i] && r < L[i + 1]).ToArray(); if (m.Length == 1) ph.Add((m[0] - L[i]) / (L[i + 1] - L[i])); else ph.Add(-1f); }
            var ok = ph.Where(p => p >= 0).ToArray(); int odd = ph.Count(p => p < 0);
            var sl = s[0].Slips.Skip(1).Concat(s[1].Slips.Skip(1)).ToArray(); float secs = n * DT;
            string P = ok.Length == 0 ? "  -            " : $"{ok.Average():0.00} {ok.Min():0.00}-{ok.Max():0.00}";
            float A(List<float> v) => (v.Max() - v.Min()) * 100f;
            var airs = s[0].Airs.Concat(s[1].Airs).ToArray();
            return $"{100f * both / n,4:0}% {longest * 1000,4:0}ms {100f * bothFwd / n,4:0.0}% | {P,-15} odd {odd,2} | {(L.Count + R.Count) / secs,4:0.0}/s air {(airs.Length > 0 ? airs.Average() * 1000 : 0),3:0} | arm {Cor(arm[0], foot[0]),5:0.00} {Cor(arm[1], foot[1]),5:0.00} {A(arm[0]),3:0} {A(arm[1]),3:0}cm | slip {(sl.Length > 0 ? sl.Average() : 0),4:0.0} {(sl.Length > 0 ? sl.Max() : 0),5:0.0} | lock {50f * locked / n,3:0}% sw {kneeSwing,3:0} st {kneeStance,3:0} | hips {hipSum / n / leg * 100,3:0}% bob {(hipHigh - hipLow) * 100,4:0.0} | deep {deep * 100,3:0.0} | thigh {thighMost,3:0}/{aside * 100,3:0}";
        }
        public const string Head = "                                both  longest hop | left-right phase, odd | steps, air ms | arm~leg L R, reach | slip avg max cm | locked, bend in swing/stance | hip height of leg, bob cm";
        public bool LeftJustUp; bool wasUp; public bool Lifted() { bool r = s[0].Up && !wasUp; wasUp = s[0].Up; return r; }
    }

    static (Vector3, float) Go(float x, float z, float turn = 0f) => (V(x, 0f, z), turn);
    static float Dash(float t, float pace) { float c = t % 2.6f, whole = MathF.Floor(t / 2.6f); float D(float a) { a -= 0.8f; if (a <= 0) return 0; float r = 0.2f; if (a < r) return a * a / 2 / r; if (a < 1.4f) return a - r / 2; float e = MathF.Min(a - 1.4f, r); return 1.4f - r / 2 + e - e * e / 2 / r; } return pace * (whole * D(2.6f) + D(c)); }
    static Func<float, (Vector3, float)> Line(float p) => t => Go(0, p * t);
    static Func<float, (Vector3, float)> SideWay(float p) => t => Go(p * t, 0);
    static Func<float, (Vector3, float)> BackWay(float p) => t => Go(0, -p * t);
    static Func<float, (Vector3, float)> Ring(float p, float r) => t => Go(r - r * MathF.Cos(p * t / r), r * MathF.Sin(p * t / r), p * t / r * 57.29578f);
    static Func<float, (Vector3, float)> Dashes(float p) => t => Go(0, Dash(t, p));
    static Func<float, (Vector3, float)> Spin(float to, float secs) => t => { float c = MathF.Floor(t / 1.6f); return Go(0, 0, to * c + to * Mathf.SmoothStep(0, 1, (t - c * 1.6f) / secs)); };
}
