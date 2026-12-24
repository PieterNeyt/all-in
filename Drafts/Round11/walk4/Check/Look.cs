// How he moves: numbers and sheets. look <folder> <measure|sheets>
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static DemonLook demon;
    const float Frame60 = 1f / 60f;

    class Trial
    {
        public string Name;
        public float Length = 8f, Quick = 540f, Hertz = 15f;
        public Func<float, float> Danger = _ => 1f, Speed = _ => 1f;
        public Func<float, HunterMood> Mood = _ => HunterMood.Hunts;
        public Func<float, float?> Faces = _ => null;
        public Vector3[] Way = { V(0f, 0f, 400f) };
        public bool HasStairs;
        // The second at which he is put there again.
        public float Forgets = -9f;
    }

    static Trial Straight(float danger, float speed, HunterMood mood, float hertz = 15f) => new Trial { Name = $"danger {danger} {mood} {speed} m/s", Danger = _ => danger, Speed = _ => speed, Mood = _ => mood, Hertz = hertz };

    static void Shape(float danger, float open)
    {
        foreach (DemonPart part in demon.Parts) part.Show(danger, open);
        Joints(danger);
    }

    static void Joints(float danger)
    {
        foreach (DemonJoint joint in demon.Joints) joint.Show(danger);
        demon.Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
        demon.Hat.gameObject.SetActive(danger < 0.66f);
    }

    static IEnumerable<(float t, DemonGait gait, Track track)> Run(Trial trial, bool isDrawn, Action<Vector3> lands = null)
    {
        Floor.HasStairs = trial.HasStairs;
        var gait = new DemonGait(demon.Walker, 4);
        if (lands != null) gait.Lands += lands;
        var track = new Track(trial.Hertz);
        track.Way.AddRange(trial.Way);
        demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        for (float t = 0f; t < trial.Length; t += Frame60)
        {
            track.Faces = trial.Faces(t);
            track.Step(Frame60, trial.Speed(t), trial.Quick);
            if (trial.Danger(t) != trial.Danger(t - Frame60)) Shape(trial.Danger(t), 0.3f * trial.Danger(t));
            Joints(trial.Danger(t));
            demon.transform.SetPositionAndRotation(track.Place, Quaternion.Euler(0f, track.Turn, 0f));
            if (t >= trial.Forgets && t - Frame60 < trial.Forgets) gait.Forget();
            HunterMood mood = trial.Mood(t);
            if (mood == HunterMood.Drags) gait.Held = track.Place + Quaternion.Euler(0f, track.Turn, 0f) * V(0.2f, 0.66f, -0.42f);
            gait.Show(Frame60, trial.Danger(t), track.Speed, track.Place + demon.transform.rotation * V(0f, 1.7f, 5f), mood);
            yield return (t, gait, track);
        }
        Floor.HasStairs = false;
    }

    static float Along(Track track, Vector3 p) => Vector3.Dot(p, Quaternion.Euler(0f, track.Turn, 0f) * Vector3.forward);

    static float Bend(Walker.Limb l) => Vector3.Angle(l.Upper.position - l.Lower.position, l.End.position - l.Lower.position);

    static readonly string[] PawNames = { "Shoe L", "Shoe R", "Fingers L", "Fingers R" };

    static void Measure(Trial trial)
    {
        Walker w = demon.Walker;
        MeshFilter[] filters = PawNames.Select(n => demon.GetComponentsInChildren<MeshFilter>().First(f => f.name == n)).ToArray();
        Transform[] paws = PawNames.Select(n => demon.GetComponentsInChildren<Transform>().First(f => f.name == n)).ToArray();
        var before = new Vector3[4][];
        var slips = new List<float>[] { new List<float>(), new List<float>(), new List<float>(), new List<float>() };
        var touched = new bool[4];
        var steps = new List<float>();
        float under = 0f, dist = 0f, hipLow = 9f, hipHigh = 0f;
        float[] knee = { 999f, 0f }, elbow = { 999f, 0f };
        int straight = 0, frames = 0, landings = 0, late = 0;
        float lastL = 0f, lastR = 0f;
        var shares = new List<float>();
        Transform[] bones = { w.Body, w.Head, w.Legs[0].Upper, w.Legs[1].Upper, w.Legs[0].Lower, w.Legs[1].Lower, w.Arms[0].Upper, w.Arms[1].Upper, w.Arms[0].Lower, w.Arms[1].Lower, w.Legs[0].End, w.Legs[1].End, w.Arms[0].End, w.Arms[1].End };
        var turns = new Quaternion[bones.Length];
        var places = new Vector3[bones.Length];
        float most = 0f, far = 0f, shake = 0f, legs = 0f; string mostOf = "", farOf = "", legsOf = "";
        Vector3 root = default, headBefore = default, headSpeed = default;
        float footTurn = 0f;
        var yaw = new float[2];
        var landed = new List<Vector3>();
        var recent = new float[4];
        Array.Fill(recent, -9f);
        int up2 = 0, both = 0, airs = 0, longest = 0;
        float alongL = 0f, alongR = 0f, stance = 0f, stances = 0f, ag = 0f, aa = 0f, gg = 0f, gap = 0f;
        Floor.Asked = 0;
        foreach ((float t, DemonGait gait, Track track) in Run(trial, false, p => { landings++; landed.Add(p); }))
        {
            bool isIn = t > 0.6f;
            if (isIn) { frames++; dist += Vector3.ProjectOnPlane(track.Place - root, Vector3.up).magnitude; }
            for (int k = 0; k < 4; k++)
            {
                Transform paw = paws[k];
                Vector3 at = paw.position;
                Quaternion turn = paw.rotation;
                Vector3[] points = filters[k].sharedMesh.points;
                var now = new Vector3[points.Length];
                float slip = 9f;
                bool isOn = false;
                for (int i = 0; i < now.Length; i++)
                {
                    now[i] = at + turn * points[i];
                    float up = now[i].y - Floor.At(now[i].z);
                    if (isIn && !trial.HasStairs) under = MathF.Max(under, -up);
                    if (MathF.Abs(up) > 0.012f) continue;
                    isOn = true;
                    if (before[k] != null && MathF.Abs(before[k][i].y - Floor.At(before[k][i].z)) <= 0.012f) slip = MathF.Min(slip, Vector3.ProjectOnPlane(now[i] - before[k][i], Vector3.up).magnitude);
                }
                if (isIn && isOn)
                {
                    if (!touched[k]) { slips[k].Add(0f); recent[k] = t; }
                    if (slip < 9f && slips[k].Count > 0) slips[k][^1] += slip * 100f;
                    if (k < 2 && touched[k]) { float y = paw.eulerAngles.y; footTurn = MathF.Max(footTurn, MathF.Abs((y - yaw[k] + 540f) % 360f - 180f)); }
                }
                if (k < 2) yaw[k] = paw.eulerAngles.y;
                touched[k] = isOn && (isIn || touched[k]);
                before[k] = now;
            }
            // Both feet off the floor, and both of them going forward.
            if (isIn)
            {
                bool isUp = !touched[0] && !touched[1];
                float l = Along(track, paws[0].position), rr = Along(track, paws[1].position);
                airs = isUp ? airs + 1 : 0;
                longest = Math.Max(longest, airs);
                if (isUp) up2++;
                if (isUp && l - alongL > 0.004f && rr - alongR > 0.004f) both++;
                float a = Along(track, paws[2].position) - Along(track, paws[3].position), g = l - rr;
                (ag, aa, gg) = (ag + a * g, aa + a * a, gg + g * g);
                (alongL, alongR) = (l, rr);
                if (trial.Mood(t) == HunterMood.Drags) gap = MathF.Max(gap, (w.Arms[1].End.position - gait.Held).magnitude);
            }
            // Every sound within two frames of a paw that comes down.
            if (isIn) late += landed.Count(p => !recent.Any(r => t - r < 0.035f));
            foreach (Vector3 p in landed)
            {
                int k = Enumerable.Range(0, 4).OrderBy(j => (paws[j].position - p).magnitude).First();
                if (k == 0 && lastL > 0f && lastR > lastL) shares.Add((lastR - lastL) / (t - lastL));
                if (k == 0) lastL = t;
                if (k == 1) lastR = t;
            }
            landed.Clear();
            for (int i = 0; i < bones.Length; i++)
            {
                Vector3 place = bones[i].position - track.Place;
                if (isIn)
                {
                    float a = Quaternion.Angle(turns[i], bones[i].rotation), d = (place - places[i]).magnitude * 100f;
                    if (i < 10 && a > most) (most, mostOf) = (a, $"{bones[i].name}@{t:0.00}");
                    if (i > 1 && i < 6 && a > legs) (legs, legsOf) = (a, $"{bones[i].name}@{t:0.00}");
                    if (d > far) (far, farOf) = (d, bones[i].name);
                }
                (turns[i], places[i]) = (bones[i].rotation, place);
            }
            Vector3 speed = (w.Head.position - headBefore) / Frame60;
            if (isIn) shake += (speed - headSpeed).sqrMagnitude;
            (headBefore, headSpeed, root) = (w.Head.position, speed, track.Place);
            if (!isIn) continue;
            for (int i = 0; i < 2; i++)
            {
                float k = Bend(w.Legs[i]), e = Bend(w.Arms[i]);
                (knee[0], knee[1], elbow[0], elbow[1]) = (MathF.Min(knee[0], k), MathF.Max(knee[1], k), MathF.Min(elbow[0], e), MathF.Max(elbow[1], e));
                if (k > 174f) straight++;
            }
            if (Math.Min(t - recent[0], t - recent[1]) < 0.6f && !(touched[0] && touched[1])) for (int i = 0; i < 2; i++) if (touched[i] && MathF.Abs(Along(track, w.Legs[i].End.position) - Along(track, w.Body.position)) < 0.06f) (stance, stances) = (stance + Bend(w.Legs[i]), stances + 1);
            hipLow = MathF.Min(hipLow, w.Body.position.y - track.Place.y);
            hipHigh = MathF.Max(hipHigh, w.Body.position.y - track.Place.y);
        }
        float[] feet = slips[0].Concat(slips[1]).ToArray(), hands = slips[2].Concat(slips[3]).ToArray();
        string Of(float[] s) => s.Length == 0 ? "   -      " : $"{s.Average(),4:0.0}/{s.Max(),5:0.0}";
        Console.WriteLine($"{trial.Name,-34} {(slips[0].Count + slips[1].Count) / MathF.Max(dist, 0.1f),5:0.00} {Of(feet)} {Of(hands)} {footTurn,5:0} {under * 100f,5:0.0} {knee[0],4:0}-{knee[1],3:0} {100f * straight / frames / 2f,3:0}% {elbow[0],4:0}-{elbow[1],3:0} {hipLow,5:0.00}-{hipHigh:0.00} {most,5:0} {mostOf,-13} {far,5:0} {farOf,-13} {MathF.Sqrt(shake / frames),5:0.00} {landings,3} {late,3} {(float)Floor.Asked / frames,5:0.0} {(shares.Count > 0 ? shares.Average() : 0f),5:0.00} {(shares.Count > 0 ? shares.Min() : 0f):0.00}-{(shares.Count > 0 ? shares.Max() : 0f):0.00} legs {legs:0} {legsOf} | both up {100f * up2 / frames:0.0}% longest {longest / 0.06f:0} ms, both forward {100f * both / frames:0.0}%, arms with legs {ag / MathF.Sqrt(aa * gg + 1e-9f):0.00} grip {gap * 100f:0} bob {(hipHigh - hipLow) * 100f:0} stance knee {stance / stances:0}");
    }

    static readonly HunterMood Wan = HunterMood.Wanders, Hun = HunterMood.Hunts;

    static Trial[] Trials()
    {
        var all = new List<Trial>();
        foreach (float hertz in new[] { 0f, 20f, 10f })
        {
            all.Add(new Trial { Name = $"-- positions {(hertz == 0f ? "every frame" : hertz + " a second")}" });
            all.AddRange(new[] { Straight(0f, 1.6f, Wan, hertz), Straight(0f, 3f, Hun, hertz), Straight(0.3f, 3.5f, Hun, hertz), Straight(0.5f, 1.6f, Wan, hertz), Straight(0.5f, 3.8f, Hun, hertz), Straight(0.8f, 1.6f, Wan, hertz), Straight(0.8f, 4.3f, Hun, hertz), Straight(1f, 2.6f, Wan, hertz), Straight(1f, 5f, Hun, hertz), Straight(1f, 6.6f, Hun, hertz), Straight(1f, 1.5f, HunterMood.Drags, hertz) });
        }
        all.Add(new Trial { Name = "-- other" });
        foreach ((float danger, float speed) in new[] { (0f, 3f), (0.7f, 4.1f), (1f, 6.6f) })
        {
            all.Add(new Trial { Name = $"start and stop {danger}", Danger = _ => danger, Speed = t => t % 3f < 1.6f ? speed : 0f, Mood = t => t % 3f < 1.6f ? Hun : HunterMood.Listens, Length = 9f });
            all.Add(new Trial { Name = $"turn on the spot {danger} at 300", Quick = 300f, Danger = _ => danger, Speed = _ => 0f, Mood = _ => Wan, Faces = t => t % 3f < 1.5f ? 0f : 170f, Length = 9f });
            all.Add(new Trial { Name = $"slow turn {danger} at 70", Quick = 70f, Danger = _ => danger, Speed = _ => 0f, Mood = _ => HunterMood.Listens, Faces = t => t % 3f < 1.5f ? 0f : 70f, Length = 9f });
            all.Add(new Trial { Name = $"corners {danger}", Danger = _ => danger, Speed = _ => speed, Way = Corners, Length = 6f });
            all.Add(new Trial { Name = $"door {danger}", Danger = _ => danger, Speed = t => t < 1.5f || t > 2.4f ? speed : 0f, Length = 4f });
            all.Add(new Trial { Name = $"stairs {danger}", HasStairs = true, Danger = _ => danger, Speed = _ => speed * 0.8f, Length = 14f / speed });
        }
        all.Add(new Trial { Name = "level 0 to 1 walking", Danger = t => Mathf.Clamp01((t - 1f) * 0.6f), Speed = _ => 1.8f, Mood = _ => Wan, Length = 5f });
        all.Add(new Trial { Name = "level 0.8 to 1 hunting", Danger = t => Mathf.Clamp(0.8f + (t - 1f) * 0.6f, 0.8f, 1f), Speed = t => t < 1.3f ? 4.3f : 6.6f, Length = 5f });
        all.Add(new Trial { Name = "hunt, lose, hunt on fours", Speed = t => t % 2f < 1f ? 6.6f : 2.6f, Mood = t => t % 2f < 1f ? Hun : Wan, Length = 6f });
        all.Add(new Trial { Name = "put there on fours", Speed = _ => 6.6f, Length = 3f, Forgets = 1.5f });
        return all.ToArray();
    }

    static readonly Vector3[] Corners = { V(0f, 0f, 5f), V(5f, 0f, 5f), V(5f, 0f, 10f), V(9f, 0f, 13f), V(5f, 0f, 16f), V(5f, 0f, 300f) };

    // Planks of half a metre: with those you see whether a foot stays where it is.
    static GameObject Ground()
    {
        var s = new Sculpt();
        Paint light = Paint.Of("#5a5046", 0.05f), dark = Paint.Of("#2c2620", 0.05f);
        for (int z = -8; z < 60; z++) s.Box(z % 2 == 0 ? light : dark, V(0f, -0.03f, z * 0.5f + 0.25f), V(0.8f, 0.03f, 0.249f), 0.002f);
        var g = new GameObject("ground");
        g.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("ground");
        return g;
    }

    static void Collect(params GameObject[] all) { corners = new List<Corner>(); foreach (GameObject g in all) Gather(g.transform, true); }

    static Mood Even(Vector3 at) => new Mood { Fixed = true, Sky = V(0.3f, 0.3f, 0.32f), Ground = V(0.16f, 0.15f, 0.14f), Back = V(0.1f, 0.1f, 0.11f), Bare = true, Lamps = new[] { (at + V(3.4f, 2.2f, 1.5f), V(1f, 0.95f, 0.9f) * 60f), (at + V(-2f, 2.5f, 2f), V(0.6f, 0.7f, 1f) * 12f) } };

    // Pictures of one trial, so many frames after each other, from the side that walks along or from before him.
    static void Film(string file, Trial trial, float from, int every, int many, int columns, bool isFront = false, int w = 330, int h = 330)
    {
        GameObject ground = Ground();
        Shape(trial.Danger(from), 0.3f * trial.Danger(from));
        var pictures = new List<byte[]>();
        int frame = 0;
        foreach ((float t, DemonGait _, Track track) in Run(trial, true))
        {
            if (t < from || frame++ % every != 0) continue;
            if (pictures.Count == many) break;
            Collect(demon.gameObject, ground);
            Vector3 middle = track.Place + V(0f, 1f, 0.2f);
            pictures.Add(Draw(middle + (isFront ? V(0.8f, 0.5f, 5f) : V(6f, 0.35f, 0f)), middle, isFront ? 34f : 31f, w, h, Even(middle)));
        }
        Sheet(file, columns, w, h, pictures);
    }

    static void Main(string[] args)
    {
        string folder = args[0];
        demon = Demon.Build().GetComponent<DemonLook>();
        if (args.Contains("beat"))
            foreach (Trial trial in Trials().Where(q => q.Hertz == 10f))
            {
                float now = 0f;
                var beats = new List<string>();
                Shape(trial.Danger(0f), 0f);
                foreach ((float t, DemonGait _, Track _) in Run(trial, false, p =>
                {
                    Transform[] ends = { demon.Walker.Legs[0].End, demon.Walker.Legs[1].End, demon.Walker.Arms[0].End, demon.Walker.Arms[1].End };
                    beats.Add($"{"LRlr"[Enumerable.Range(0, 4).OrderBy(j => (ends[j].position - p).magnitude).First()]}{now:0.00}");
                })) now = t;
                Console.WriteLine(trial.Name + ": " + string.Join(" ", beats));
            }
        if (args.Contains("size"))
            foreach (float d in new[] { 0f, 0.5f, 0.8f, 1f })
            {
                Shape(d, 0f);
                foreach (string n in new[] { "Shoe L", "Fingers L" })
                {
                    Vector3[] p = demon.GetComponentsInChildren<MeshFilter>().First(f => f.name == n).sharedMesh.points;
                    foreach (float a in n == "Shoe L" ? new[] { 0f, 5f, 10f, 15f, 20f, 30f, 40f, 50f, 60f } : new[] { -90f, -82f, -75f, -68f, -60f, -50f, -40f })
                    {
                        Vector3 v = p.OrderBy(q => (Quaternion.Euler(a, 0f, 0f) * q).y).First(), at = Quaternion.Euler(a, 0f, 0f) * v;
                        Console.WriteLine($"{d} {n} at {a}: lowest {at.y:0.000}, {at.z:0.000} ahead, point y {v.y:0.000} z {v.z:0.000}");
                    }
                }
            }
        if (args.Contains("stairs")) foreach (Trial trial in Trials().Where(q => q.HasStairs).Concat(new[] { (0f, 1.6f), (0.4f, 1.6f), (0.4f, 3f), (0.6f, 3.2f), (0.7f, 1.6f), (0.7f, 2.4f), (0.8f, 3.4f), (1f, 1.6f), (1f, 2.1f) }.Select(p => new Trial { Name = $"stairs {p.Item1} at {p.Item2}", HasStairs = true, Danger = _ => p.Item1, Mood = _ => Wan, Speed = _ => p.Item2, Length = 14f / p.Item2 }))) { Shape(trial.Danger(0f), 0f); Measure(trial); }
        if (args.Contains("measure"))
        {
            Console.WriteLine("trial                           steps/m  feet slip  hand slip  twist under knee straight elbow  hips        deg/frame       cm/frame (of the body)  head  lands late rays  left to right");
            foreach (Trial trial in Trials().Where(q => !args.Contains("fast") || !q.Name.Contains("m/s") || q.Hertz == 10f)) if (trial.Name.StartsWith("--")) Console.WriteLine(trial.Name); else { Shape(trial.Danger(0f), 0f); Measure(trial); }
        }
        if (args.Contains("steps"))
        {
            Shape(0.7f, 0f);
            foreach ((float t, DemonGait _, Track track) in Run(new Trial { HasStairs = true, Danger = _ => 0.7f, Speed = _ => 3.28f, Length = 1.25f }, false))
                if (t > 0.98f) Console.WriteLine($"{t:0.000} place {track.Place.y:0.00} {track.Place.z:0.00} hips {demon.Walker.Body.position.y:0.00} feet {string.Join(" ", new[] { 0, 1 }.Select(i => { Vector3 p = demon.Walker.Legs[i].End.position; return $"y {p.y:0.00} z {p.z:0.00}"; }))} speed {track.Speed.y:0.0} {track.Speed.z:0.0}");
        }
#if TURN
        if (args.Contains("handover")) Handover();
#endif
        if (args.Contains("paces"))
            foreach (float d in new[] { 0f, 0.4f, 0.8f, 1f })
                foreach (Trial trial in new[] {
                    Straight(d, 1.6f, Wan), Straight(d, 2.4f, HunterMood.Searches), Straight(d, d < 1f ? 3f + d * 1.6f : 2.6f, d < 1f ? Hun : Wan), new Trial { Name = $"fast curves {d} at {(d < 1f ? 3f + d * 1.6f : 2.6f)}", Danger = _ => d, Mood = _ => d < 1f ? Hun : Wan, Speed = _ => d < 1f ? 3f + d * 1.6f : 2.6f, Way = Corners, Length = 6f }, new Trial { Name = $"fast starts, stops {d}", Danger = _ => d, Mood = _ => d < 1f ? Hun : Wan, Speed = t => t % 2f < 1.2f ? d < 1f ? 3f + d * 1.6f : 2.6f : 0f, Length = 12f }, Straight(d, 1.2f, HunterMood.Drags),
                    new Trial { Name = $"starts, stops {d} at 1.6", Danger = _ => d, Mood = _ => Wan, Speed = t => t % 2f < 1.2f ? 1.6f : 0f, Length = 12f },
                    new Trial { Name = $"spot {d} at 300", Quick = 300f, Danger = _ => d, Speed = _ => 0f, Mood = _ => Wan, Faces = t => t % 3f < 1.5f ? 0f : 170f, Length = 9f },
                    new Trial { Name = $"curves {d} at 1.6", Danger = _ => d, Mood = _ => Wan, Speed = _ => 1.6f, Way = Corners, Length = 10f } })
                { Shape(d, 0f); Measure(trial); }
        if (args.Contains("cost"))
        {
            double least = 1e9;
            for (int n = 0; n < 40; n++)
            {
                var gait = new DemonGait(demon.Walker, 4);
                Joints(1f);
                demon.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 3000; i++)
                {
                    demon.transform.position = V(0f, 0f, i * 0.11f);
                    gait.Show(Frame60, 1f, V(0f, 0f, 6.6f), V(0f, 1.7f, i * 0.11f + 5f), HunterMood.Hunts);
                }
                least = Math.Min(least, watch.Elapsed.TotalMilliseconds / 3.0);
            }
            Console.WriteLine($"{least:0.00} us a frame on fours at best of 40 (.NET, not Unity)");
        }
        foreach ((string name, Trial trial, float from, int every) in new[] {
            ("0 walks 1.6", Straight(0f, 1.6f, Wan), 2f, 4), ("0 drags 1.2", Straight(0f, 1.2f, HunterMood.Drags), 2f, 5), ("04 walks 1.6", Straight(0.4f, 1.6f, Wan), 2f, 4), ("0 hunts 3.0", Straight(0f, 3f, Hun), 2f, 5), ("05 hunts 3.8", Straight(0.5f, 3.8f, Hun), 2f, 5), ("08 walks 1.6", Straight(0.8f, 1.6f, Wan), 2f, 8), ("08 hunts 4.3", Straight(0.8f, 4.3f, Hun), 2f, 5),
            ("1 walks 2.6", Straight(1f, 2.6f, Wan), 2f, 6), ("1 hunts 6.6", Straight(1f, 6.6f, Hun), 2f, 3), ("drops on fours", new Trial { Danger = t => Mathf.Clamp(0.8f + (t - 1f) * 0.6f, 0.8f, 1f), Speed = t => t < 1.3f ? 4.3f : 6.6f }, 1.15f, 3), ("starts 0 at 1.6", Straight(0f, 1.6f, Wan), 0f, 6), ("stands 05", Straight(0.5f, 0f, HunterMood.Listens), 1f, 30), ("stands 1", Straight(1f, 0f, HunterMood.Listens), 1f, 30), ("drags", Straight(1f, 1.5f, HunterMood.Drags), 2f, 7), ("put on fours", new Trial { Speed = _ => 6.6f, Forgets = 1.5f }, 1.42f, 2), ("stops on fours", new Trial { Speed = t => t < 1.6f ? 6.6f : 0f, Mood = t => t < 1.6f ? Hun : HunterMood.Listens }, 1.55f, 3) })
        {
            if (args.Contains("sheets") || args.Contains(name)) Film($"{folder}/{name}.png", trial, from, every, 14, 7);
            if (args.Contains("front")) Film($"{folder}/{name} front.png", trial, from, every, 14, 7, true);
        }
    }
}
