using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// The rules of the bath house and the chair room played many times, and every new handle reached from a place where a body fits.
// The places are those of RoomPuzzleSetup; a picture shows them. With "rules" only the rules.
static partial class Look
{
    static int wrong;

    static void Check(string what, bool isSo, string more = "")
    {
        if (!isSo) wrong++;
        Console.WriteLine($"{(isSo ? "ok   " : "WRONG")} {what} {more}");
    }

    static int Main(string[] args)
    {
        BathNights();
        ChairNights();
        if (args.Length == 0 || args[0] != "rules")
        {
            Reach();
            if (args.Length > 0) Pictures(args[0]);
        }
        Console.WriteLine(wrong == 0 ? "all right" : wrong + " wrong");
        return wrong;
    }

    // The strong one says when, the thin one answers after some time. Late is how long that takes.
    static float BathNight(float late, bool spams, out BathState s, int seed)
    {
        const float step = 1f / 60f;
        s = new BathState();
        var rules = new BathRules(s);
        float time = 0f, seen = 0f;
        bool Go(Func<bool> until, float most)
        {
            for (float t = 0f; t < most; t += step, time += step) { if (until()) return true; rules.Step(step, true); }
            return until();
        }
        if (rules.Grab(1, true) || rules.Flush(false) || rules.Pin(false) || rules.TakePin(true) || rules.Turn(0, false)) return -1f;
        rules.TakePin(false);
        rules.Turn(1, true);
        BathState now = s;
        if (!Go(() => now.Shut >= 1f, 5f) || !rules.LetGo(1)) return -2f;
        Go(() => false, 1f);
        if (now.Shut >= 1f || rules.Pin(false)) return -3f;
        rules.Turn(1, true);
        Go(() => now.Shut >= 1f, 5f);
        if (!rules.Pin(false) || now.Turner >= 0) return -4f;
        for (int i = 0; i < BathRules.Pulls; i++) { rules.Grab(1, true); int was = now.Pulls; if (!Go(() => now.Pulls > was, 10f)) return -5f; }
        for (float t = 0f; t < 300f && !rules.IsDone; t += step, time += step)
        {
            rules.Step(step, false);
            seen = now.Swell > 0.4f ? seen + step : 0f;
            if (spams ? (int)(t / 0.5f) != (int)((t - step) / 0.5f) : seen > late) { rules.Flush(false); seen = 0f; }
        }
        if (!rules.IsDone) return -6f;
        return Go(() => now.Water <= 0f && now.Flood <= 0f, 10f) ? time : -7f;
    }

    static void BathNights()
    {
        foreach (float late in new[] { 0.8f, 1.6f, 2.4f })
        {
            float[] all = Enumerable.Range(0, 200).Select(i => BathNight(late, false, out _, i)).ToArray();
            Check($"bath, {late} s between seeing and flushing", all.Min() > 0f, $"{all.Min():0} to {all.Max():0} s without walking");
        }
        float slow = BathNight(4f, false, out BathState s, 0);
        Check("bath, too slow for the first swells", slow == -6f || slow > 0f, slow > 0f ? $"{slow:0} s, {s.Burps} burps" : "never");
        Check("bath, flushing all the time does not work", BathNight(0f, true, out s, 0) == -6f, $"{s.Burps} burps");
        var old = new BathState { Pulls = 5 };
        Check("bath, an old night that was done stays done", new BathRules(old).IsDone);
        old = new BathState { Pulls = 2 };
        new BathRules(old);
        Check("bath, an old night halfway has its tap shut", old.IsPinned && !new BathRules(old).IsDone);
    }

