// How a friend looks on the screen of the others. Main <folder> <loot walk look hide bed ...>
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    const float Tick = 1f / 60f;
    static readonly string[] Names = { "2 The big one", "1 The IT nerd", "3 The tiny tourist", "4 The gym bro" };
    static GameObject[] people;
    static Dictionary<string, GameObject> things;
    static readonly GameObject far = new GameObject("view");

    // One friend, with the steps of the game in their order.
    class Friend
    {
        public Player Who; public OwnBody Own; public Gait Gait; public Walker Walker; public Face Face; public GameObject Thing;
        public Good Held; public Embrace Embrace = new Embrace(); public LootThing Loot; public bool IsWorn, IsHidden, Works, IsMine; public int Body; readonly GameObject eyes = new GameObject("eyes"); public float Talk;

        public Friend(int body)
        {
            Who = new GameObject("player").AddComponent<Player>();
            Who.Who = (Speaker)(Body = body);
            Who.Eye = new GameObject("Eye").transform;
            Who.Eye.SetParent(Who.transform, false);
            GameObject model = UnityEngine.Object.Instantiate(people.First(p => p.name == Names[body])), root = new GameObject("Own body");
            foreach (Transform fist in model.GetComponentsInChildren<Transform>().Where(t => t.name == "Fist").ToArray()) fist.gameObject.SetActive(false);
            root.transform.SetParent(Who.transform, false);
            model.transform.SetParent(root.transform, false);
            Walker = model.AddComponent<Walker>();
            Walker.Find((Speaker)body, Walker.Hold.Side);
            Gait = root.AddComponent<Gait>();
            (Gait.Walker, Gait.Seed, Gait.Face) = (Walker, 7, Face = model.AddComponent<Face>());
            Face.Find();
            Own = root.AddComponent<OwnBody>();
            (Own.Player, Own.Gait, Own.View) = (Who, Gait, eyes.AddComponent<Camera>());
            typeof(OwnBody).GetField("head", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(Own, new Renderer[0]);
            eyes.transform.position = V(50f, 0f, 0f);
        }

        public void Take(Good what)
        {
            Held = what;
            if (what == Good.None) return;
            Thing = UnityEngine.Object.Instantiate(things[Goods.Of(what).Name]);
            Loot = Thing.AddComponent<LootThing>();
            Loot.Bounds = BoundsOf(Thing);
            Embrace.Begin(Who);
        }

        public bool IsLarge => Held != Good.None && Goods.Of(Held).Size == Size.Large;

        public void Step(BodyState now)
        {
            Time.time += Tick;
            Who.Show(now, Tick);
            if (IsMine) eyes.transform.position = Who.Eye.position;
            Way.Before(this);
            bool isLaden = IsLarge, isIn = Way.IsInHand(this);
            Gait.Load = Mathf.MoveTowards(Gait.Load, isLaden || Way.IsFixed && Works ? 1f : 0f, Tick * 2f);
            Gait.CaseHigh = isIn && Held == Good.Suitcase ? Embrace.HandleHigh : 0f;
            (Gait.IsHolding, Gait.IsShut) = (isLaden || isIn && Grips.IsInHand(Held), isIn && Grips.IsClosed(Held));
            Own.Follow(Tick);
            Gait.Show(Tick);
            if (Talk > 0f) { Face.Mouth.Show(Talk, 0f); Face.Skin.Show(Talk, 0f); }
            if (Held != Good.None)
            {
                Thing.SetActive(isIn || IsWorn);
                if (!isIn) { }
                else if (isLaden) Embrace.Hold(Who, Walker, Loot, Held, IsMine, Tick);
                else if (Held == Good.Suitcase) Gait.Carry(Thing.transform);
                else Way.Carry(this, Quaternion.Euler(-now.Up, now.Turn, 0f), Held == Good.Broom ? Quaternion.Euler(BroomRules.Pitch(1f), 0f, 0f) : Quaternion.identity);
            }
            Way.After(this);
        }

        public void Drop() { if (Thing != null) Thing.SetActive(false); }
        public GameObject[] All => Thing != null ? new[] { Who.gameObject, Thing } : new[] { Who.gameObject };
    }

    static BodyState Still(float up = 0f, float crouched = 0f, float turn = 0f) => new BodyState { Up = up, Crouched = crouched, Turn = turn };

    static byte[] Shot(Vector3 from, Vector3 to, float view, int w, int h, Mood mood, params GameObject[] all)
    {
        corners = new List<Corner>();
        foreach (GameObject g in all) Gather(g.transform, false);
        return Draw(from, to, view, w, h, mood);
    }

    static Mood Even(Vector3 at) => new Mood { Sky = Moods["even"].Sky, Ground = Moods["even"].Ground, Back = Moods["even"].Back, Lamps = new[] { (at + V(1f, 2.6f, 1.6f), V(1f, 0.95f, 0.85f) * 6f) } };

    // From the eye of a friend who stands before him, a little aside.
    static byte[] Eye(Friend f, float turn, int w, int h, float away = 2.1f, float view = 50f, params GameObject[] more)
    {
        Vector3 at = f.Who.transform.position;
        return Shot(at + Quaternion.Euler(0f, turn, 0f) * V(0f, 1.5f, away), at + V(0f, 0.86f, 0f), view, w, h, Even(at), f.All.Concat(more).ToArray());
    }

    static byte[] Carries(int body, Good what, float up, float turn, float crouched = 0f)
    {
        var f = new Friend(body);
        f.Take(what);
        for (int i = 0; i < 100; i++) f.Step(Still(up, crouched));
        return Eye(f, turn, 240, 300);
    }

    // From close by: what he holds and his hand.
    static byte[] Near(int body, Good what, float up, float turn, float crouched = 0f, bool isMine = false)
    {
        var f = new Friend(body) { IsMine = isMine };
        f.Take(what);
        for (int i = 0; i < 100; i++) f.Step(Still(up, crouched));
        Vector3 at = f.IsLarge ? f.Walker.Arms[1].End.position : (f.Walker.Arms[1].End.position + f.Thing.GetComponentsInChildren<Renderer>()[0].bounds.center) / 2f;
        if (isMine) f.Walker.Head.gameObject.SetActive(false);
        return isMine ? Shot(f.Who.Eye.position, f.Who.Eye.position + f.Who.Eye.forward, 68f, 480, 270, Even(f.Who.Eye.position), f.All) : Shot(at + Quaternion.Euler(0f, turn, 0f) * V(0f, 0.25f, 1.1f), at, 46f, 400, 400, Even(at), f.All);
    }

    // Pace is the way he goes; the floor rises by slope.
    static byte[] Walks(int body, Good what, float pace, float slope, float crouched, int ticks, float turn, bool inAir = false)
    {
        var f = new Friend(body);
        f.Take(what);
        const float rise = 0.225f, going = 0.396f;
        float steep = slope * rise / going;
        Physics.Floor = p => (p.z * steep, slope == 0f ? Vector3.up : V(0f, going, -slope * rise).normalized);
        BodyState now = Still(0f, crouched);
        for (int i = 0; i < ticks; i++)
        {
            now.Place += Vector3.forward * (pace * Tick);
            now.Place.y = now.Place.z * steep + (inAir && i > ticks - 16 ? 0.62f * MathF.Sin((i - ticks + 16) / 16f * MathF.PI / 2f) : 0f);
            now.InAir = inAir && i > ticks - 14;
            f.Step(now);
        }
        GameObject floor = slope == 0f ? null : Steps(now.Place.z, slope);
        byte[] seen = floor == null ? Eye(f, turn, 300, 380) : Eye(f, turn, 300, 380, 2.1f, 50f, floor);
        Physics.Floor = _ => (0f, Vector3.up);
        return seen;
    }

    // How deep a shoe goes into the steps, and a hand into the floor.
    static void Measure()
    {
        foreach (int body in new[] { 0, 1, 2, 3 })
        {
            foreach (float slope in new[] { 1f, -1f, 0f })
            {
                var f = new Friend(body);
                const float rise = 0.225f, going = 0.396f;
                float steep = slope * rise / going, foot = 0f, hand = 9f, toe = 0f;
                int bad = 0, all = 0;
                float High(Vector3 p) => slope == 0f ? 0f : slope > 0f ? (MathF.Floor(p.z / going) + 1f) * rise : -MathF.Floor(p.z / going) * rise;
                Physics.Floor = p => (p.z * steep, slope == 0f ? Vector3.up : V(0f, going, -slope * rise).normalized);
                BodyState now = Still(0f, slope == 0f ? 1f : 0f);
                for (int i = 0; i < 400; i++)
                {
                    now.Place += Vector3.forward * ((slope == 0f ? 1.1f : 2f) * Tick);
                    now.Place.y = now.Place.z * steep;
                    f.Step(now);
                    if (i < 100) continue;
                    float deepest = 0f;
                    foreach (Walker.Limb leg in f.Walker.Legs) foreach (Vector3 p in leg.End.GetComponent<MeshFilter>().sharedMesh.points.Where((_, k) => k % 7 == 0)) { Vector3 at = leg.End.TransformPoint(p); deepest = MathF.Max(deepest, High(at) - at.y); }
                    foreach (Walker.Limb arm in f.Walker.Arms) foreach (Vector3 p in arm.End.GetComponent<MeshFilter>().sharedMesh.points.Where((_, k) => k % 7 == 0)) hand = MathF.Min(hand, arm.End.TransformPoint(p).y - now.Place.y);
                    (foot, all) = (MathF.Max(foot, deepest), all + 1);
                    if (deepest > 0.04f) bad++;
                }
                Console.WriteLine($"{Names[body]} {(slope > 0f ? "up" : slope < 0f ? "down" : "crouched")}: a shoe at most {foot:0.00} m in the floor, more than 4 cm in {100 * bad / all}% of the time; lowest hand {hand:0.00} m above it");
            }
        }
        Physics.Floor = _ => (0f, Vector3.up);
    }

    static GameObject Steps(float middle, float slope)
    {
        var s = new Sculpt();
        int at = (int)MathF.Round(middle / 0.396f);
        for (int k = at - 4; k < at + 5; k++) { float top = slope > 0f ? (k + 1) * 0.225f : -k * 0.225f; s.Box(Paint.Of("#6b6256", 0.1f), V(0f, top - 0.3f, (k + 0.5f) * 0.396f), V(0.7f, 0.3f, 0.198f), 0.005f, null, 1); }
        return Model(s);
    }

    static GameObject Model(Sculpt s) { var g = new GameObject("set"); g.AddComponent<MeshFilter>().sharedMesh = s.ToMesh("set"); return g; }

    static byte[] Face4(int body, float up, float talk, bool worn, float turn, float side = 0f)
    {
        var f = new Friend(body) { Talk = talk };
        if (worn) f.Take(Good.Goggles);
        f.IsWorn = worn;
        for (int i = 0; i < 100; i++) f.Step(Still(up, 0f, i < 30 ? 0f : side));
        Vector3 head = f.Walker.Head.position + V(0f, 0.16f, 0f);
        return Shot(head + Quaternion.Euler(0f, turn, 0f) * V(0f, 0.05f, 1.1f), head, 34f, 300, 300, Even(V(0f, 0f, 0f)), f.All);
    }

    // The cupboard without its left side and leaf: a line of wood where the leaf is.
    static byte[] InCupboard(int body, Good what, float turn)
    {
        var f = new Friend(body) { IsHidden = true };
        f.Take(what);
        Vector3 spot = V(0f, 0.06f, 0.38f);
        BodyState now = Still();
        now.Place = V(0f, 0.06f, 0.72f);
        Physics.Floor = _ => (0.06f, Vector3.up);
        for (int i = 0; i < 100; i++) f.Step(now);
        Way.Cupboard(f, spot);
        Physics.Floor = _ => (0f, Vector3.up);
        var s = new Sculpt();
        Paint wood = Paint.Of("#4b3a2c", 0.1f);
        s.Box(wood, V(0f, 0.03f, 0.4f), V(0.49f, 0.03f, 0.4f), 0.005f, null, 1);
        s.Box(wood, V(0f, 1.1f, 0.02f), V(0.49f, 1.05f, 0.02f), 0.005f, null, 1);
        s.Box(wood, V(0f, 2.13f, 0.4f), V(0.49f, 0.03f, 0.4f), 0.005f, null, 1);
        s.Box(wood, V(turn > 0f ? -0.47f : 0.47f, 1.1f, 0.4f), V(0.02f, 1.05f, 0.4f), 0.005f, null, 1);
        // The leaf: closed when looked at from the front.
        bool isFront = MathF.Abs(turn) < 50f;
        s.Box(wood, isFront ? V(0f, 1.09f, 0.78f) : V(turn > 0f ? -0.35f : 0.35f, 1.09f, 0.78f), V(isFront ? 0.45f : 0.1f, 1.03f, 0.02f), 0.005f, null, 1);
        s.Box(wood, V(0f, 1.95f, 0.78f), V(0.45f, 0.02f, 0.02f), 0.005f, null, 1);
        s.Box(wood, V(0f, 0.09f, 0.78f), V(0.45f, 0.02f, 0.02f), 0.005f, null, 1);
        return Shot(V(0f, 1.3f, 0.5f) + Quaternion.Euler(0f, turn, 0f) * V(0f, 0.1f, 3f), V(0f, 1.05f, 0.45f), 46f, 300, 380, Even(V(0f, 0f, 0.6f)), f.All.Append(Model(s)).ToArray());
    }

    static byte[] BelowBench(Good what)
    {
        var f = new Friend(0) { IsHidden = true };
        f.Take(what);
        for (int i = 0; i < 100; i++) f.Step(Still(8f));
        Way.Low(f, V(0f, 0f, 0f));
        var s = new Sculpt();
        Paint stone = Paint.Of("#6b6256", 0.1f);
        s.Box(stone, V(0f, 0.46f, 0f), V(0.7f, 0.04f, 0.25f), 0.005f, null, 1);
        foreach (float side in new[] { -1f, 1f }) s.Box(stone, V(side * 0.63f, 0.21f, 0f), V(0.07f, 0.21f, 0.25f), 0.005f, null, 1);
        return Shot(V(0.5f, 1.1f, 2.4f), V(0f, 0.3f, 0f), 46f, 480, 380, Even(V(0f, 0f, 0.6f)), f.All.Append(Model(s)).ToArray());
    }

    static readonly float[] Halves = { 0.44f, 0.23f, 0.26f, 0.44f };
    static readonly float[][] Ats = { new[] { -0.1f, 0.12f, 0.4f, 0.66f }, new[] { -0.1f, 0.12f, 0.42f, 0.78f }, new[] { -0.1f, 0.08f, 0.3f, 0.52f }, new[] { -0.1f, 0.12f, 0.42f, 0.78f } }, Highs = { new[] { 0.43f, 0.46f, 0.27f, 0.19f }, new[] { 0.28f, 0.29f, 0.25f, 0.16f }, new[] { 0.27f, 0.37f, 0.24f, 0.18f }, new[] { 0.33f, 0.27f, 0.29f, 0.14f } };

    // The head at 0, the feet along z, on a mattress of 0.87 high.
    static byte[] Bed(int body, float up, float side, float wriggles, float crouched, float at, bool isTop, bool isUntied = false)
    {
        const float mattress = 0.87f;
        var f = new Friend(body);
        BodyState now = Still(up, crouched, side);
        now.Place = V(0f, mattress, 0f);
        now.Wish = V(wriggles, 0f, 0f);
        Physics.Floor = _ => (0f, Vector3.up);
        Transform head = new GameObject("head").transform;
        head.position = now.Place;
        for (float t = 0f; t < 1.5f + at; t += Tick) { f.Who.Seated = 0.3f; f.Step(now); Way.Tied(f, head); }
        Self($"bed {Names[body]} wriggles {wriggles} (mattress {mattress})", f.Walker);
        var s = new Sculpt();
        s.Box(Paint.Of("#7d7668", 0.05f), V(0f, mattress - 0.1f, 0.9f), V(0.7f, 0.1f, 1.1f), 0.03f, null, 1);
        s.Box(Paint.Of("#9a927f", 0.05f), V(0f, mattress + 0.03f, -0.12f), V(0.36f, 0.05f, 0.2f), 0.04f, null, 1);
#if FIX1
        GameObject ropes = Model(BedRopes.Of(body, Paint.Of("#8a7a5a", 0.05f), Paint.Of("#a0906c", 0.02f)));
        ropes.transform.position = V(0f, mattress, 0.45f);
#else
        for (int i = 0; i < 4; i++) s.Tube(Paint.Of("#8a7a5a", 0.05f), 0.013f, 5, Enumerable.Range(0, 11).Select(k => { float a = k / 10f * MathF.PI; return V(-Halves[body] * MathF.Cos(a), mattress + (Highs[body][i] + 0.02f) * MathF.Pow(MathF.Max(0f, MathF.Sin(a)), 0.7f) - 0.02f, 0.45f + Ats[body][i]); }).ToArray());
        GameObject ropes = new GameObject("none");
#endif
        var all = f.All.Append(Model(s)).Append(ropes).ToList();
        if (isUntied)
        {
            var g = new Friend(body == 1 ? 2 : 1) { Works = true };
            Vector3 stands = V(-1.0f, 0f, 0.55f), way = V(0f, mattress + 0.3f, 0.6f) - V(stands.x, g.Who.EyeHeight, stands.z);
            BodyState there = Still(MathF.Atan2(way.y, V(way.x, 0f, way.z).magnitude) * Mathf.Rad2Deg, 0f, MathF.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            there.Place = stands;
            for (float t = 0f; t < 1.5f + at; t += Tick) g.Step(there);
            all.AddRange(g.All);
            return Shot(V(2f, 1.8f, 2f), V(-0.3f, 0.9f, 0.4f), 50f, 480, 380, Even(V(0f, 0.6f, 1f)), all.ToArray());
        }
        return isTop ? Shot(V(0.9f, 2.1f, 2.3f), V(0f, 0.95f, 0.6f), 44f, 480, 380, Even(V(0f, 0.8f, 0.8f)), all.ToArray()) : Shot(V(2.6f, 1.45f, 0.7f), V(0f, 0.95f, 0.7f), 42f, 480, 380, Even(V(1f, 0.8f, 0.6f)), all.ToArray());
    }

    static readonly float[] Across = { -0.92f, -0.22f, 0.22f, 0.92f };

    // The bed as in the room. Somebody who lies tied, and a friend who unties him for this long.
    static IEnumerable<byte[]> Unties(int friend, int helper, Vector3 stands, float lasts, params int[] more)
    {
        const float mattress = 0.87f, pillow = 3.9f;
        Physics.Floor = _ => (mattress, Vector3.up);
        var f = new Friend(friend);
        Transform head = new GameObject("head").transform;
        head.SetPositionAndRotation(V(Across[friend], mattress, pillow), Quaternion.Euler(0f, 180f, 0f));
        BodyState lies = Still(12f, 0f, 180f);
        lies.Place = head.position;
        for (float t = 0f; t < 1.5f; t += Tick) { f.Step(lies); Way.Tied(f, head); }
        Console.WriteLine($"feet of {Names[friend]} end at {3.45f - PartsOf(f.Walker)[2].Low.z:0.00}");
        var others = more.Select(m => { var o = new Friend(m); Transform h = new GameObject("head").transform; h.SetPositionAndRotation(V(Across[m], mattress, pillow), Quaternion.Euler(0f, 180f, 0f)); BodyState l = Still(12f, 0f, 180f); l.Place = h.position; for (float t = 0f; t < 1.5f; t += Tick) { o.Step(l); Way.Tied(o, h); } GameObject r = Model(BedRopes.Of(m, Paint.Of("#8a7a5a", 0.05f), Paint.Of("#a0906c", 0.02f))); r.transform.SetPositionAndRotation(V(Across[m], mattress, pillow - 0.45f), Quaternion.Euler(0f, 180f, 0f)); return (o, r); }).ToArray();
        GameObject ropes = Model(BedRopes.Of(friend, Paint.Of("#8a7a5a", 0.05f), Paint.Of("#a0906c", 0.02f)));
        ropes.transform.SetPositionAndRotation(V(Across[friend], mattress, pillow - 0.45f), Quaternion.Euler(0f, 180f, 0f));
        var s = new Sculpt();
        s.Box(Paint.Of("#7d7668", 0.05f), V(0f, mattress - 0.145f, 2.93f), V(1.345f, 0.145f, 1.33f), 0.05f, null, 1);
        s.Box(Paint.Of("#5a4636", 0.05f), V(0f, 0.6f, 2.91f), V(1.42f, 0.1f, 1.42f), 0.01f, null, 1);
        Physics.Floor = _ => (0f, Vector3.up);
        var g = new Friend(helper) { Works = true };
        Vector3 way = ropes.transform.position - stands - V(0f, g.Who.EyeHeight, 0f);
        BodyState there = Still(MathF.Atan2(way.y, V(way.x, 0f, way.z).magnitude) * Mathf.Rad2Deg, 0f, MathF.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        there.Place = stands;
        for (float t = 0f; t < 1f; t += Tick) g.Step(there);
        Transform place = Untying.Nearest(BedRopes.Knots(friend).Select((k, i) => { Transform j = new GameObject($"Knot {i}").transform; j.SetPositionAndRotation(ropes.transform.TransformPoint(k), Quaternion.Euler(0f, 180f + (i == 4 ? 180f : k.x < 0f ? 90f : -90f), 0f)); return j; }).ToArray(), ropes.transform.position, more.Select(m => V(Across[m], mattress, pillow - 0.45f)).ToArray(), stands);
        Vector3 knot = place.position;
        Console.Write(place.name + " ");
        float much = 0f;
        for (float t = 0f; t < lasts; t += Tick) { g.Step(there); Untying.Pose(g.Walker, place, much = MathF.Min(1f, much + Tick * 2.5f), Time.time); }
        Solid[] p = PartsOf(g.Walker), q = PartsOf(f.Walker).Concat(others.SelectMany(o => PartsOf(o.o.Walker))).ToArray();
        float In(int a, Solid[] of) => of.Max(o => Depth(p[a], o)) * 100f;
        Console.WriteLine($"{Names[helper]} unties {Names[friend]} {lasts:0.0}: palms from knot {string.Join(" ", g.Walker.Arms.Select(a => ((a.End.position + a.End.rotation * V(0f, -0.075f, 0f)) - knot).magnitude.ToString("0.00")))} hips moved {(V(g.Walker.Body.position.x, 0f, g.Walker.Body.position.z) - V(stands.x, 0f, stands.z)).magnitude:0.00}; in the friend: head {In(0, q):0.0} torso {In(1, q):0.0} legs {In(2, q):0.0} arms {In(3, q):0.0} hands {In(4, q):0.0} cm; own hands in torso {Depth(p[4], p[1]) * 100f:0.0} legs {Depth(p[4], p[2]) * 100f:0.0}; lowest hand {p[4].Low.y - mattress:0.00} leg {p[2].Low.y - mattress:0.00}");
        GameObject[] show = f.All.Concat(others.SelectMany(o => o.o.All.Append(o.r))).Concat(g.All).Append(ropes).Append(Model(s)).ToArray();
        Vector3 mid = (knot + g.Walker.Body.position) / 2f, off = V(way.x, 0f, way.z).normalized, across = V(off.z, 0f, -off.x);
        if (across.z > 0f && MathF.Abs(across.z) > 0.5f) across = -across;
        yield return Shot(mid + across * 2.6f + V(0f, 0.5f, 0f), mid, 46f, 480, 380, Even(mid), show);
        yield return Shot(mid + V(0f, 2.9f, 0f) - off * 0.4f, mid, 46f, 480, 380, Even(mid), show);
    }

    static byte[] Dragged(int body, float at)
    {
        var f = new Friend(body);
        float reach = DragPose.Reach(f.Walker, f.Who.EyeHeight), gone = 0.001f;
        BodyState now = Still(13f);
        Vector3 demon = default, held = default;
        for (float t = 0f; t < 1.5f + at; t += Tick)
        {
            demon = V(0f, 0f, reach + t);
            now.Place = V(0.1f, 0f, t);
            f.Who.Seated = DragPose.EyeHigh;
            f.Step(now);
            gone += Tick;
            held = DragPose.Held(demon, now.Place);
            DragPose.Lie(f.Walker, f.Who.EyeHeight, now.Place, demon, held, gone);
            Way.Dragged(f);
        }
        Self($"drag {Names[body]} {at:0.0}", f.Walker);
        return Shot(now.Place + V(2.2f, 1.4f, 1.6f), now.Place + V(0f, 0.3f, 0.8f), 46f, 480, 380, Even(now.Place + V(0f, 0f, 1f)), f.All);
    }

    static void Main(string[] a)
    {
        people = People.Friends.Select(People.Build).ToArray();
        things = LootModels.All().Concat(ShopTools.All()).ToDictionary(o => o.name);
        string to = a[0];
        if (a[1] == "clip") { Clips(to, a.Skip(2).ToArray()); return; }
        if (a[1] == "shapes") { Shapes(); return; }
        if (a[1] == "untie")
        {
            // From beside the bed at one near the edge and at one in the middle, from the foot of the bed, and half way down.
            Sheet($"{to}/untie.png", 8, 480, 380, Enumerable.Range(0, 4).SelectMany(h => Unties(h == 0 ? 3 : 0, h, V(h == 0 ? 1.7f : -1.7f, 0f, 3f), 1.3f).Concat(Unties(h == 1 ? 2 : 1, h, V(h == 1 ? 1.7f : -1.7f, 0f, 3f), 1.3f)).Concat(Unties(h == 2 ? 1 : 2, h, V(h == 2 ? -0.3f : 0.3f, 0f, 1.2f), 1.3f)).Concat(Unties(h == 1 ? 2 : 1, h, V(h == 1 ? 1.7f : -1.7f, 0f, 3f), 0.2f))));
            return;
        }
        if (a[1] == "two")
        {
            // The inner one with the outer one tied next to him, the two in the middle, three at once from beside and from the foot, and half way over.
            Sheet($"{to}/two.png", 8, 480, 380, Unties(1, 3, V(-1.7f, 0f, 3f), 1.3f, 0).Concat(Unties(1, 2, V(-1.7f, 0f, 3f), 1.3f, 0)).Concat(Unties(1, 0, V(-1.7f, 0f, 3f), 1.3f, 2)).Concat(Unties(1, 3, V(-1.7f, 0f, 3f), 0.22f, 0))
                .Concat(Unties(1, 3, V(-1.7f, 0f, 2.8f), 1.3f, 0, 2)).Concat(Unties(2, 0, V(1.7f, 0f, 2.8f), 1.3f, 1, 3)).Concat(Unties(2, 1, V(0.3f, 0f, 1.2f), 1.3f, 0, 3)).Concat(Unties(3, 1, V(1.7f, 0f, 3f), 1.3f, 0, 2))
                .Concat(Unties(0, 3, V(-0.8f, 0f, 1.2f), 1.3f, 1, 2)).Concat(Unties(1, 0, V(0f, 0f, 1.2f), 1.3f, 2, 3)).Concat(Unties(3, 2, V(0.9f, 0f, 1.2f), 1.3f, 1, 0)).Concat(Unties(1, 2, V(0f, 0f, 1.2f), 1.3f, 0, 3)));
            return;
        }
        if (a[1] == "ropes") { RopesOf(to); return; }
        Player.IsFixed = Way.IsFixed;
        bool Has(string what) => a.Contains(what);
        int[] all = { 0, 1, 2, 3 };
        if (Has("measure")) Measure();
        Good[] goods = Enumerable.Range(1, Goods.Count - 1).Select(i => (Good)i).ToArray();
        foreach (int b in all) if (Has("loot") || Has("loot" + b)) Sheet($"{to}/loot {b}.png", 9, 240, 300, goods.Select(g => Carries(b, g, 0f, 35f)));
        if (Has("open")) Sheet($"{to}/open.png", 6, 400, 400, new[] { Good.Helmet, Good.EyeJar, Good.MusicBox, Good.Crow }.SelectMany(g => new[] { 0, 1, 2 }.SelectMany(b => new[] { (0f, 100f), (-60f, 100f) }.Select(p => Near(b, g, p.Item1, p.Item2)))));
        if (Has("turns")) Sheet($"{to}/turns.png", 6, 400, 400, new[] { (2, Good.GoldClock, false, 200f), (2, Good.GoldClock, false, 0f), (2, Good.GoldClock, true, 200f), (0, Good.Broom, false, 0f), (0, Good.Welder, true, 0f), (0, Good.Horn, false, 200f) }.SelectMany(p => new[] { 60f, -60f }.Select(turn => { var f = new Friend(p.Item1) { IsMine = p.Item3 }; f.Take(p.Item2); byte[] seen = null; Go(f, new State { Up = p.Item4 == 0f && p.Item2 != Good.GoldClock ? -60f : 0f, Turns = p.Item4 }, 118, i => { Vector3 at = f.Walker.Body.position + V(0f, 0.25f, 0f); if (i == (p.Item4 > 0f ? 81 : 110)) seen = Shot(at + Quaternion.Euler(0f, turn + 30f, 0f) * V(0f, 0.4f, 1.9f), at, 46f, 400, 400, Even(at), f.All); }); return seen; })));
        if (Has("helmet")) Sheet($"{to}/helmet.png", 4, 400, 400, all.SelectMany(b => new[] { -60f, 0f }.Select(up => Near(b, Good.Helmet, up, 0f, 0f, false))));
        if (Has("own")) Sheet($"{to}/own view.png", 8, 480, 270, new[] { 1, 2 }.SelectMany(b => goods.Where(g => g != Good.Suitcase).Select(g => Near(b, g, 0f, 0f, 0f, true)).Concat(new[] { Good.Welder, Good.EyeJar, Good.PocketWatch, Good.Broom, Good.GoldClock, Good.Torch }.Select(g => Near(b, g, -45f, 0f, 0f, true)))));
        if (Has("side")) Sheet($"{to}/loot side.png", 9, 240, 300, all.SelectMany(b => new[] { Good.Doll, Good.EyeJar, Good.GoldFrame, Good.Torch, Good.Welder, Good.Suitcase, Good.Skeleton, Good.GoldClock, Good.Bust }.Select(g => Carries(b, g, 0f, 90f))));
        if (Has("updown")) Sheet($"{to}/up and down.png", 8, 240, 300, all.SelectMany(b => new[] { (80f, Good.None), (-80f, Good.None), (70f, Good.Torch), (-45f, Good.Torch), (-80f, Good.Torch), (-80f, Good.EyeJar), (-80f, Good.Crowbar), (80f, Good.EyeJar) }.Select(p => Carries(b, p.Item2, p.Item1, 60f))));
        if (Has("walk")) Sheet($"{to}/walk.png", 8, 300, 380, all.SelectMany(b => new[] { Walks(b, Good.None, 2.3f, 0f, 0f, 100, 60f), Walks(b, Good.Torch, 4.3f, 0f, 0f, 104, 60f), Walks(b, Good.None, 4.3f, 0f, 0f, 97, 90f), Walks(b, Good.None, 1.1f, 0f, 1f, 110, 60f), Walks(b, Good.EyeJar, 0f, 0f, 1f, 100, 60f), Walks(b, Good.Torch, 1.9f, 1f, 0f, 110, 90f), Walks(b, Good.GoldClock, 1.5f, -1f, 0f, 110, 90f), Walks(b, Good.Torch, 3f, 0f, 0f, 80, 60f, true) }));
        if (Has("low")) Sheet($"{to}/low.png", 8, 300, 380, all.SelectMany(b => new[] { Good.None, Good.Torch, Good.Doll, Good.Suitcase, Good.Skeleton, Good.GoldChair, Good.GoldClock, Good.Bust }.Select(g => Walks(b, g, 0f, 0f, 1f, 100, 70f))));
        if (Has("face")) Sheet($"{to}/face.png", 8, 300, 300, all.SelectMany(b => new[] { Face4(b, 0f, 0f, false, 25f), Face4(b, 0f, 0.5f, false, 25f), Face4(b, 0f, 1f, false, 25f), Face4(b, 0f, 0f, true, 25f), Face4(b, 0f, 0.5f, true, 90f), Face4(b, 0f, 0f, true, 0f), Face4(b, -50f, 0f, false, 40f), Face4(b, 60f, 0f, false, 40f) }));
        if (Has("hide")) Sheet($"{to}/hide.png", 8, 300, 380, all.SelectMany(b => new[] { InCupboard(b, Good.None, 90f), InCupboard(b, Good.None, 20f), InCupboard(b, Good.EyeJar, 90f), InCupboard(b, Good.Torch, 20f) }));
        if (Has("hide")) Sheet($"{to}/low place.png", 2, 480, 380, new[] { BelowBench(Good.None), BelowBench(Good.EyeJar) });
        if (Has("bed")) Sheet($"{to}/bed.png", 4, 480, 380, all.Select(b => Bed(b, 12f, 0f, 0f, 0f, 0f, false)).Concat(all.Select(b => Bed(b, 12f, 50f, 0f, 0f, 0f, true))).Concat(all.Select(b => Bed(b, 30f, -30f, 1f, 0f, 0.16f, true))).Concat(all.Select(b => Bed(b, 12f, 0f, 0f, 1f, 0f, false))).Concat(all.Select(b => Bed(b, 12f, 0f, 0f, 0f, 0f, true, true))));
        if (Has("drag")) Sheet($"{to}/drag.png", 4, 480, 380, new[] { 0.1f, 0.4f, 0.7f, 1f }.SelectMany(at => all.Select(b => Dragged(b, at))));
    }

    static Bounds BoundsOf(GameObject o)
    {
        Renderer[] parts = o.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        return all;
    }
}

public enum Speaker { Driver, Nerd, Tourist, Bro, Host }
public class Walk { public float Speed, Stride, TurnsAround; public float Gone(float t) => 0f; public Vector3 At(float t) => default; }
public static class Plan { public static float Over(float z) => 0f; public static Vector3 Tread(Vector3 p) => p; public static float Slope(float z) => 0f; public static float OnStairs(float z) => 0f; }
public static class Tune { public static void Slider(string n, Func<float> g, Action<float> s, float a, float b) { } }
public class LootThing : MonoBehaviour { public Bounds Bounds; }
public class BackwardHands : MonoBehaviour { public Transform Hours, Minutes; }
public class Mixer { public static Mixer Here = new Mixer(); public void Play(string s, Vector3 p, float v) { } }
public class Player : MonoBehaviour
{
    public Speaker Who; public Transform Eye; public float Seated; public Vector3 Speed; BodyState state;
    public Physique Physique => Physique.Of(Who);
    public float EyeHeight => Physique.Eye;
    public static bool IsFixed; public float Crouched => IsFixed && Seated > 0f ? 0f : state.Crouched;
    public bool InAir => state.InAir;
    public BodyState State => state;
    public void Nudge(Vector3 v) { }
    public void Show(BodyState now, float delta)
    {
        Vector3 moved = now.Place - transform.position;
        Speed = moved.sqrMagnitude > 1f ? Vector3.zero : new Vector3(moved.x, 0f, moved.z) / delta;
        state = now;
        transform.SetPositionAndRotation(now.Place, Quaternion.Euler(0f, now.Turn, 0f));
        Eye.localPosition = Vector3.up * (Seated > 0f ? Seated : EyeHeight - (Physique.Tall - Physique.Low) * now.Crouched);
        Eye.localRotation = Quaternion.Euler(-now.Up, 0f, 0f);
    }
}
public static class Stonework
{
    public static readonly float[] Sides = { -1f, 1f };
    static System.Random random;
    public static void Seed(int seed) => random = new System.Random(seed);
    public static float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
    public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    public static Vector2 H(float x, float y) => new Vector2(x, y);
    public static void Flat(Sculpt s, Paint paint, Vector3 outward, params Vector3[] corners)
    {
        Vector3 normal = Vector3.zero;
        for (int i = 1; i < corners.Length - 1; i++) normal += Vector3.Cross((corners[i] - corners[0]) * 100f, (corners[i + 1] - corners[0]) * 100f);
        if (normal.sqrMagnitude < 1e-8f) return;
        normal.Normalize();
        if (Vector3.Dot(normal, outward) < 0f) normal = -normal;
        int first = s.Count;
        foreach (Vector3 corner in corners) s.Add(corner, normal, paint);
        for (int i = 1; i < corners.Length - 1; i++) s.Triangle(first, first + i, first + i + 1);
    }
}
namespace UnityEditor { public class MenuItem : Attribute { public MenuItem(string path) { } } }
