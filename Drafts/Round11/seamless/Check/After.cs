using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// He leans over the bed, as NightEyes.Lean poses him: from the pillow, and from beside the bed. The bed is only its boxes.
static partial class Look
{
    static readonly float[] Moments = { 1.6f };
    static void Eyes(DemonScare scare, Vector3 view) { }

    static GameObject Bed()
    {
        var s = new Sculpt();
        Paint red = Paint.Of("#7d1f2c", 0.2f), wood = Paint.Of("#432d20", 0.2f), stone = Paint.Of("#7d7580", 0.12f), cloth = Paint.Of("#c9c0ab", 0.1f);
        s.Box(red, V(0f, 0.66f, 2.91f), V(1.46f, 0.21f, 1.48f), 0.03f);
        s.Box(red, V(0f, 1.2f, 4.32f), V(1.4f, 0.55f, 0.1f), 0.03f);
        foreach (float x in new[] { -0.92f, -0.22f, 0.22f, 0.92f }) s.Box(cloth, V(x, 0.92f, 4f), V(0.3f, 0.06f, 0.2f), 0.03f);
        foreach (float x in new[] { -1.4f, 1.4f }) foreach (float z in new[] { 1.51f, 4.31f }) s.Box(wood, V(x, 1.7f, z), V(0.09f, 1.7f, 0.09f), 0.01f);
        s.Box(wood, V(-2f, 0.33f, 4.1f), V(0.23f, 0.33f, 0.23f), 0.01f);
        s.Box(stone, V(0f, -0.05f, 0f), V(5.5f, 0.05f, 4.5f), 0.01f);
        s.Box(stone, V(0f, 2f, -4.6f), V(5.5f, 2f, 0.1f), 0.01f);
        s.Box(stone, V(0f, 2f, 4.6f), V(5.5f, 2f, 0.1f), 0.01f);
        var g = new GameObject("bed");
        g.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("bed");
        return g;
    }

    static byte[] Lean(int who, float danger, float since, bool isNear, bool isOutside, int w, int h)
    {
        float[] across = { -0.92f, -0.22f, 0.22f, 0.92f };
        Vector3 eye = V(across[who], 0.87f + 0.3f, 3.9f), ahead = V(0f, 0f, -1f);
        float side = MathF.Sign(across[who]);
        Vector3 way = (V(side, 0f, 0f) + ahead * 0.65f).normalized, over = Vector3.Cross(Vector3.up, way);
        float far = (isNear ? 0.36f : 0.52f) - 0.02f * since;
        Vector3 face = eye + way * far + Vector3.up * 0.26f;
        Shape(danger, 0.2f * danger);
        demon.transform.position = V(eye.x, 0f, eye.z) + way * (far + 0.75f);
        var gait = new DemonGait(demon.Walker, 4);
        for (int i = 0; i < 40; i++) gait.Show(1f / 60f, danger, Vector3.zero, eye, HunterMood.Searches);
        CatchPose.Bend(demon.Walker, face, eye, 0f, 12f, new[] { eye + over * 0.3f + way * 0.12f + Vector3.down * 0.16f, eye - over * 0.3f + way * 0.12f + Vector3.down * 0.16f });
        foreach (Transform e in demon.Eyes) (e.localScale, e.rotation) = (Vector3.one, Quaternion.LookRotation(eye - e.position));
        Collect(demon.gameObject, Bed());
        Vector3 sheen = demon.transform.position + (eye - demon.transform.position).normalized * 1.3f + Vector3.up * 1.6f;
        var mood = new Mood { Sky = V(0.03f, 0.026f, 0.028f), Ground = V(0.02f, 0.014f, 0.012f), Back = V(0.008f, 0.006f, 0.006f), Lamps = new[] { (V(-2f, 1.05f, 4.1f), V(1f, 0.6f, 0.25f) * 1.6f), (V(4.6f, 0.6f, 2.55f), V(1f, 0.4f, 0.12f) * 9f), (V(2.4f, 2f, -1.3f), V(1f, 0.6f, 0.3f) * 9f), (sheen, V(0.6f, 0.7f, 1f) * 1.2f) } };
        if (isOutside) return Draw(V(side * 4.2f, 2.1f, 0.6f), V(side * 1.2f, 1f, 3.6f), 50f, w, h, Moods["even"]);
        return Draw(eye, face + Vector3.up * 0.04f, 68f, w, h, mood);
    }

    static partial void More(string folder, string[] what)
    {
        if (!what.Contains("lean")) return;
        Sheet($"{folder}/lean.png", 2, 800, 450, new[] { Lean(0, 0.15f, 0.8f, false, false, 800, 450), Lean(0, 1f, 2f, true, false, 800, 450), Lean(1, 0.6f, 2f, true, false, 800, 450), Lean(3, 1f, 0.8f, false, false, 800, 450), Lean(0, 1f, 2f, true, true, 800, 450), Lean(1, 0.15f, 2f, true, true, 800, 450) });
    }
}
