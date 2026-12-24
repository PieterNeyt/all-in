// Draws the demon: heads, bodies, the scare as the player sees it. look <folder> <what ...>
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static DemonLook demon;

    static readonly Mood Night = new Mood { Sky = V(0.014f, 0.016f, 0.024f), Ground = V(0.009f, 0.007f, 0.006f), Back = V(0.004f, 0.0035f, 0.004f), Lamps = new[] { (V(1.7f, 2.3f, 2.2f), V(1f, 0.55f, 0.25f) * 7f), (V(-2f, 2.6f, -2f), V(0.35f, 0.5f, 0.85f) * 6f) } };

    static void Shape(float danger, float open)
    {
        foreach (DemonPart part in demon.Parts) part.Show(danger, open);
        foreach (DemonJoint joint in demon.Joints) joint.Show(danger);
        demon.Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
        demon.Hat.gameObject.SetActive(danger < 0.66f);
    }

    static void Collect(params GameObject[] all) { corners = new List<Corner>(); foreach (GameObject g in all) Gather(g.transform, true); }

    static byte[] Head(float danger, float open, float turn, float low, int size, Mood mood)
    {
        Shape(danger, open);
        Transform head = demon.Walker.Head;
        demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        demon.Walker.Body.localPosition = V(0f, 1.2f, 0f);
        demon.Walker.Body.localRotation = Quaternion.identity;
        head.rotation = Quaternion.Euler(0f, turn, 0f);
        foreach (Transform eye in demon.Eyes) eye.localRotation = Quaternion.Euler(0f, Mathf.Clamp(-turn, -14f, 14f), 0f);
        Collect(demon.gameObject);
        Vector3 at = head.position + V(0f, Mathf.Lerp(0.2f, 0.19f, danger) - 0.13f * open * danger, 0.02f);
        return Draw(at + V(0f, low, 1.35f), at, Mathf.Lerp(20f, 31f, danger) + 5f * open * danger, size, size, mood);
    }

    static byte[] Whole(float danger, float turn, HunterMood what, float pace, GameObject friend, int w, int h, Mood mood, float time = 2.13f)
    {
        var gait = new DemonGait(demon.Walker, 4);
        Shape(danger, danger > 0.4f ? 0.3f * danger : 0f);
        demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        for (float t = 0f; t < time; t += 1f / 60f)
        {
            demon.transform.position += Vector3.forward * (pace / 60f);
            gait.Show(1f / 60f, danger, Vector3.forward * pace, demon.transform.position + V(0f, 1.5f, 6f), what);
        }
        // The whole is turned after he took his pose.
        Vector3 place = demon.transform.position;
        demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, turn, 0f));
        if (friend != null) (friend.transform.localPosition, friend.transform.localRotation) = (V(1.0f, 0f, 0f), Quaternion.Euler(0f, turn * 0.6f, 0f));
        Collect(friend == null ? new[] { demon.gameObject } : new[] { demon.gameObject, friend });
        return Draw(V(0.4f, 1.35f, 5.4f), V(friend == null ? 0f : 0.48f, 1.2f, 0f), 28f, w, h, mood);
    }

    static byte[] Scare(float danger, float time, int w, int h)
    {
        demon.transform.SetPositionAndRotation(V(0f, 0f, 0.9f), Quaternion.Euler(0f, 180f, 0f));
        var view = new GameObject("view").transform;
        view.SetPositionAndRotation(V(0f, 1.62f, 0f), Quaternion.Euler(0f, 70f, 0f));
        var scare = new DemonScare(demon.Walker, view, danger, true, false);
        Quaternion turn = view.rotation;
        const float step = 1f / 120f;
        for (float t = 0f; t < time; t += step)
        {
            Shape(scare.Danger, scare.Open);
            turn = scare.Show(step);
        }
        foreach (Transform eye in demon.Eyes) eye.rotation = Quaternion.LookRotation(view.position - eye.position);
        Collect(demon.gameObject);
        if (scare.IsBlack) return new byte[w * h * 3];
        float light = scare.Light * 0.35f;
        // The lamps of Draw stand beside the middle of what is drawn.
        var mood = new Mood { Sky = V(0.012f, 0.013f, 0.018f), Ground = V(0.008f, 0.006f, 0.005f), Back = V(0.003f, 0.003f, 0.0035f), Fixed = true, Lamps = new[] { (scare.LampAt, V(1f, 0.62f, 0.4f) * light), (V(1.2f, 2.6f, -0.6f), V(0.5f, 0.6f, 0.9f) * 0.7f) } };
        return Draw(view.position, view.position + turn * Vector3.forward, 68f, w, h, mood);
    }

    // How wide and high he is while he moves, how far a foot slides that stands, and what a change costs.
    static void Measure()
    {
        foreach ((float danger, float pace, HunterMood mood) in new[] { (0f, 1.6f, HunterMood.Wanders), (0f, 3f, HunterMood.Hunts), (0.5f, 3.8f, HunterMood.Hunts), (0.9f, 4.3f, HunterMood.Hunts), (1f, 1.6f, HunterMood.Wanders), (1f, 5f, HunterMood.Hunts), (1f, 1.6f, HunterMood.Drags) })
        {
            var gait = new DemonGait(demon.Walker, 4);
            Shape(danger, 0.5f * danger);
            demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            float wide = 0f, high = 0f, low = 9f, slid = 0f, stood = 0f;
            int lands = 0;
            gait.Lands += _ => lands++;
            var before = new Vector3[2];
            for (int i = 0; i < 600; i++)
            {
                demon.transform.position += Vector3.forward * (pace / 60f);
                gait.Show(1f / 60f, danger, Vector3.forward * pace, demon.transform.position + V(0f, 1.5f, 6f), mood);
                for (int k = 0; k < 2; k++)
                {
                    Vector3 foot = demon.Walker.Legs[k].End.position;
                    low = MathF.Min(low, foot.y);
                    if (i > 60 && foot.y < 0.1f && before[k].y < 0.1f) { slid += Vector3.ProjectOnPlane(foot - before[k], Vector3.up).magnitude; stood += 1f / 60f; }
                    before[k] = foot;
                }
                if (i % 7 != 0) continue;
                foreach (MeshFilter part in demon.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 point in part.sharedMesh.vertices)
                    {
                        Vector3 at = part.transform.TransformPoint(point) - demon.transform.position;
                        (wide, high) = (MathF.Max(wide, MathF.Abs(at.x) * 2f), MathF.Max(high, at.y));
                    }
            }
            Console.WriteLine($"danger {danger} {mood} {pace} m/s: {wide:0.00} m wide, {high:0.00} m high, lowest ankle {low:0.000}, {lands / 10f:0.0} landings a second, standing foot slides {slid / MathF.Max(stood, 0.01f):0.00} m/s ({stood:0.0} s)");
        }
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 400; i++) foreach (DemonPart part in demon.Parts) part.Show(0.9f, 0.3f + 0.02f * (i % 20));
        Console.WriteLine($"mouth moves: {watch.Elapsed.TotalMilliseconds / 400:0.00} ms a frame (.NET, not Unity)");
        watch.Restart();
        for (int i = 0; i < 400; i++) foreach (DemonPart part in demon.Parts) part.Show(0.85f + 0.005f * (i % 20), 0.3f);
        Console.WriteLine($"danger changes: {watch.Elapsed.TotalMilliseconds / 400:0.00} ms a frame");
    }

    static void Main(string[] args)
    {
        string folder = args[0];
        string[] what = args.Skip(1).ToArray();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        demon = Demon.Build().GetComponent<DemonLook>();
        Console.WriteLine($"built in {watch.Elapsed.TotalSeconds:0.0} s");
        MeshFilter[] all = demon.GetComponentsInChildren<MeshFilter>();
        Console.WriteLine($"{all.Sum(f => f.sharedMesh.triangles.Length / 3)} triangles, {all.Length} parts, {all.Sum(f => f.sharedMesh.points.Length)} points: " + string.Join(", ", all.Where(f => !f.name.EndsWith(" R")).Select(f => $"{f.name} {f.sharedMesh.triangles.Length / 3}")));
        int size = what.Contains("small") ? 300 : 560;
        if (what.Contains("quick"))
            Sheet($"{folder}/quick.png", 3, 640, 640, new[] { Head(1f, 0f, 0f, 0f, 640, Moods["warm"]), Head(1f, 1f, 0f, 0f, 640, Moods["warm"]), Head(1f, 1f, -38f, -0.1f, 640, Moods["warm"]) });
        if (what.Contains("heads"))
            foreach (string mood in new[] { "warm", "night" })
                Sheet($"{folder}/heads {mood}.png", 4, size, size, new[] { (0f, 0f), (0f, -38f), (1f, 0f), (1f, -38f) }.SelectMany(v => new[] { 0f, 0.5f, 0.8f, 1f }.Select(d => Head(d, v.Item1, v.Item2, 0f, size, mood == "warm" ? Moods["warm"] : Night))));
        if (what.Contains("bodies"))
        {
            GameObject friend = People.Build(People.Friends[0]);
            foreach (string mood in new[] { "warm", "night" })
                Sheet($"{folder}/bodies {mood}.png", 4, 560, 640, new[] { 0f, -50f, 180f }.SelectMany(turn => new[] { 0f, 0.5f, 0.8f, 1f }.Select(d => Whole(d, turn, HunterMood.Wanders, 0f, friend, 560, 640, mood == "warm" ? Moods["warm"] : Night))));
        }
        if (what.Contains("measure")) Measure();
        if (what.Contains("walk"))
            Sheet($"{folder}/walk.png", 6, 420, 420, new[] { (0f, 1.6f), (0.5f, 3.8f), (0.9f, 4.3f), (1f, 1.6f), (1f, 5f) }.SelectMany(p => Enumerable.Range(0, 6).Select(i => Whole(p.Item1, -90f, p.Item2 > 2f ? HunterMood.Hunts : HunterMood.Wanders, p.Item2, null, 420, 420, Moods["warm"], 2f + i * 0.09f))));
        if (what.Contains("scare"))
            foreach (float danger in new[] { 0.15f, 1f })
                Sheet($"{folder}/scare from {danger}.png", 4, 640, 360, new[] { 0.1f, 0.3f, 0.8f, 0.9f, 0.96f, 1.2f, 1.6f, 1.72f }.Select(t => Scare(danger, t, 640, 360)));
    }
}
