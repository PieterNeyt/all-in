using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The last minute with the real hunter: who lights it, waits, runs out; who does it a night later; who first goes back for a tied friend.
class Runner
{
    public RoomSpot At;
    public readonly List<Vector3> Way = new List<Vector3>();
    public int Corner;
    public float Speed;
    public bool IsCaught, IsOut, IsTied, WasHeld;
    readonly World world;
    public Runner(World world, RoomSpot at) => (this.world, At) = (world, at);

    // True when he is there. The front door itself is solid in this world: past it he goes straight.
    public bool To(int room, Vector3 place, float speed, float delta)
    {
        Speed = speed;
        NpcGround ground = world.Ground(At.Room);
        Vector3 to = place;
        int port = At.Room == room ? -1 : room == World.Hall ? World.HomePort : 0;
        if (port >= 0) to = ground.Ports[port] - ground.PortsOut[port] * 0.4f;
        Way.Clear();
        Vector3 next = ground.Route(At.At, to, Way) && Way.Count > 0 ? Way.Find(w => Flat(w - At.At) > 0.05f) : to;
        if (next == default) next = to;
        Vector3 step = next - At.At;
        step.y = 0f;
        At.At += step.normalized * Mathf.Min(step.magnitude, speed * delta);
        if (Flat(to - At.At) > 0.35f) return false;
        if (port < 0) return true;
        if (!world.IsDoorOpen(At.Room, port)) world.Set(At.Room, port, true);
        int behind = world.Behind(At.Room, port, out int own);
        NpcGround there = world.Ground(behind);
        At = new RoomSpot(behind, there.Ports[own] - there.PortsOut[own] * 0.5f);
        return false;
    }

    static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
    public HunterPrey Prey => new HunterPrey { IsLoose = !IsTied && !IsOut, At = At, Eye = 1.6f, Speed = Speed, HasLight = true };
}

static class Program
{
    const float Delta = 0.02f, Fuse = 5f, Runs = 4.3f, Exit = 1.3f;
    static readonly Vector3 Door = new Vector3(0f, 0f, 0.7f), Bed = new Vector3(0f, 0f, 0.5f);

    static void Main(string[] args)
    {
        Last.All();
        var world = new World(File.ReadAllLines(args[0]));
        int count = int.Parse(args[1]);
        foreach (float wait in new[] { 2.5f, 5f, 8f }) Say($"alone, waits {wait} m from the door", world, count, Kind.Lights, wait);
        Say("alone, a night later, from the bedroom", world, count, Kind.Later, 0f);
        Say("two, one goes back for the tied one", world, count, Kind.Saves, 4f);
        Say("two, the same with a horn", world, count, Kind.Horn, 4f);
        Say("two, untied before it is lit", world, count, Kind.Both, 4f);
        Say("four, one goes back for the tied one, two wait inside the hall", world, count, Kind.SavesWithTwo, 4f);
    }

    enum Kind { Lights, Later, Both, Saves, Horn, SavesWithTwo }

    static void Say(string what, World world, int count, Kind kind, float wait)
    {
        int caught = 0, people = 0, all = 0;
        double nearest = 0, took = 0;
        for (int i = 0; i < count; i++)
        {
            Runner[] who = Play(world, new System.Random(i), i % 4, kind, wait, out float near, out float time);
            int gone = 0;
            foreach (Runner one in who) if (one.WasHeld || !one.IsOut) gone++;
            (caught, people, nearest, took) = (caught + gone, people + who.Length, nearest + near, took + time);
            if (gone == 0) all++;
        }
        Console.WriteLine($"{what,-62} not out {100f * caught / people,5:0.0}% of people, everybody out {100f * all / count,5:0.0}%, he came within {nearest / count:0.0} m, {took / count:0.0} s after the bang");
    }

