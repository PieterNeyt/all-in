using UnityEngine;

// How every friend sounds at every second of the trip, only on the computer of whoever trips. What is sent, and what the demon hears, stays as it is.
public static class TripVoices
{
    struct Sound
    {
        public float Pitch, Low, Waver, Throat, Back, Tiny, Loud;

        public static Sound Between(Sound a, Sound b, float t) => new Sound
        {
            Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t), Low = Mathf.Lerp(a.Low, b.Low, t), Waver = Mathf.Lerp(a.Waver, b.Waver, t), Throat = Mathf.Lerp(a.Throat, b.Throat, t),
            Back = Mathf.Lerp(a.Back, b.Back, t), Tiny = Mathf.Lerp(a.Tiny, b.Tiny, t), Loud = Mathf.Lerp(a.Loud, b.Loud, t)
        };
    }

    static readonly Sound
        Plain = new Sound { Pitch = 1f, Loud = 1f },
        Loose = new Sound { Pitch = 0.94f, Waver = 0.4f, Loud = 1f },
        Deep = new Sound { Pitch = 0.82f, Low = 0.3f, Waver = 0.5f, Loud = 1f },
        Double = new Sound { Pitch = 0.88f, Low = 0.55f, Waver = 0.4f, Loud = 1f },
        Swallowed = new Sound { Pitch = 0.85f, Low = 0.25f, Waver = 0.6f, Throat = 0.6f, Loud = 1f },
        Wrong = new Sound { Pitch = 0.8f, Low = 0.45f, Waver = 0.5f, Throat = 0.3f, Back = 0.55f, Loud = 1f },
        Doll = new Sound { Pitch = 1.18f, Waver = 0.1f, Tiny = 0.85f, Loud = 0.35f },
        Gone = new Sound { Pitch = 1f };

    // Until Leaves it is stretched over all the acts, however many there are; after that it is the finale in real seconds. In between it slides. Driver, Nerd, Tourist, Bro. Never all four at their worst: somebody can still be understood.
    static readonly (float at, Sound[] who)[] Table =
    {
        (8f, new[] { Plain, Plain, Plain, Plain }),
        (12f, new[] { Loose, Loose, Loose, Loose }),
        (16f, new[] { Loose, Loose, Loose, Loose }),
        (20f, new[] { Deep, Double, Loose, Double }),
        (29f, new[] { Double, Loose, Deep, Wrong }),
        (32f, new[] { Swallowed, Wrong, Double, Deep }),
        (40f, new[] { Deep, Wrong, Swallowed, Double }),
        (43f, new[] { Wrong, Double, Deep, Swallowed }),
        (50f, new[] { Wrong, Deep, Double, Swallowed }),
        (54f, new[] { Deep, Loose, Loose, Double }),
        (56.8f, new[] { Deep, Loose, Loose, Double }),
        (57.6f, new[] { Gone, Gone, Gone, Gone }),
        (61f, new[] { Gone, Gone, Gone, Gone }),
        (64f, new[] { Doll, Doll, Doll, Doll }),
        (85f, new[] { Doll, Doll, Doll, Doll }),
        (85.5f, new[] { Gone, Gone, Gone, Gone }),
        (87.6f, new[] { Gone, Gone, Gone, Gone }),
        (Leaves + TripRules.FinaleLong, new[] { Plain, Plain, Plain, Plain })
    };
    // From here on nobody is spared: they are far away.
    const float Leaves = 56.8f;
    // Without a finale: seconds until everybody sounds as he is again.
    const float Clears = 3f;

    // Every frame, before the sound is made.
    public static void Tell(TripVoice voice, Speaker who)
    {
        Sound now = At(who);
        (voice.Pitch, voice.Low, voice.Waver, voice.Throat, voice.Back, voice.Tiny, voice.Loud) = (now.Pitch, now.Low, now.Waver, now.Throat, now.Back, now.Tiny, now.Loud);
    }

    static Sound At(Speaker who)
    {
        Tripping trip = Tripping.Now;
        if (trip == null || !trip.IsOn || trip.Seconds <= TripRules.Quiet) return Plain;
        float since = trip.Seconds - trip.Ending, at = since < 0f ? Mathf.Lerp(Table[0].at, Leaves, Mathf.InverseLerp(TripRules.Quiet, trip.Ending, trip.Seconds)) : trip.HasFinale ? Leaves + since : Leaves;
        if (at >= Table[Table.Length - 1].at) return Plain;
        int next = 1;
        while (Table[next].at <= at) next++;
        (float from, Sound[] before) = Table[next - 1];
        (float to, Sound[] after) = Table[next];
        Sound sound = Sound.Between(before[(int)who], after[(int)who], (at - from) / (to - from));
        if (since > 0f && !trip.HasFinale) sound = Sound.Between(sound, Plain, since / Clears);
        // Whoever wants it calm gets half of it, and nothing backwards.
        if (!trip.IsCalm || since > 0f && trip.HasFinale) return sound;
        sound = Sound.Between(Plain, sound, 0.5f);
        sound.Back = 0f;
        return sound;
    }
}
