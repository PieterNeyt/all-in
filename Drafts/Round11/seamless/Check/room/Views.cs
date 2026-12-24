using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The view of NightLook from every door, taken apart in direct light, bounced light and colour, so that settings can be tried without shooting again.
public static partial class Tool
{
    const int Wide = 480, High = 270;
    const float Exposure = 1.6245f, Mist = 0.012f;

    struct Dot { public Vector3 Color, Direct, Bounced; public float Glow, Far, Up; public bool Is; }

    // As ACES in URP without a table: exact fit of RRT and ODT, with saturation -18.
    static float Aces(float x) => Mathf.Clamp01(x * (278.5085f * x + 10.7772f) / (x * (293.6045f * x + 88.7122f) + 80.6889f));
    static float Screen(float v) => v <= 0.0031308f ? v * 12.92f : 1.055f * MathF.Pow(v, 1f / 2.4f) - 0.055f;

    static Vector3 Shown(Vector3 c)
    {
        c *= Exposure;
        float grey = 0.2126f * c.x + 0.7152f * c.y + 0.0722f * c.z;
        c = Vector3.one * grey + (c - Vector3.one * grey) * 0.82f;
        // To AP1 and back.
        Vector3 a = V(0.6131f * c.x + 0.3395f * c.y + 0.0474f * c.z, 0.0702f * c.x + 0.9164f * c.y + 0.0134f * c.z, 0.0206f * c.x + 0.1096f * c.y + 0.8698f * c.z);
        a = V(Aces(a.x), Aces(a.y), Aces(a.z));
        float y = 0.2722f * a.x + 0.6741f * a.y + 0.0537f * a.z;
        a = Vector3.one * y + (a - Vector3.one * y) * 0.93f;
        Vector3 r = V(1.7051f * a.x - 0.6218f * a.y - 0.0833f * a.z, -0.1303f * a.x + 1.1408f * a.y - 0.0105f * a.z, -0.024f * a.x - 0.129f * a.y + 1.153f * a.z);
        return V(Screen(Mathf.Clamp01(r.x)), Screen(Mathf.Clamp01(r.y)), Screen(Mathf.Clamp01(r.z)));
    }

    static void Views(string folder, string[] settings)
    {
        Vector3 back = V(0f, 0f, -1f);
        var views = new (string name, Vector3 at, Vector3 way)[] { ("up", V(-0.92f, 1.17f, 3.9f), Quaternion.Euler(-32f, 180f, 0f) * Vector3.forward), ("down", V(-0.92f, 1.17f, 3.9f), Quaternion.Euler(-6f, 180f, 0f) * Vector3.forward), ("sits", V(-0.92f, 1.59f, 3.6f), Quaternion.Euler(-6f, 180f, 0f) * Vector3.forward), ("stands", V(-1.35f, 1.43f, 0.4f), back), ("inner", V(0.22f, 1.17f, 3.9f), Quaternion.Euler(-6f, 180f, 0f) * Vector3.forward) };
        foreach ((string name, Vector3 at, Vector3 way) in views)
        {
            Dot[] dots = See(at, way);
            var pixels = new byte[Wide * High * 3];
            Parallel.For(0, dots.Length, i =>
            {
                Dot d = dots[i];
                Vector3 c = d.Is ? Vector3.Scale(d.Color * 0.83f, d.Bounced * 1.5f + Vector3.one * 0.02f + d.Direct + Vector3.one * d.Glow) : Vector3.zero;
                c = Shown(c);
                (pixels[i * 3], pixels[i * 3 + 1], pixels[i * 3 + 2]) = ((byte)(c.x * 255f), (byte)(c.y * 255f), (byte)(c.z * 255f));
            });
            Save(Path.Combine(folder, $"bed_{name}.png"), Wide, High, pixels);
        }
    }

    static Dot[] See(Vector3 from, Vector3 f)
    {
        var dots = new Dot[Wide * High];
        Vector3 r = Vector3.Cross(Vector3.up, f).normalized, u = Vector3.Cross(f, r);
        float k = MathF.Tan(34f * Mathf.Deg2Rad) / (High / 2f);
        Parallel.For(0, dots.Length, i =>
        {
            Vector3 d = (f + r * ((i % Wide + 0.5f - Wide / 2f) * k) + u * ((High / 2f - i / Wide - 0.5f) * k)).normalized;
            if (!Rays.Shoot(from, d, 200f, out RoomRays.Hit hit)) return;
            Color c = Rays.Color[hit.Side];
            Vector3 n = Rays.Normal[hit.Side], at = from + d * hit.Far;
            if (hit.IsBack) n = -n;
            at += n * 0.004f;
            Vector3 bounced = bounce.Arriving(at, n) * 1.3f;
            dots[i] = new Dot { Is = true, Color = V(c.r, c.g, c.b), Bounced = Vector3.Max(bounced, Vector3.zero), Direct = Lit(at, n) - bounced, Glow = Rays.Glow[hit.Side], Far = hit.Far, Up = n.y };
        });
        return dots;
    }
}
