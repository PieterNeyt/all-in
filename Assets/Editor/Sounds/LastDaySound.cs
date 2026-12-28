using UnityEngine;
using static SoundKit;

// The house on the last day: two low tones that rub against each other, wind in a long throat, and iron that bends far below.
public static class LastDaySound
{
    // Whole beats of both tones fit in it.
    const float Loop = 24f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Last day drone", 0.05f, Drone);
        return batch.Report;
    }

    static Track Drone()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter deep = new Filter(), throat = new Filter();
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, 0.7f + 2.6f * ear);
                deep.Pass(noise, 62f + 30f * gust, 2.2f);
                throat.Pass(noise, 205f + 130f * gust, 9f);
                float low = Mathf.Sin(at * Circle * 41f) + 0.8f * Mathf.Sin(at * Circle * 43.5f + ear) + 0.35f * Mathf.Sin(at * Circle * 58f + 2f * ear);
                return low * 0.06f * (0.6f + 0.4f * gust) + deep.Band * 0.2f + throat.Band * 0.07f * gust;
            };
        });
        Happen(loop, 4f, 0.25f, 0.9f, things =>
        {
            foreach ((float at, float tone, float side) in new[] { (2.2f, 74f, -0.5f), (8.9f, 61f, 0.6f), (15.4f, 88f, 0.2f), (20.1f, 55f, -0.7f) })
            {
                float[] iron = Empty(3f);
                Rub(iron, 0f, 2.4f, new[] { (tone * 2f, 16f, 1f), (tone * 5.1f, 22f, 0.5f), (tone * 8.7f, 24f, 0.25f) }, t => (7f + 9f * t, Hump(t)), 1f, 0.5f);
                things.Add(at, iron, 0.3f, side);
            }
        });
        return loop;
    }
}