    static Runner[] Play(World world, System.Random chance, int unlocked, Kind kind, float wait, out float nearest, out float time)
    {
        world.Deal(chance, unlocked);
        world.Set(World.Bedroom, World.HomePort, true);
        var who = new List<Runner> { new Runner(world, kind == Kind.Later ? new RoomSpot(World.Bedroom, new Vector3(0.5f, 0f, -3.5f)) : new RoomSpot(World.Hall, new Vector3(0.6f, 0f, wait))) };
        if (kind >= Kind.Saves) who.Add(new Runner(world, new RoomSpot(World.Bedroom, Bed)) { IsTied = true });
        if (kind == Kind.Both) who.Add(new Runner(world, new RoomSpot(World.Hall, new Vector3(-0.8f, 0f, wait))));
        bool hasHorn = kind == Kind.Horn;
        if (kind == Kind.SavesWithTwo) foreach (float x in new[] { -2f, 2f }) who.Add(new Runner(world, new RoomSpot(World.Hall, new Vector3(x, 0f, 4f))));
        HunterPrey[] Prey()
        {
            var prey = new HunterPrey[4];
            for (int i = 0; i < who.Count; i++) prey[i] = who[i].Prey;
            return prey;
        }
        var him = new HunterRules(world, new HunterState(), World.Bedroom, World.HomePort, chance.Next());
        him.Took = body => (who[body].IsCaught, who[body].IsTied) = (true, true);
        him.Begin(Prey());
        // Somewhere in the night.
        float left = kind == Kind.Later ? 0f : 20f + 270f * (float)chance.NextDouble(), rate = left / Fuse;
        if (kind != Kind.Later) for (float t = 0f; t < 300f - left; t += Delta) him.Step(Delta, 0.3f, new HunterPrey[4]);
        var spot = new RoomSpot(World.Hall, Door);
        him.Step(Delta, 1f - left / 300f, Prey());
        him.Call(spot, 1f - left / 300f);
        (nearest, time) = (1e9f, 0f);
        float untied = 0f;
        bool wasDemon = false;
        for (float t = 0f; t < 90f; t += Delta)
        {
            left = Math.Max(0f, left - rate * Delta);
            if (left == 0f && !wasDemon) him.Call(spot, 1f);
            wasDemon = left == 0f;
            bool isOpen = kind == Kind.Later || t >= Fuse;
            // The horn, as soon as he is near; also at the bed.
            if (hasHorn && who[0].At.Room == him.State.At.Room && (who[0].At.At - him.State.At.At).magnitude < 7f) { hasHorn = false; him.Scare(15f); }
            for (int i = 0; i < who.Count; i++)
            {
                Runner one = who[i];
                one.Speed = 0f;
                bool isHeld = him.State.Mood == HunterMood.Drags && him.State.Prey == i;
                one.WasHeld |= isHeld;
                if (one.IsTied || one.IsOut || isHeld) continue;
                if (kind >= Kind.Saves && i == 0 && who[1].IsTied && !who[1].WasHeld)
                {
                    if (one.At.Room == World.Bedroom && one.To(World.Bedroom, Bed + new Vector3(0f, 0f, -0.8f), Runs, Delta)) { one.Speed = 0f; if ((untied += Delta) >= 3f) who[1].IsTied = false; }
                    else if (isOpen && one.At.Room != World.Bedroom) one.To(World.Bedroom, Bed, Runs, Delta);
                    continue;
                }
                // The bang makes whoever is near stumble for a second.
                if (!isOpen || kind != Kind.Later && t < Fuse + 1f) continue;
                if (one.To(World.Hall, Door, Runs, Delta) && one.At.Room == World.Hall && (untilOut(one) <= 0f)) one.IsOut = true;
            }
            him.Step(Delta, 1f - left / 300f, Prey());
            foreach (Runner one in who) if (!one.IsTied && !one.IsOut && one.At.Room == him.State.At.Room) nearest = Mathf.Min(nearest, (one.At.At - him.State.At.At).magnitude);
            time = Mathf.Max(0f, t - Fuse);
            if (who.TrueForAll(w => w.IsOut || w.IsTied && !(kind >= Kind.Saves && w == who[1] && !who[0].WasHeld))) break;
        }
        extra.Clear();
        return who.ToArray();
    }

    // The last two metres through the doorway.
    static readonly Dictionary<Runner, float> extra = new Dictionary<Runner, float>();
    static float untilOut(Runner one)
    {
        extra[one] = extra.GetValueOrDefault(one, (Exit + 0.7f) / Runs) - Delta;
        return extra[one];
    }
}
