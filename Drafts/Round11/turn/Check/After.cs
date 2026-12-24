using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The new scare, and the drag through a bare corridor with doorways: a floor, walls and light about as weak as in the rooms.
static partial class Look
{
    static readonly float[] Moments = { 0.1f, 0.2f, 0.3f, 0.4f, 0.46f, 0.7f, 0.9f, 1.07f, 1.13f, 1.35f, 1.6f, 1.7f };
    static readonly (string name, float eye)[] Bodies = { ("2 The big one", 1.4f), ("1 The IT nerd", 1.76f), ("3 The tiny tourist", 1.25f), ("4 The gym bro", 1.57f) };
    static void Eyes(DemonScare scare, Vector3 view) { for (int i = 0; i < 2; i++) { demon.Eyes[i].rotation = Quaternion.LookRotation(view - demon.Eyes[i].position) * scare.Dart(i); demon.Eyes[i].localScale = Vector3.one * scare.Bulge; } }

    static GameObject corridor;

    static GameObject Corridor()
    {
        var s = new Sculpt();
        Paint stone = Paint.Of("#6b6256", 0.12f).With(global::Pattern.Leather, "#1d1813", 3f), wall = Paint.Of("#5d5348", 0.08f).With(global::Pattern.Leather, "#1d1813", 3f), wood = Paint.Of("#4a2d1c", 0.2f);
        for (int x = -2; x < 3; x++) for (int z = -4; z < 14; z++) s.Box(stone, V(x * 0.8f, -0.05f, z * 0.8f), V(0.39f, 0.05f, 0.39f), 0.01f);
        foreach (float side in new[] { -1f, 1f })
            for (int k = -1; k < 4; k++)
            {
                for (int row = 0; row < 7; row++) s.Box(wall, V(side * 2.1f, 0.25f + row * 0.5f, k * 3f), V(0.1f, 0.24f, 0.85f), 0.02f);
                s.Box(wood, V(side * 2.15f, 1.2f, k * 3f + 1.5f), V(0.05f, 1.2f, 0.6f), 0.01f);
                foreach (float edge in new[] { -0.62f, 0.62f }) s.Box(wood, V(side * 2.05f, 1.25f, k * 3f + 1.5f + edge), V(0.12f, 1.25f, 0.06f), 0.01f);
            }
        var g = new GameObject("corridor");
        g.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("corridor");
        return g;
    }

    static (Vector3 head, Vector3 held, DemonGait gait) Drag(Walker body, float tall, float danger, float seconds, bool isBack)
    {
        demon.transform.SetPositionAndRotation(V(0f, 0f, 0f), Quaternion.identity);
        foreach (Transform eye in demon.Eyes) eye.localScale = Vector3.one;
        Shape(danger, isBack ? 0.7f * danger : 0.2f * danger);
        var gait = new DemonGait(demon.Walker, 4);
        float reach = DragPose.Reach(body, tall), gone = 0.001f, taken = 2f;
        Vector3 head = V(0.25f, 0f, -reach), held = default;
        for (float t = 0f; t < seconds; t += 1f / 60f)
        {
            taken += 1f / 60f;
            demon.transform.position += Vector3.forward / 60f;
            Vector3 at = demon.transform.position, away = head - at;
            Vector3 now = at + away.normalized * MathF.Min(away.magnitude, reach * (1f - 0.05f * MathF.Abs(MathF.Sin(taken * 3f))));
            gone += (now - head).magnitude;
            head = now;
            held = gait.Held = DragPose.Held(at, head);
            gait.Show(1f / 60f, danger, Vector3.forward, isBack && t > seconds - 1f ? head + V(0f, DragPose.EyeHigh, 0f) : at + V(0f, 1.7f, 5f), HunterMood.Drags);
        }
        Vector3 way = isBack ? head + V(0f, DragPose.EyeHigh, 0f) : demon.transform.position + V(0f, 1.7f, 5f);
        foreach (Transform eye in demon.Eyes) eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(Quaternion.Inverse(demon.Walker.Head.rotation) * (way - eye.position)), 24f);
        body.Stand(head, Quaternion.identity, head + V(body.Apart(0), 0f, 0f), head + V(body.Apart(1), 0f, 0f), Quaternion.identity);
        DragPose.Lie(body, tall, head, demon.transform.position, held, gone);
        return (head, held, gait);
    }

    static byte[] Dragged(int who, float danger, float seconds, bool isBack, bool isOutside, int w, int h)
    {
        (string name, float tall) = Bodies[who];
        GameObject friend = People.Build(People.Friends.First(p => p.Name == name));
        foreach (Transform fist in friend.GetComponentsInChildren<Transform>().Where(t => t.name == "Fist").ToArray()) fist.gameObject.SetActive(false);
        var body = friend.AddComponent<Walker>();
        body.Find(Speaker.Nerd, Walker.Hold.Side);
        (Vector3 head, Vector3 held, _) = Drag(body, tall, danger, seconds, isBack);
        if (!isOutside) body.Head.gameObject.SetActive(false);
        corridor ??= Corridor();
        Collect(demon.gameObject, friend, corridor);
        Vector3 eye = head + Vector3.up * DragPose.EyeHigh, ahead = Vector3.ProjectOnPlane(demon.transform.position - head, Vector3.up);
        // Sheen lights only him; here everything, so it is left out of the picture of the room and he gets less than in the game.
        Vector3 glow = V(1f, 0.342f, 0.133f) * 2f;
        var mood = new Mood { Sky = V(0.011f, 0.011f, 0.014f), Ground = V(0.006f, 0.005f, 0.005f), Back = V(0.002f, 0.002f, 0.0025f), Fixed = true, Bare = true, Lamps = new[] { (Vector3.Lerp(eye, held, 0.55f) + Vector3.up * 1.1f, glow) } };
        if (isOutside) return Draw(head + V(2f, 1.5f, -0.3f), head + V(0f, 0.6f, 1.2f), 50f, w, h, new Mood { Sky = V(0.12f, 0.12f, 0.12f), Ground = V(0.06f, 0.06f, 0.06f), Back = V(0.05f, 0.05f, 0.05f), Fixed = true, Bare = true, Lamps = new[] { (head + V(1.5f, 2.6f, 0f), V(1f, 1f, 1f) * 1.5f) } });
        return Draw(eye, eye + Quaternion.LookRotation(ahead) * Quaternion.Euler(-13f, 0f, 0f) * Vector3.forward, 68f, w, h, mood);
    }

    static partial void More(string folder, string[] what)
    {
        Shoot(folder, what);
        if (what.Contains("drag")) Sheet($"{folder}/drag.png", 2, 960, 540, new[] { Dragged(1, 1f, 1.3f, false, false, 960, 540), Dragged(1, 1f, 2.6f, true, false, 960, 540), Dragged(2, 0.5f, 1.8f, false, false, 960, 540), Dragged(0, 0.5f, 2.6f, true, false, 960, 540) });
        if (what.Contains("friends")) Sheet($"{folder}/friends.png", 2, 800, 600, new[] { Dragged(1, 1f, 1.3f, false, true, 800, 600), Dragged(0, 0.5f, 2.6f, true, true, 800, 600) });
    }
}
