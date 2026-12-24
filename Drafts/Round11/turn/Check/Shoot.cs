using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The film of DemonTurn: film=<seconds,seconds...> or sheet, or strip=<from>,<to>,<count>.
static partial class Look
{
    static Vector3 Lit(Light light) => V(MathF.Pow(light.color.r, 2.2f), MathF.Pow(light.color.g, 2.2f), MathF.Pow(light.color.b, 2.2f)) * light.intensity;

    static byte[] Shot(DemonTurn turn, float t, int w, int h, bool isLit)
    {
        turn.Show(t);
        if (turn.IsBlack) return new byte[w * h * 3];
        Collect(demon.gameObject);
        Light lamp = demon.Lamp, sheen = demon.Sheen, rim = demon.Turn.Rim;
        lamp.color = new Color(1f, 0.62f, 0.4f);
        var mood = new Mood { Sky = V(0.004f, 0.004f, 0.006f), Ground = V(0.003f, 0.002f, 0.002f), Back = V(0.002f, 0.002f, 0.0025f), Fixed = true, Bare = true, Lamps = new[] { (lamp.transform.position, Lit(lamp)), (sheen.transform.position, Lit(sheen)), (rim.transform.position, Lit(rim)) } };
        if (isLit) mood = new Mood { Sky = V(0.15f, 0.15f, 0.15f), Ground = V(0.08f, 0.08f, 0.08f), Back = V(0.05f, 0.05f, 0.06f), Fixed = true, Bare = true, Lamps = mood.Lamps };
        roll = turn.Turn;
        byte[] picture = Draw(turn.Eye, turn.Eye + turn.Turn * Vector3.forward, turn.View, w, h, mood);
        roll = null;
        return picture;
    }

    static void Shoot(string folder, string[] what)
    {
        string Of(string kind) => what.FirstOrDefault(w => w.StartsWith(kind + "="))?.Substring(kind.Length + 1);
        float[] Numbers(string s) => s.Split(',').Select(n => float.Parse(n, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        string film = Of("film"), strip = Of("strip");
        demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        float[] times = film != null ? Numbers(film) : strip != null ? Enumerable.Range(0, (int)Numbers(strip)[2]).Select(i => Mathf.Lerp(Numbers(strip)[0], Numbers(strip)[1], i / (Numbers(strip)[2] - 1f))).ToArray() : null;
        if (times == null) return;
        int columns = (int)Numbers(Of("columns") ?? "4")[0], w = (int)Numbers(Of("w") ?? "480")[0], h = w * 9 / 16;
        var turn = new DemonTurn(demon, !what.Contains("less"), what.Contains("fewer"), what.Contains("calm"));
        var pictures = new List<byte[]>();
        float at = 0f;
        foreach (float t in times)
        {
            // Everything before it too, for the slime and the drops.
            for (at = MathF.Max(at, t - 0.6f); at < t - 1f / 60f; at += 1f / 60f) turn.Show(at);
            pictures.Add(Shot(turn, t, w, h, what.Contains("lit")));
        }
        Sheet($"{folder}/{Of("name") ?? "film"}.png", columns, w, h, pictures);
    }
}
