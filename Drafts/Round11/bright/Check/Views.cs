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

    // name=door|door2|door3 ... each setting "tag:gain:r,g,b:share of the lamps:share of the bounced light"
    static void Views(string folder, string[] settings)
    {
        string room = Plan.Name.ToLowerInvariant().Replace(' ', '_');
        foreach (RoomPlan.Port port in Plan.Ports.OrderBy(p => p.Name == "Hall" ? 0 : 1))
        {
            Vector3 ahead = Quaternion.Euler(0f, port.Turn + 180f, 0f) * Vector3.forward;
            Dot[] dots = See(port.At + ahead * 1.4f + Vector3.up * 1.6f, ahead);
            foreach (string setting in settings)
            {
                string[] p = setting.Split(':');
                Vector3 least = P(p[2]);
                float gain = N(p[1]), lampsLeft = N(p[3]), left = N(p[4]);
                var pixels = new byte[Wide * High * 3];
                var light = new float[Wide * High];
                int black = 0;
                Parallel.For(0, dots.Length, i =>
                {
                    Dot d = dots[i];
                    Vector3 c = Vector3.zero;
                    if (d.Is)
                    {
                        // Corners keep a quarter to themselves, dirt takes a sixth.
                        Vector3 around = (d.Bounced * gain + least * (0.75f + 0.25f * d.Up)) * left;
                        float even = 0.2126f * around.x + 0.7152f * around.y + 0.0722f * around.z;
                        around = Vector3.Lerp(around, V(0.89f, 1f, 1.26f) * even, Mathf.Lerp(0.65f, 0.3f, Mathf.Clamp01(even * 5f)));
                        c = Vector3.Scale(d.Color * 0.83f, around * 0.75f + d.Direct * lampsLeft + Vector3.one * d.Glow);
                        c = Vector3.Lerp(Vector3.one * 0.011f, c, MathF.Exp(-Mist * d.Far));
                    }
                    c = Shown(c);
                    // Vignette of 0.4.
                    float x = ((i % Wide + 0.5f) / Wide - 0.5f) * 1.2f, y = ((i / Wide + 0.5f) / High - 0.5f) * 1.2f;
                    c *= MathF.Pow(Mathf.Clamp01(1f - x * x - y * y), 0.4f * 0.2f * 5f / 2.2f);
                    (pixels[i * 3], pixels[i * 3 + 1], pixels[i * 3 + 2]) = ((byte)(c.x * 255f), (byte)(c.y * 255f), (byte)(c.z * 255f));
                    light[i] = (0.2126f * pixels[i * 3] + 0.7152f * pixels[i * 3 + 1] + 0.0722f * pixels[i * 3 + 2]) / 2.55f;
                });
                for (int i = 0; i < light.Length; i++) if (Math.Max(pixels[i * 3], Math.Max(pixels[i * 3 + 1], pixels[i * 3 + 2])) <= 5) black++;
                Array.Sort(light);
                Console.WriteLine($"{Plan.Name,-17} {port.Name,-9} {p[0],-10} mean {light.Average(),5:0.0} median {light[light.Length / 2],5:0.0} light {light[light.Length * 9 / 10],5:0.0} black {100f * black / light.Length,5:0.0}");
                Save(Path.Combine(folder, $"{room}_{port.Name}_{p[0]}.png"), Wide, High, pixels);
            }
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
