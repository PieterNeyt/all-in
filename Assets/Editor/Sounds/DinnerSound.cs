using UnityEngine;
using static SoundKit;

// What you hear through the big black doors: a full table that talks with its mouth full, and never a word you can follow.
public static class DinnerSound
{
    const float Loop = 24f;

    static readonly string[] Talk = { "And how was the arm, dear. Very tender.", "More of the usual, please.", "He was such a quiet guest.", "Do pass me the salt.", "We never leave before the soup." };
    static readonly Speaker[] Guests = { Speaker.Guest, Speaker.Host, Speaker.Driver, Speaker.Nerd };

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Dinner murmur", 0.03f, Murmur, AudioClipLoadType.CompressedInMemory);
        return batch.Report;
    }

    static Track Murmur()
    {
        var loop = new Track(Loop);
        Happen(loop, 2.2f, 0.5f, 0.5f, things =>
        {
            int which = 0;
            for (float at = 0f; at < Loop; at += R(0.7f, 1.6f), which++)
            {
                float[] said = Babble.Say(new Line { Who = Guests[which % Guests.Length], Text = Talk[which % Talk.Length] }, 100 + which);
                things.Add(at, Through(said, R(420f, 620f)), R(0.35f, 0.8f), R(-0.5f, 0.5f));
            }
            for (float at = 0.4f; at < Loop; at += R(0.5f, 2.6f))
            {
                float[] clink = Empty(0.5f);
                Ring(clink, 0f, R(1500f, 2600f), R(14f, 26f), 1f);
                things.Add(at, Through(clink, 1500f), R(0.05f, 0.16f), R(-0.6f, 0.6f));
            }
        });
        return loop;
    }

    // Five centimetres of oak.
    static float[] Through(float[] sound, float tone)
    {
        Filter first = new Filter(), second = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            first.Pass(sound[i], tone, 0.7f);
            second.Pass(first.Low, tone, 0.7f);
            sound[i] = second.Low;
        }
        return sound;
    }
}
