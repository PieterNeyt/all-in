using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What the hall shows of how far they are: by the door of the players' room, on the left wall. Origin on the floor under the wall, z out of it.
public static partial class Bedroom
{
    public const string HallTrophy = "Hall trophy", HallTool = "Hall tool", HallPoster = "Hall poster", HallCandles = "Hall candles";

    // Looks at the wall.
    static readonly Quaternion AtWall = Quaternion.LookRotation(Vector3.back);

    static GameObject[] HallSigns()
    {
        var made = new List<GameObject>();
        void Make(string name, Action<Sculpt> add) => made.Add(Merged(name, add));
        for (int i = 0; i < Locks.All.Length; i++) { int which = i; Make($"{HallTrophy} {i}", s => Trophy(s, which)); }
        for (int i = 0; i < 5; i++) { int which = i; Make($"{HallTool} {i}", s => WornTool(s, which)); }
        for (int i = 1; i <= LodgeRules.Posters; i++) { int upTo = i; Make($"{HallPoster} {i}", s => Wanted(s, upTo)); }
        for (int i = 1; i <= LodgeRules.Candles; i++) { int upTo = i; Make($"{HallCandles} {i}", s => OwnCandles(s, upTo)); }
        return made.ToArray();
    }

    static void Nail(Sculpt s, Vector3 at)
    {
        s.Tube(Castle.Iron, 0.005f, 6, at, at + V(0f, 0.004f, 0.07f));
        s.Lathe(Castle.Iron, at + V(0f, 0.004f, 0.066f), Vector3.forward, 8, H(0.011f, 0f), H(0.009f, 0.006f), H(0f, 0.008f));
    }