    static void ChairNights()
    {
        float[] mass = { 60f, 95f };
        int[] below = { 0, 2, 4 }, beside = { 1, 3, 5 }, odds = Enumerable.Range(10, 12).ToArray();
        int[] rowOf = Enumerable.Range(0, 30).Select(i => i < 10 ? -1 : 0).ToArray();
        for (int night = 0; night < 200; night++)
        {
            var s = new ChairState();
            var rules = new ChairRules(s, below, beside, rowOf, 1, odds);
            bool isWell = !rules.SitGood(0) && s.Odd < 0;
            for (int i = 0; i < 3; i++) isWell &= rules.Sit(0, below[i]) && rules.Sit(1, beside[i]) && rules.Pull(0, i, mass) && rules.Rise(1, mass) && rules.Rise(0, mass);
            for (int i = 0; i < ChairRules.Finds; i++)
            {
                int odd = s.Odd, seer = ChairRules.Seer(s);
                isWell &= odd >= 10 + i * 3 && odd < 13 + i * 3 && rules.Sit(seer, odd) && s.Found == i && rules.Rise(seer, mass) && rules.Sit(1 - seer, odd) && s.Found == i + 1 && rules.Rise(1 - seer, mass);
                // Somebody comes in now.
                rules = new ChairRules(s, below, beside, rowOf, 1, odds);
            }
            isWell &= s.Odd < 0 && rules.SitGood(1) && s.HasSat && !rules.Sit(1, 7) && !rules.SitGood(0) && rules.RiseGood(1);
            if (!isWell) { Check("chairs, night " + night, false); return; }
        }
        Check("chairs, 200 nights by the rules", true);
    }

    // ---- Reaching

    const float Skin = 0.03f, Arm = 2.2f;

    struct Body { public string Name; public float Eye, Low, High, Radius; }
    static readonly Body Tall = new Body { Name = "thin", Eye = 1.76f, Low = 1.15f, High = 2.6f, Radius = 0.22f }, Wide = new Body { Name = "big", Eye = 1.4f, Low = 0.8f, High = 2.05f, Radius = 0.34f };

    static bool Hits(RoomPlan.Box box, Vector3 from, Vector3 way, out float far)
    {
        Quaternion back = Quaternion.Inverse(Quaternion.Euler(box.Turn.x, box.Turn.y, box.Turn.z));
        Vector3 o = back * (from - box.Middle), d = back * way, h = box.Size / 2f;
        float near = 0f, end = 99f;
        far = 99f;
        for (int k = 0; k < 3; k++)
        {
            if (Mathf.Abs(d[k]) < 1e-6f) { if (Mathf.Abs(o[k]) > h[k]) return false; continue; }
            float a = (-h[k] - o[k]) / d[k], b = (h[k] - o[k]) / d[k];
            (near, end) = (Mathf.Max(near, Mathf.Min(a, b)), Mathf.Min(end, Mathf.Max(a, b)));
        }
        if (near > end) return false;
        far = near;
        return true;
    }

    static float Apart(RoomPlan.Box box, Vector3 at)
    {
        Vector3 o = Quaternion.Inverse(Quaternion.Euler(box.Turn.x, box.Turn.y, box.Turn.z)) * (at - box.Middle), h = box.Size / 2f;
        return new Vector3(Mathf.Max(0f, Mathf.Abs(o.x) - h.x), Mathf.Max(0f, Mathf.Abs(o.y) - h.y), Mathf.Max(0f, Mathf.Abs(o.z) - h.z)).magnitude;
    }

    static bool Fits(RoomPlan plan, List<RoomPlan.Box> more, Vector3 feet, Body body)
    {
        for (float y = 0.32f + body.Radius; y < 1.5f; y += 0.1f)
            foreach (RoomPlan.Box box in plan.Solid.Concat(more)) if (Apart(box, feet + Vector3.up * y) < body.Radius + Skin) return false;
        return true;
    }

    // Every place from which the first thing in view is this handle.
    static List<Vector3> From(RoomPlan plan, List<RoomPlan.Box> more, RoomPlan.Box handle, Body body, Func<Vector3, float> floor)
    {
        var found = new List<Vector3>();
        for (float x = -1.9f; x <= 1.9f; x += 0.1f)
            for (float z = -1.9f; z <= 1.9f; z += 0.1f)
            {
                Vector3 feet = V(handle.Middle.x + x, 0f, handle.Middle.z + z);
                feet.y = floor(feet);
                Vector3 eye = feet + Vector3.up * body.Eye, way = (handle.Middle - eye).normalized;
                if (!Hits(handle, eye, way, out float far) || far > Arm || handle.Middle.y - handle.Size.y / 2f - feet.y > body.High) continue;
                if (plan.Solid.Concat(more).Any(b => b.Name != handle.Name && Hits(b, eye, way, out float before) && before < far - 0.001f) || !Fits(plan, more, feet, body)) continue;
                found.Add(feet);
            }
        return found;
    }

