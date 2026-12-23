using System;
using System.Collections.Generic;
using UnityEngine;

public static class CarrySim
{
    public static void Run()
    {
        var state = new CarryState();
        for (int i = 0; i < 4; i++) state.Things.Add(new CarryThing());
        var rules = new CarryRules(state);
        Sim.Is(rules.Take(0, 0) && !rules.Take(0, 1) && !rules.Take(1, 0), "one thing in the hand, and nobody takes it out of it");
        Sim.Is(rules.Take(1, 1) && rules.Take(1, 2) && state.Things[2].Where == CarryWhere.Case && !rules.Take(1, 3), "the nerd has room for two");
        Sim.Is(!rules.Give(0), "not to somebody who is full");
        Sim.Is(rules.Swap(1) && state.Things[2].Where == CarryWhere.Hand && state.Things[1].Where == CarryWhere.Case && !rules.Swap(0), "only he has a suitcase");
        Sim.Is(rules.PutDown(1, 3, new Vector3(1f, 2f, 3f), 40f) && state.Things[2].Room == 3 && !rules.PutDown(1, 3, Vector3.zero, 0f), "put down once");
        Sim.Is(rules.Give(0) && state.Things[0].Body == 1 && rules.In(0, CarryWhere.Hand) < 0, "handed over");
        Sim.Is(rules.Throw(1, new List<CarryLeg> { new CarryLeg() }) && state.Things[0].Throws == 1 && rules.Catch(0, 0) && !rules.Catch(0, 1), "thrown and caught, once");
        Sim.Is(rules.Swap(1) && state.Things[1].Where == CarryWhere.Hand, "out of the suitcase with an empty hand");

        var chance = new System.Random(4);
        float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();
        for (int i = 0; i < 4000; i++)
        {
            float size = Between(0.03f, 0.2f);
            Vector3 from = new Vector3(Between(-4f, 4f), Between(0.4f, 2.4f), Between(-4f, 4f)), speed = new Vector3(Between(-9f, 9f), Between(-4f, 9f), Between(-9f, 9f));
            List<CarryLeg> legs = CarryRules.Path(from, speed, size, Room);
            Vector3 rest = legs[legs.Count - 1].From;
            Sim.Is(Mathf.Abs(rest.y - size) < 0.02f, $"it lies on the floor, not at {rest.y} with {size}");
            Sim.Is(CarryRules.Lasts(legs) < 5.1f, "a throw ends");
            Vector3 before = from;
            for (float t = 0f; t < CarryRules.Lasts(legs) + 0.1f; t += 0.01f)
            {
                Vector3 now = CarryRules.Where(legs, t).place;
                Sim.Is(Mathf.Abs(now.x) < 5.01f && Mathf.Abs(now.z) < 5.01f && now.y > -0.01f, "it stays in the room");
                Sim.Is((now - before).magnitude < 0.65f, "it does not jump");
                before = now;
            }
        }

        float Until(float speed, float turn)
        {
            var wobble = new Wobble();
            wobble.Begin();
            for (float t = 0f; t < 60f; t += 0.02f)
            {
                wobble.Go(speed, turn, false, 0.02f);
                if (wobble.Now >= 1f) return t;
            }
            return 60f;
        }
        Console.WriteLine($"On the shoulders: running {Until(4.3f, 0f):0.0} s, spinning {Until(0f, 300f):0.0} s, walking {Until(2.3f, 0f):0} s");
        Sim.Is(Until(2.3f, 60f) == 60f && Until(4.3f, 0f) > 2f && Until(4.3f, 0f) < 6f, "walking is safe, running is not");
        for (float t = 0f; t < 100f; t += 0.01f) Sim.Is(Mathf.Abs(Wobble.Sway(1f, t)) <= 1f, "sways within reason");
    }

    // Ten by ten metres, without a ceiling.
    static bool Room(Vector3 from, Vector3 to, out Vector3 place, out Vector3 normal)
    {
        (place, normal) = (to, Vector3.up);
        float nearest = 1f;
        foreach (Vector3 up in new[] { Vector3.up, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
        {
            float off = up == Vector3.up ? 0f : 5f, a = Vector3.Dot(from, up) + off, b = Vector3.Dot(to, up) + off;
            if (a < 0f || b >= 0f || a / (a - b) > nearest) continue;
            (nearest, normal) = (a / (a - b), up);
        }
        place = Vector3.Lerp(from, to, nearest);
        return nearest < 1f;
    }
}
