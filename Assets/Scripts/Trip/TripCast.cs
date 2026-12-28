using System.Collections.Generic;
using UnityEngine;

// Who plays in an act: friends that you see now, and in every place that stays open one that is not there.
public static class TripCast
{
    const float Near = 6.5f;

    public static Speaker Me(Tripping trip) => TripPlace.You(trip).Who;

    static bool Has(List<TripDouble> cast, Speaker who) => cast.Exists(d => d.Who == who);

    static float FromMiddle(Transform eye, TripFriend friend) => Vector3.Angle(eye.forward, friend.Head.position - eye.position);

    // The first is the one you look at most.
    public static List<TripDouble> Choose(Tripping trip, int many)
    {
        Transform eye = trip.View.transform;
        var cast = new List<TripDouble>();
        List<TripFriend> seen = trip.Friends.FindAll(f => f.Root.gameObject.activeInHierarchy && TripPlace.IsSeen(eye, f.Head.position, Near));
        seen.Sort((a, b) => FromMiddle(eye, a).CompareTo(FromMiddle(eye, b)));
        for (int i = 0; i < seen.Count && i < many; i++) cast.Add(new TripDouble(seen[i].Who, seen[i]));
        // First whoever is not here at all, then whoever is here out of sight.
        for (int i = 0; cast.Count < many; i++)
        {
            var who = (Speaker)((trip.Seed + i) % Crew.Most);
            TripFriend here = trip.Friends.Find(f => f.Who == who && f.Root.gameObject.activeInHierarchy);
            if (who == Me(trip) || Has(cast, who) || here != null && i < Crew.Most) continue;
            cast.Add(new TripDouble(who));
            if (here != null) cast[cast.Count - 1].Hide(here);
        }
        return cast;
    }

    public static Light Lamp(Transform parent, Color color, float reach)
    {
        var lamp = new GameObject("Trip lamp").AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, color, reach, 0f, LightShadows.None);
        return lamp;
    }

    public static void Remove(Object thing)
    {
        if (Application.isPlaying) Object.Destroy(thing);
        else Object.DestroyImmediate(thing);
    }

    // From 0 to 1 between two moments, without a jerk.
    public static float Ease(float at, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));

    // From 0 past 1 and back, like something with weight that stops.
    public static float Snap(float at, float from, float length)
    {
        float t = (at - from) / length;
        return t <= 0f ? 0f : 1f - Mathf.Exp(-5f * t) * Mathf.Cos(7.5f * t);
    }
}
