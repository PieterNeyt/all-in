using System.Collections.Generic;
using UnityEngine;

// Hands the acts of one trip to Tripping, in their order.
public class TripPlan : MonoBehaviour
{
    public Tripping Trip;
    // By TripWhat. Only the scene to try a trip may miss one.
    public TripAct[] Acts;

    public void Begin(uint seed, List<TripTurn> turns, float at)
    {
        TripKind kind = TripRules.KindOf(turns[0].What);
        turns = turns.FindAll(t => Acts[(int)t.What] != null);
        Trip.Parts = turns.ConvertAll(t => new Tripping.Part { Act = Acts[(int)t.What], From = t.From, Length = t.Length }).ToArray();
        Trip.Begin(seed, kind);
        Trip.GoTo(at);
    }

    public void Stop()
    {
        if (Trip.IsOn) Trip.Stop();
    }

    // Everybody else who plays, also who is in another room now.
    public void Fill(Crew crew)
    {
        Trip.Friends.Clear();
        foreach (int body in crew.Playing)
        {
            if (body == crew.Me) continue;
            int who = body;
            Walker walker = crew.Bodies[body].GetComponentInChildren<Walker>(true);
            Trip.Friends.Add(new TripFriend { Who = (Speaker)body, Root = walker.transform, Body = walker.Body, Head = walker.Head, Voice = () => crew.Loudness(who) });
        }
    }
}
