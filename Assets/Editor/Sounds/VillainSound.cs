using UnityEngine;
using static SoundKit;

// The game after dinner: a throne over stone, the laugh of the host, the door, the armours that rattle along and Pip who shrieks.
public static class VillainSound
{
    // The three resonances of "eh" behind a hand and of a wide open "ah".
    static readonly Vector3 Held = new Vector3(480f, 1500f, 2400f), Open = new Vector3(760f, 1130f, 2500f);

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Short("Host laughs", 0.92f, () => InRoom(Laugh(DinnerLaugh.All, 0, DinnerLaugh.All.Length - 1), DinnerLaugh.Length + 4f, 3.2f, 0.42f));
        batch.Short("Host behind the door once", 0.5f, () => InRoom(Behind(1, 520f), 3f, 2.4f, 0.3f));
        batch.Short("Host behind the door twice", 0.65f, () => InRoom(Behind(2, 760f), 5f, 2.4f, 0.3f));
        batch.Short("Host behind the door again", 0.85f, () => InRoom(Behind(3, 1150f), 8f, 2.8f, 0.36f));
        batch.Short("Hall door slams", 0.96f, () => InRoom(Slam(), 6f, 4.2f, 0.5f));
        batch.Short("Throne scrapes", 0.6f, () => InRoom(Scrape(), 3.4f, 2.4f, 0.35f));
        batch.Short("Armours rattle", 0.42f, () => InRoom(Rattle(), 2.2f, 2f, 0.3f));
        batch.Short("Pip shrieks", 0.6f, () => InRoom(Shriek(), 2.2f, 2.2f, 0.35f));
        return batch.Report;
    }

    // The same throat as in Babble, but nobody holds him back: the louder the sharper, and a second one an octave below him.
    public static float[] Laugh(DinnerLaugh.Ha[] all, int from, int to)
    {
        float start = all[from].At;
        float[] sound = Empty(all[to].At + all[to].Length - start + 0.07f);
        foreach (DinnerLaugh.Ha ha in all[from..(to + 1)])
        {
            Filter one = new Filter(), two = new Filter(), three = new Filter(), breath = new Filter();
            float phase = R(0f, 1f), low = R(0f, 1f), edge = Mathf.Lerp(1.7f, 6f, ha.Loud), flat = 1f / (edge + 1f), rough = 0.6f * ha.Loud * ha.Loud;
            Vector3 mouth = Vector3.Lerp(Held, Open, ha.Loud * 1.3f) * 0.94f;
            int first = (int)((ha.At - start) * Rate), count = (int)((ha.Length + 0.05f) * Rate);
            for (int i = 0; i < count && first + i < sound.Length; i++)
            {
                float at = i / (float)Rate, t = at / ha.Length, noise = R(-1f, 1f);
                // Every ha falls; the long one climbs first and shivers.
                float slide = ha.Length > 0.7f ? Mathf.Lerp(0.8f, 1.12f, Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI)) * (1f + 0.035f * Mathf.Sin(at * Circle * 6.5f)) : Mathf.Lerp(1.08f, 0.8f, t);
                phase = (phase + ha.Pitch * slide / Rate) % 1f;
                low = (low + ha.Pitch * slide * 0.503f / Rate) % 1f;
                float buzz = (Mathf.Pow(1f - phase, edge) - flat) * 2f + (0.3f + 0.7f * ha.Loud) * (Mathf.Pow(1f - low, 4f) - 0.2f) * 2f;
                buzz *= 1f - rough * (0.5f + 0.5f * Mathf.Sin(at * Circle * 33f));
                float voiced = Mathf.Clamp01((at - 0.02f) / 0.018f) * Mathf.Clamp01((ha.Length + 0.03f - at) / 0.05f), air = Mathf.Clamp01(at / 0.006f) * Mathf.Exp(-at * 34f);
                float source = buzz * voiced + noise * (0.7f * air + 0.12f * voiced);
                one.Pass(source, mouth.x, 6f);
                two.Pass(source, mouth.y, 8f);
                three.Pass(source, mouth.z, 9f);
                breath.Pass(noise * air, 1900f, 1f);
                float said = one.Band + two.Band * 0.75f + three.Band * 0.4f + source * 0.12f + breath.Band * 0.35f;
                sound[first + i] += (float)System.Math.Tanh(said * (0.8f + 1.6f * ha.Loud)) * ha.Loud;
            }
        }
        // All the air of the hall goes in before the big one.
        if (all == DinnerLaugh.All && all[to].At > DinnerLaugh.Gasps) Hiss(sound, DinnerLaugh.Gasps - start, 0.4f, t => (Mathf.Lerp(900f, 2600f, t), 1.6f, 0.5f * t * Mathf.Clamp01((1f - t) * 12f)));
        return sound;
    }

    // Through the door: the first time two knocks and a chuckle, later he does not bother to knock. The closer he stands the clearer.
    static float[] Behind(int mistakes, float tone)
    {
        (int first, int last, float length) = DinnerLaugh.Behind(mistakes);
        float[] laugh = Laugh(DinnerLaugh.All, first, last), sound = Empty(length + 0.1f);
        int late = mistakes == 1 ? (int)(DinnerLaugh.Knocks * Rate) : 0;
        Filter one = new Filter(), two = new Filter();
        for (int i = 0; i < laugh.Length && i + late < sound.Length; i++)
        {
            one.Pass(laugh[i], tone, 0.7f);
            two.Pass(one.Low, tone, 0.7f);
            sound[i + late] = two.Low;
        }
        if (mistakes == 1) foreach (float at in new[] { 0f, 0.22f }) Thud(sound, at, 118f, 24f, 0.12f);
        return sound;
    }

    // Half a ton of oak: the air it pushes, the blow, everything of iron on it, and the walls that answer.
    static float[] Slam()
    {
        float[] sound = Empty(2.6f);
        const float hits = 0.02f;
        Thud(sound, hits, 38f, 4.5f, 1.4f);
        Thud(sound, hits, 71f, 7f, 1.2f);
        Thud(sound, hits + 0.008f, 133f, 13f, 0.8f);
        Burst(sound, hits, 2400f, 0.6f, 55f, 1.3f);
        Iron(sound, hits + 0.004f, 620f, 11f, 0.5f);
        Iron(sound, hits + 0.05f, 940f, 17f, 0.28f);
        // It jumps in its frame once more.
        Thud(sound, hits + 0.17f, 82f, 14f, 0.5f);
        Iron(sound, hits + 0.18f, 1180f, 24f, 0.18f);
        for (int i = 0; i < 26; i++) Burst(sound, 0.35f + 1.7f * Mathf.Pow(R(0f, 1f), 1.5f), R(700f, 2600f), 3f, R(60f, 160f), R(0.03f, 0.12f));
        return sound;
    }

    static float[] Scrape()
    {
        float[] sound = Empty(1.9f);
        Drag(sound, 0f, 1.1f, 96f, 0.5f, t => Hump(Mathf.Pow(t, 0.7f)), 1.2f);
        Rub(sound, 0.05f, 1f, Plank, t => (24f + 60f * t, Hump(t)), 0.62f, 0.5f);
        Thud(sound, 1.12f, 88f, 16f, 0.5f);
        return sound;
    }

    static float[] Rattle()
    {
        float[] sound = Empty(1.1f);
        for (float at = 0f; at < 0.8f; at += R(0.03f, 0.08f)) Iron(sound, at, R(820f, 1700f), R(30f, 60f), R(0.15f, 0.5f) * (1f - at * 0.8f));
        return sound;
    }

    // Up, over the top, and a hiccup.
    static float[] Shriek()
    {
        float[] sound = Empty(1.05f);
        foreach ((float at, float length, float from, float to, float loud) in new[] { (0f, 0.62f, 620f, 1080f, 1f), (0.78f, 0.12f, 760f, 900f, 0.45f) })
        {
            Filter one = new Filter(), two = new Filter();
            float phase = 0f;
            int first = (int)(at * Rate), count = (int)(length * Rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                phase = (phase + Mathf.Lerp(from, to, Mathf.Sin(Mathf.Min(1f, t * 1.4f) * Mathf.PI * 0.5f)) * (1f + 0.03f * Mathf.Sin(t * length * Circle * 11f)) / Rate) % 1f;
                float source = (Mathf.Pow(1f - phase, 2.2f) - 0.31f) * 2f * Mathf.Clamp01(t * 25f) * Mathf.Clamp01((1f - t) * 9f) + R(-0.06f, 0.06f);
                one.Pass(source, 1050f, 3f);
                two.Pass(source, 2700f, 5f);
                sound[first + i] += (one.Band + two.Band * 0.6f) * loud;
            }
        }
        return sound;
    }
}
