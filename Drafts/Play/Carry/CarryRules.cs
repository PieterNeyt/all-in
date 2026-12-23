using System;
using System.Collections.Generic;
using UnityEngine;

public enum CarryWhere : byte { Lies, Hand, Case, Flies }

// A piece of a throw, from one bounce to the next.
[Serializable]
public struct CarryLeg
{
    public Vector3 From, Speed;
    public float Time;
}

// One loose thing. Where it lies is seen from its room, because rooms move.
[Serializable]
public class CarryThing
{
    public CarryWhere Where;
    // Who has it, or who threw it.
    public int Body, Room;
    public Vector3 Place;
    public float Turn;
    // Only goes up, so that a throw is shown once.
    public int Throws;
    public List<CarryLeg> Legs = new List<CarryLeg>();
}

// Everything another computer has to know. Things are in the order of the scene.
[Serializable]
public class CarryState
{
    public List<CarryThing> Things = new List<CarryThing>();
    public bool IsLifted;
    // Only goes up.
    public int Falls;
}

// What two people can do with one thing and with each other. No scene and no network, so it can be tried without Unity.
public class CarryRules
{
    public const int CaseBody = 1; // the IT nerd has the suitcase
    const float Gravity = 9.81f, Step = 1f / 60f, Longest = 5f, Bounce = 0.32f, Slide = 0.55f, Still = 0.7f;

    // Gives what is hit between two places.
    public delegate bool Cast(Vector3 from, Vector3 to, out Vector3 place, out Vector3 normal);

    public readonly CarryState Now;

    public CarryRules(CarryState now) => Now = now;

    public int In(int body, CarryWhere where) => Now.Things.FindIndex(t => t.Where == where && t.Body == body);

    bool IsEmpty(int body) => In(body, CarryWhere.Hand) < 0;

    void Put(int thing, CarryWhere where, int body) => (Now.Things[thing].Where, Now.Things[thing].Body) = (where, body);

    // With full hands the nerd still has his suitcase.
    public bool Take(int body, int thing) => Now.Things[thing].Where == CarryWhere.Lies && Receive(body, thing);

    bool Receive(int body, int thing)
    {
        if (IsEmpty(body)) Put(thing, CarryWhere.Hand, body);
        else if (body == CaseBody && In(body, CarryWhere.Case) < 0) Put(thing, CarryWhere.Case, body);
        else return false;
        return true;
    }

    public bool Give(int body)
    {
        int thing = In(body, CarryWhere.Hand);
        return thing >= 0 && Receive(1 - body, thing);
    }

    // What is in the hand goes into the suitcase, and what was in it comes out.
    public bool Swap(int body)
    {
        int hand = In(body, CarryWhere.Hand), inside = In(body, CarryWhere.Case);
        if (body != CaseBody || hand < 0 && inside < 0) return false;
        if (hand >= 0) Put(hand, CarryWhere.Case, body);
        if (inside >= 0) Put(inside, CarryWhere.Hand, body);
        return true;
    }

    public bool PutDown(int body, int room, Vector3 inRoom, float turn)
    {
        int thing = In(body, CarryWhere.Hand);
        if (thing < 0) return false;
        Lay(thing, room, inRoom, turn);
        return true;
    }

    public void Lay(int thing, int room, Vector3 inRoom, float turn)
    {
        Put(thing, CarryWhere.Lies, 0);
        (Now.Things[thing].Room, Now.Things[thing].Place, Now.Things[thing].Turn) = (room, inRoom, turn);
    }

    public bool Throw(int body, List<CarryLeg> legs)
    {
        int thing = In(body, CarryWhere.Hand);
        if (thing < 0) return false;
        Put(thing, CarryWhere.Flies, body);
        Now.Things[thing].Legs = legs;
        Now.Things[thing].Throws++;
        return true;
    }

    // Somebody with an empty hand stands in the way.
    public bool Catch(int thing, int body) => Now.Things[thing].Where == CarryWhere.Flies && IsEmpty(body) && Receive(body, thing);

    // Every bounce is known before it leaves the hand, so that both see the same one. Size is from the middle to the side.
    public static List<CarryLeg> Path(Vector3 from, Vector3 speed, float size, Cast cast)
    {
        var legs = new List<CarryLeg>();
        var leg = new CarryLeg { From = from, Speed = speed };
        for (float all = 0f; all < Longest; all += Step)
        {
            Vector3 a = At(leg, leg.Time), b = At(leg, leg.Time + Step), way = b - a;
            if (!cast(a, b + way.normalized * size, out Vector3 place, out Vector3 normal))
            {
                leg.Time += Step;
                continue;
            }
            legs.Add(leg);
            Vector3 now = leg.Speed + Vector3.down * Gravity * leg.Time, into = Vector3.Project(now, normal);
            Vector3 next = (now - into) * Slide - into * Bounce, start = place + normal * size;
            if (normal.y > 0.7f && next.magnitude < Still) return Rest(legs, start);
            leg = new CarryLeg { From = start, Speed = next };
        }
        legs.Add(leg);
        // It never came to rest, or fell through a hole somewhere: then it lies below where it was, or where it was thrown.
        Vector3 last = At(leg, leg.Time);
        foreach (Vector3 above in new[] { last, from })
            if (cast(above, above + Vector3.down * 8f, out Vector3 floor, out _)) return Rest(legs, floor + Vector3.up * size);
        return Rest(legs, from);
    }

    static List<CarryLeg> Rest(List<CarryLeg> legs, Vector3 place)
    {
        legs.Add(new CarryLeg { From = place });
        return legs;
    }

    static Vector3 At(CarryLeg leg, float t) => leg.From + leg.Speed * t + Vector3.down * (Gravity / 2f * t * t);

    public static float Lasts(List<CarryLeg> legs)
    {
        float all = 0f;
        foreach (CarryLeg leg in legs) all += leg.Time;
        return all;
    }

    // Which piece it is in, and where.
    public static (int leg, Vector3 place) Where(List<CarryLeg> legs, float t)
    {
        for (int i = 0; i < legs.Count - 1; i++)
        {
            if (t < legs[i].Time) return (i, At(legs[i], t));
            t -= legs[i].Time;
        }
        return (legs.Count - 1, legs[legs.Count - 1].From);
    }
}

// How badly somebody sits up there. From 0 to 1, and at 1 both lie on the floor.
public class Wobble
{
    public static float Safe = 2.5f, Runs = 0.14f, Turns = 0.35f, Jumps = 1.6f, Calms = 0.22f;
    const float FastTurn = 170f;

    public float Now { get; private set; }

    public void Begin() => Now = 0.12f;

    // Metres per second, degrees per second.
    public void Go(float speed, float turn, bool isInAir, float delta)
    {
        float worse = Mathf.Max(0f, speed - Safe) * Runs + (Mathf.Abs(turn) > FastTurn ? Turns : 0f) + (isInAir ? Jumps : 0f);
        Now = Mathf.Clamp01(Now + (worse > 0f ? worse : -Calms) * delta);
    }

    // From -1 to 1: first a slow dance, near the end a fast one.
    public static float Sway(float now, float time) => (Mathf.Sin(time * 1.9f) * 0.65f + Mathf.Sin(time * 4.3f + 1f) * 0.35f * now) * (0.25f + 0.75f * now);
}