    // In the order of Locks.All: what they got out of every lock.
    static void Trophy(Sculpt s, int which)
    {
        Vector3 nail = V(0f, 1.74f, 0.03f), at = nail + V(0f, -0.17f, 0.045f);
        Nail(s, nail);
        s.Tube(Rope, 0.0035f, 5, nail + V(-0.004f, 0f, 0.05f), nail + V(-0.05f, -0.1f, 0.05f), nail + V(-0.002f, -0.17f, 0.05f), nail + V(0.05f, -0.1f, 0.05f), nail + V(0.004f, 0f, 0.05f));
        if (which == 0)
        {
            // The seal of the library, in two halves.
            Paint wax = Paint.Of("#7c1a1c", 0.45f);
            foreach (float side in Sides)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, side * 9f);
                Vector3 middle = at + V(side * 0.012f, -0.1f, 0f);
                Vector3 Edge(float t, float size, float up) => middle + turn * V(side * Mathf.Cos((t - 0.5f) * Mathf.PI) * size, Mathf.Sin((t - 0.5f) * Mathf.PI) * size, up);
                Flat(s, wax, Vector3.forward, Enumerable.Range(0, 12).Select(i => Edge(i / 11f, 0.1f + 0.008f * Mathf.Sin(i * 2f), 0.014f)).ToArray());
                s.Tube(wax.Times(0.8f), Enumerable.Range(0, 12).Select(i => Edge(i / 11f, 0.1f + 0.008f * Mathf.Sin(i * 2f), 0.005f)).ToArray(), _ => 0.012f, 7);
                s.Tube(wax.Times(1.3f), Enumerable.Range(0, 9).Select(i => Edge(i / 8f, 0.055f, 0.016f)).ToArray(), _ => 0.004f, 5);
            }
        }
        else if (which == 1)
        {
            // The bolt of the bath house, burnt through.
            s.Tube(Rusty, new[] { at + V(-0.02f, 0f, 0f), at + V(0.004f, -0.13f, 0.004f), at + V(-0.004f, -0.24f, 0f) }, _ => 0.026f, 12);
            s.Lathe(Paint.Of("#c56a2a", 0.4f, 0.3f), at + V(-0.004f, -0.238f, 0f), Vector3.down, 12, H(0.027f, 0f), H(0.03f, 0.012f), H(0.018f, 0.03f), H(0f, 0.022f));
            s.Tube(Castle.Iron, Enumerable.Range(0, 13).Select(i => at + V(-0.02f, 0.01f, 0f) + (Vector3)Ring(i * 30f, 0.045f, 0.045f)).ToArray(), _ => 0.009f, 7);
        }
        else if (which == Locks.Mouth)
        {
            // A tooth that came out when the mouth tore, with some of the gum.
            s.Tube(Paint.Of("#a08e62", 0.7f).With(Pattern.Enamel, "#3a2410", 1f), new[] { at + V(0.004f, 0.01f, 0f), at + V(-0.004f, -0.07f, 0.004f), at + V(0f, -0.15f, 0.006f), at + V(0.006f, -0.215f, 0.002f) }, t => Mathf.Lerp(0.024f, 0.044f, Mathf.SmoothStep(0f, 1f, t * 1.4f)) * Mathf.Sqrt(Mathf.Max(0.02f, 1f - Mathf.Pow(t, 14f))), 12);
            s.Tube(Paint.Of("#4a1216", 0.8f), Enumerable.Range(0, 13).Select(i => at + V(-0.002f, -0.055f + 0.012f * Mathf.Sin(i * 2.6f), 0f) + Quaternion.Euler(90f, 0f, 0f) * (Vector3)Ring(i * 30f, 0.034f, 0.034f)).ToArray(), t => 0.009f, 6);
        }
        else
        {
            // A plank of the dining hall with the nails still in it, and a fork.
            s.Box(Plank.Times(1.1f), at + V(0f, -0.09f, 0f), V(0.17f, 0.045f, 0.013f), 0.004f, Quaternion.Euler(0f, 0f, -9f), 1);
            foreach (float side in Sides) s.Tube(Rusty, 0.0035f, 5, at + V(side * 0.12f, -0.09f - side * 0.019f, 0.01f), at + V(side * 0.12f, -0.085f - side * 0.019f, 0.05f), at + V(side * 0.14f, -0.075f - side * 0.019f, 0.065f));
            s.Tube(Tinned, 0.005f, 6, at + V(-0.02f, -0.22f, 0.022f), at + V(0f, -0.09f, 0.022f), at + V(0.006f, -0.045f, 0.024f));
            for (int i = -1; i <= 1; i++) s.Tube(Tinned, 0.0026f, 5, at + V(0.006f, -0.045f, 0.024f), at + V(0.01f + i * 0.012f, -0.02f, 0.026f), at + V(0.013f + i * 0.012f, 0.025f, 0.022f));
        }
        Quaternion lies = AtWall * Quaternion.Euler(0f, 0f, which * 4f - 4f);
        Vector3 label = nail + V(0f, -0.52f, 0.012f);
        Pinned(s, Aged, label, lies, 0.145f, 0.05f);
        Says(s, Pencil, Blunt, label + V(0f, -0.004f, 0.012f), lies, new[] { "LIBRARY", "BATHS", "DINING HALL", "THRONE ROOM" }[which], 0.0046f, 0.28f);
    }

    // What Gerald sold them, after they used it, in the order of Lodge.Tools. Too far gone to pick up.
    static void WornTool(Sculpt s, int which)
    {
        if (which == 0)
        {
            // It broke on his head.
            Vector3 foot = V(-0.1f, 0.13f, 0.3f), top = V(-0.06f, 1.02f, 0.07f);
            s.Tube(Raw.Times(0.8f), 0.014f, 8, foot, (foot + top) / 2f + V(0.01f, 0f, 0f), top);
            foreach (float side in Sides) s.Prism(Raw, top, H(0.009f, 0.009f), top + V(side * 0.008f, 0.07f + side * 0.02f, 0f), H(0.001f, 0.001f));
            s.Lathe(Wood, foot + V(0f, 0.03f, 0f), Vector3.down, 12, H(0.02f, 0f), H(0.05f, 0.02f), H(0.06f, 0.05f), H(0f, 0.05f));
            for (int i = 0; i < 14; i++) s.Tube(Straw.Times(R(0.6f, 0.9f)), 0.0045f, 4, foot + V(R(-0.04f, 0.04f), -0.01f, R(-0.03f, 0.03f)), foot + V(R(-0.1f, 0.1f), R(-0.126f, -0.07f), R(-0.07f, 0.09f)));
        }
        else if (which == 1)
        {
            Crate(s, V(0.3f, 0f, 0.24f), 0f, V(0.17f, 0.09f, 0.12f));
            Says(s, Crayon, Blunt, V(0.3f, 0.09f, 0.373f), AtWall, "EMPTY", 0.0075f, 0.3f);
            s.Tube(Rope.Times(0.6f), 0.0035f, 5, V(0.2f, 0.205f, 0.2f), V(0.27f, 0.22f, 0.24f), V(0.36f, 0.205f, 0.22f), V(0.485f, 0.18f, 0.3f), V(0.5f, 0.02f, 0.34f));
        }
        else if (which == 2)
        {
            Vector3 at = V(-0.14f, 0.043f, 0.5f), way = Quaternion.Euler(0f, 35f, 0f) * Vector3.right;
            s.Lathe(Rusty, at, way, 14, H(0f, 0f), H(0.026f, 0f), H(0.026f, 0.13f), H(0.042f, 0.17f), H(0.042f, 0.19f), H(0.035f, 0.19f), H(0.02f, 0.165f), H(0f, 0.165f));
            foreach ((float x, float z) in new[] { (-0.2f, 0.6f), (-0.06f, 0.62f), (-0.12f, 0.67f) }) s.Tube(Mustard, 0.013f, 8, V(x, 0.014f, z), V(x + 0.045f, 0.014f, z + 0.02f));
        }
        else if (which == 3)
        {
            Vector3 nail = V(-0.5f, 1.2f, 0.03f);
            Nail(s, nail);
            s.Tube(Brass.Times(0.7f), Enumerable.Range(0, 11).Select(i => nail + V(-0.16f + i * 0.032f, -0.06f - 0.05f * Mathf.Sin(i * 0.5f), 0.05f)).ToArray(), t => 0.01f + 0.045f * Mathf.Pow(t, 4f), 12);
            s.Tube(Rope, 0.003f, 5, nail + V(-0.12f, -0.08f, 0.05f), nail + V(0f, 0.004f, 0.06f), nail + V(0.1f, -0.08f, 0.05f));
        }
        else
        {
            Vector3 foot = V(0.06f, 0.012f, 0.24f), top = V(0.1f, 0.68f, 0.06f);
            s.Tube(Rusty, 0.014f, 8, foot, Vector3.Lerp(foot, top, 0.45f) + V(0.05f, 0f, 0.02f), Vector3.Lerp(foot, top, 0.7f) + V(0.1f, 0f, 0.03f), top + V(0.02f, 0f, 0f), top + V(-0.05f, 0.04f, 0.02f));
        }
    }

    // Stuck in their own wax. The big ones with all the light are of the house.
    static void OwnCandles(Sculpt s, int upTo)
    {
        (float x, float z, float high, bool burns)[] all = { (0f, 0.16f, 0.11f, true), (0.09f, 0.22f, 0.05f, false), (-0.08f, 0.2f, 0.07f, false), (0.17f, 0.15f, 0.14f, true), (-0.17f, 0.17f, 0.035f, false), (0.05f, 0.32f, 0.03f, false), (-0.03f, 0.27f, 0.09f, true), (0.26f, 0.2f, 0.06f, false), (-0.26f, 0.15f, 0.12f, false) };
        for (int i = 0; i < upTo * 3; i++)
        {
            Vector3 at = V(all[i].x, 0f, all[i].z);
            if (all[i].burns) CandleOn(s, at, all[i].high, 0.021f);
            else Stub(s, at, all[i].high, 0.021f);
        }
    }
}
