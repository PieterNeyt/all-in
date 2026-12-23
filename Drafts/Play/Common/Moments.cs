using System;
using UnityEngine;

// Something silly or frightening just happened to a player, and more than one part of the game may want to know. Only on the computer that decides.
public static class Moments
{
    public static event Action<Moment, Speaker> Happened;

    public static void Tell(Moment what, Speaker who) => Happened?.Invoke(what, who);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Happened = null;
}