    static RoomPlan.Box B(string name, Vector3 at, Vector3 size, float turn = 0f) => new RoomPlan.Box(name, at, size, V(0f, turn, 0f));

    static void One(RoomPlan plan, List<RoomPlan.Box> more, RoomPlan.Box handle, Body body, Func<Vector3, float> floor, bool should = true)
    {
        List<Vector3> places = From(plan, more, handle, body, floor);
        Check($"{plan.Name}: {handle.Name}, {body.Name}", places.Count > 0 == should, $"{places.Count} places{(places.Count > 0 ? $", nearest {places.Min(p => V(p.x - handle.Middle.x, 0f, p.z - handle.Middle.z).magnitude):0.0} m" : "")}");
    }

    static void Reach()
    {
        float Flat(Vector3 at) => 0f;
        RoomPlan bath = BathHouse.Plan;
        Vector3 hook = V(6.5f, 2.32f, -4.5f) + Quaternion.LookRotation(V(-1f, 0f, 1f)) * V(0.35f, 0f, 0.03f), cistern = V(3.05f, 2.03f, 5.3f);
        RoomPlan.Box wheel = B("Touch the wheel", V(-6.9f, 1.2f, 2.55f), V(0.1f, 0.74f, 0.74f)), hole = B("Touch the hole", V(-7.2f, 1.2f, 1.99f), V(0.56f, 0.34f, 0.26f)), pin = B("Touch the pin", hook + Quaternion.LookRotation(V(-1f, 0f, 1f)) * V(0f, -0.02f, 0.1f), V(0.26f, 0.28f, 0.26f), 315f), lever = B("Touch the lever", cistern + V(0f, 0.22f, -0.04f), V(0.34f, 0.3f, 0.24f));
        var more = new List<RoomPlan.Box> { wheel, hole, pin, lever };
        One(bath, more, wheel, Wide, Flat);
        One(bath, more, hole, Tall, Flat);
        One(bath, more, pin, Tall, Flat);
        One(bath, more, pin, Wide, Flat, false);
        One(bath, more, lever, Tall, Flat);
        One(bath, more, lever, Wide, Flat, false);
        foreach (float x in new[] { 1.3f, 2.75f, 4.2f }) foreach (Body body in new[] { Tall, Wide }) One(bath, more, B("Touch the mirror", V(x, 1.67f, -5.44f), V(0.5f, 0.6f, 0.03f)), body, Flat);
        foreach (string name in new[] { "Door 2", "Basket" }) One(bath, more, bath.Solid.First(b => b.Name == name), Wide, Flat);
        Vector3 holds = V(-6.25f, 0f, 2.7f);
        Check("bath: whoever holds the wheel stands free", Fits(bath, more, holds, Wide));
        float nearest = From(bath, more, hole, Tall, Flat).Select(p => (p - holds).magnitude).Where(d => d > 0.7f).DefaultIfEmpty(99f).Min();
        Check("bath: the pin beside the wheel, within the chain", nearest < 1.3f, $"{nearest:0.00} m");
        // Whoever says when stands outside the cubicle and sees the water.
        List<Vector3> flushes = From(bath, more, lever, Tall, Flat);
        var watches = new List<Vector3>();
        for (float x = 1.5f; x < 4.6f; x += 0.1f)
            for (float z = 2.5f; z < 4.4f; z += 0.1f)
                if (Fits(bath, more, V(x, 0f, z), Wide)) watches.Add(V(x, 0f, z));
        float together = watches.Where(w => !bath.Solid.Any(b => { Vector3 eye = w + Vector3.up * Wide.Eye, water = V(w.x * 0.5f, -0.9f, -0.6f); return Hits(b, eye, (water - eye).normalized, out float far) && far < (water - eye).magnitude - 0.05f; })).SelectMany(w => flushes.Select(f => (w - f).magnitude).Where(d => d > 0.7f)).DefaultIfEmpty(99f).Min();
        Check("bath: flushing and seeing the water, within the chain", together < 1.3f, $"{together:0.00} m");

        RoomPlan chairs = ChairRoom.Plan;
        float Slope(Vector3 at) => ChairRoom.Floor(at.z);
        ChairRoom.Seat[] seats = ChairRoom.Seats;
        List<int> free = Enumerable.Range(0, seats.Length).GroupBy(i => seats[i].At).Where(g => g.Count() == 1).Select(g => g.First()).ToList();
        float Between(int i, Vector3 b) => V(seats[i].At.x - b.x, 0f, seats[i].At.z - b.z).magnitude;
        foreach (Vector3 near in new[] { V(1.4f, 0f, -3.2f), V(-1.6f, 0f, 0.4f), V(1.4f, 0f, 4.8f) })
        {
            (int a, int b) = (from x in free from y in free where x != y && Between(x, seats[y].At) < 1f orderby Between(x, near) + Between(y, near) select (x, y)).First();
            free.Remove(a);
            free.Remove(b);
        }
        var none = new List<RoomPlan.Box>();
        foreach (Vector3 near in new[] { V(1.35f, 0f, -3.6f), V(-1.6f, 0f, 1f), V(1.5f, 0f, 4.4f), V(0.3f, 0f, 6.4f) })
            foreach (int seat in free.OrderBy(i => Between(i, near)).Take(3))
            {
                RoomPlan.Box own = chairs.Solid.First(b => b.Name == "Chair" && V(b.Middle.x - seats[seat].At.x, 0f, b.Middle.z - seats[seat].At.z).magnitude < 0.01f), other = new RoomPlan.Box("this chair", own.Middle, own.Size, own.Turn);
                var plan = new RoomPlan { Name = "Chair room", Solid = chairs.Solid.Where(b => (b.Middle - own.Middle).magnitude > 0.001f).ToArray() };
                foreach (Body body in new[] { Tall, Wide }) One(plan, none, other, body, Slope);
            }
        foreach (Body body in new[] { Tall, Wide }) One(chairs, none, chairs.Solid.First(b => b.Name == "Clean chair"), body, Slope);
        foreach (Body body in new[] { Tall, Wide }) One(chairs, none, B("the curtain", V(-1.5f, 2f, 6.95f), V(1.1f, 1.8f, 0.06f)), body, Slope);
        One(chairs, none, B("the ticket", V(2.4f, 2.43f, -1.5f), V(0.52f, 0.2f, 0.52f)), Tall, Slope);
        One(chairs, none, B("the ticket", V(2.4f, 2.43f, -1.5f), V(0.52f, 0.2f, 0.52f)), Wide, Slope, false);

        foreach (Body body in new[] { Tall, Wide }) One(Corridors.ArchedPlan, none, B("the crack door", V(1.97f, 1.1f, 2.625f), V(0.06f, 1.7f, 0.7f)), body, Flat);
        Vector3 row = V(0.69f, 0f, 3.55f);
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = row + Quaternion.Euler(0f, 83f, 0f) * V(-3.5f * 0.36f - 0.36f * (i + 1), 0.12f, 0f);
            One(Corridors.ShrinkingPlan, none, B(i == 0 ? "place for the thin one" : "place for the big one", at, V(0.32f, 0.24f, 0.42f), 83f), i == 0 ? Tall : Wide, Flat);
        }
        Check("bent: both fit on the corner", Fits(Corridors.BentPlan, none, V(-2.75f, 0f, 2.05f), Wide) && Fits(Corridors.BentPlan, none, V(-2.05f, 0f, 2.75f), Tall));
    }

    static void Pictures(string to)
    {
        (To, Only) = (to, new string[0]);
        Directory.CreateDirectory(To);
        BathProps.Build();
        foreach (string name in new[] { BathProps.Stream, BathProps.Pin, BathProps.Hook, BathProps.Bracket, BathProps.Lever })
            Console.WriteLine($"{name}: {UnityEditor.AssetDatabase.Made[name].GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh.triangles.Length / 3):N0} triangles");
        Scene s = Of(BathHouse.Plan, BathHouse.Build, BathHouse.Things);
        void Put(string name, Vector3 at, Quaternion turn)
        {
            GameObject item = UnityEngine.Object.Instantiate(UnityEditor.AssetDatabase.Made[name]);
            item.transform.SetParent(s.Root, false);
            item.transform.SetLocalPositionAndRotation(at, turn);
        }
        Quaternion corner = Quaternion.LookRotation(V(-1f, 0f, 1f));
        Vector3 hook = V(6.5f, 2.32f, -4.5f) + corner * V(0.35f, 0f, 0.03f);
        Put(BathProps.Bracket, V(-7.5f, 1.2f, 2.02f), Quaternion.Euler(0f, 90f, 0f));
        Put(BathProps.Pin, V(-7.06f, 1.2f, 1.98f), Quaternion.identity);
        Put(BathProps.Hook, hook, corner);
        Put(BathProps.Pin, hook + corner * V(0f, -0.045f, 0.1f), corner * Quaternion.Euler(90f, 0f, 0f));
        Put(BathProps.Stream, V(3.95f, 0.64f, -0.15f), Quaternion.identity);
        Put(BathProps.Lever, V(3.05f, 2.03f, 5.3f), Quaternion.Euler(0f, 180f, 0f));
        Put("BathHouse shoes", V(2.2f, 0f, 4.7f), Quaternion.Euler(0f, 90f, 0f));
        s.Ready();
        Shot(s, "bath1 wheel and hole", V(-5.4f, 1.6f, 1.7f), V(-7.2f, 1.15f, 2.3f));
        Shot(s, "bath2 pin", V(5.4f, 1.76f, -3.5f), V(6.7f, 1.95f, -4.4f));
        Shot(s, "bath3 lever", V(3f, 1.76f, 4.2f), V(3.05f, 1.95f, 5.3f));
        Shot(s, "bath4 water from the cubicle", V(2.6f, 1.4f, 3.1f), V(2.6f, -0.6f, -0.6f));
        Shot(s, "bath5 feet", V(2.95f, 1.76f, 4.5f), V(2.35f, 0.2f, 4.7f));

        s = Of(ChairRoom.Plan, ChairRoom.Build, ChairRoom.Things);
        void Paper(Vector3 at, Quaternion turn, float wide, float high)
        {
            string name = $"Try paper {wide}";
            var model = new Model(name);
            var paper = new Sculpt();
            paper.Box(Paint.Of("#d8cdb0", 0.2f), Vector3.forward * 0.004f, V(wide, high, 0.003f), 0.001f, Quaternion.identity, 1);
            model.Part("Paper", null, Vector3.zero, paper);
            model.Save();
            Put(name, at, turn);
        }
        ChairRoom.Seat top = ChairRoom.Seats.Where(c => (c.At - V(2.4f, c.At.y, -1.5f)).sqrMagnitude < 0.01f).OrderBy(c => c.Above.y).Last();
        Quaternion turned = Quaternion.Euler(0f, top.Turn, 0f);
        Vector3 ticket = top.At + turned * (top.Above + V(0.03f, 0.83f, -0.17f));
        Paper(ticket, turned * Quaternion.Euler(10f, 180f, 6f), 0.19f, 0.1f);
        Vector3 clean = ChairRoom.Plan.Solid.First(b => b.Name == "Clean chair").Middle + Vector3.down * 0.47f;
        Paper(clean + V(0f, 0.78f, 0.17f), Quaternion.Euler(10f, 0f, 0f), 0.22f, 0.18f);
        s.Ready();
        Vector3 before = ticket + turned * V(0.3f, 0f, 1.2f);
        Shot(s, "chairs1 ticket", V(before.x, 1.85f, before.z), ticket);
        Shot(s, "chairs2 thanks", clean + V(-0.5f, 1.6f, -1.3f), clean + Vector3.up * 0.7f);
    }
}

namespace UnityEditor
{
    public class MenuItem : Attribute { public MenuItem(string name) { } }
}

public static class DiningDoors { public const string Name = "Side door R"; }

public static partial class Shared { static GameObject[] TornDoorways() => new GameObject[0]; }
