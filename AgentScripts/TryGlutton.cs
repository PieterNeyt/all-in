using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The room of the Glutton: often there, never again when he had them inside, except when they left something with him. In the scene Night.
// bash AgentScripts/trial.sh Night TryGlutton TryGlutton.Run '[60]' 80
public static class TryGlutton
{
    public static async Task<string> Run(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!NightHands.IsPlaying) { if (Time.realtimeSinceStartup > until) return "GLUTTON NOT OK: the night does not begin"; await Task.Yield(); }
        int before = Count(false, false), after = Count(true, false), left = Count(true, true);
        return $"GLUTTON {(before > 0 && after == 0 && left == Nights ? "OK" : "NOT OK")}: in {before} of {Nights} nights before, {after} after it, {left} when something of them lies there";
    }

    const int Nights = 60;

    static int Count(bool hasHad, bool isKept)
    {
        int there = 0;
        for (int i = 0; i < Nights; i++)
        {
            var stays = new bool[NightRing.Most];
            stays[NightRing.Glutton] = isKept;
            var night = new NightState { Seed = (uint)(i * 7919 + 13), Opened = NightHands.State.Opened, HasEnteredThrone = true, HasGluttonHad = hasHad, Since = new int[NightRing.Most], Stays = stays };
            if (House.Now.Deal(night, 3 + i % 8).cast[NightRing.Glutton]) there++;
        }
        return there;
    }
}
