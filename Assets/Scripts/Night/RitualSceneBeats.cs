using System.Collections.Generic;
using UnityEngine;

// When what happens in the scene of the return, in seconds since it began, and how every joint comes loose and back.
public static class RitualSceneBeats
{
    public const float Heartbeat = 0.85f, First = 1.6f, Second = 2.02f, Lifts = 2.4f, Up = 4.2f, Loose = 4.9f, Held = 7.2f, Heals = 7.55f, Spine = 9.83f, Neck = 10.27f, Bursts = 10.35f, Drops = 11f, Slams = 11.18f, Eyes = 11.85f, Gasps = 11.95f, Gasped = 12.15f, Sits = 12.7f, Crouches = 13.2f, Stands = 13.7f, Ends = 14f;
    // Corner after corner the runes catch fire, and jar after jar bursts.
    public const float Ignites = 0.5f, IgniteEvery = 0.24f, FirstJar = 3.3f, JarEvery = 0.17f;
    public const int Bones = 6, Corners = 6, Jars = 9;
    const float SpineOut = 6.1f, SpineOuts = 0.13f, SpineBacks = 0.07f;

    // One joint. Off is in metres of a tall body and Twist in degrees, both in its parent; it goes out in about Long seconds and shoots back at Back.
    public readonly struct Break
    {
        public readonly string Joint;
        public readonly float Out, Long, Back;
        public readonly Vector3 Off, Twist;

        public Break(string joint, float outAt, float lasts, float back, Vector3 off, Vector3 twist) => (Joint, Out, Long, Back, Off, Twist) = (joint, outAt, lasts, back, off, twist);

        // 0 in its place, 1 out of it, a little past both when it gets there.
        public float At(float t) => t >= Slams ? 0f : TripCast.Snap(t, Out, Long) * (1f - TripCast.Snap(t, Back, 0.2f));

        // Degrees, of something that just hit home.
        public float Shiver(float t) => t < Back ? 0f : 4f * Mathf.Exp(-8f * (t - Back)) * Mathf.Sin(50f * (t - Back));
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // From the top of a limb downwards, because a joint takes along what hangs under it.
    public static readonly Break[] Breaks =
    {
        new Break("Upper arm L", 4.9f, 0.6f, 9.05f, V(-0.12f, 0.03f, -0.05f), V(20f, 95f, -80f)),
        new Break("Lower arm L", 6.15f, 0.5f, 8.32f, V(0f, -0.1f, -0.03f), V(118f, 40f, 0f)),
        new Break("Hand L", 6.8f, 0.4f, 9.58f, V(0f, -0.05f, 0f), V(-100f, 120f, 0f)),
        new Break("Upper arm R", 6.45f, 0.6f, 9.66f, V(0.13f, 0.02f, -0.06f), V(128f, -60f, 25f)),
        new Break("Lower arm R", 5.45f, 0.5f, 7.97f, V(0.04f, -0.12f, 0f), V(96f, 0f, 60f)),
        new Break("Hand R", 6.9f, 0.4f, 9.36f, V(0f, -0.05f, 0f), V(85f, -140f, 0f)),
        new Break("Upper leg L", 5.7f, 0.7f, 8.61f, V(-0.06f, -0.11f, 0f), V(-15f, 165f, -36f)),
        new Break("Lower leg L", 6.6f, 0.5f, 9.48f, V(0f, -0.1f, 0.02f), V(-105f, 0f, -20f)),
        new Break("Foot L", 7f, 0.4f, 9.22f, V(0f, -0.05f, 0f), V(0f, 165f, 0f)),
        new Break("Upper leg R", 6.3f, 0.7f, 9.73f, V(0.08f, -0.09f, 0.03f), V(-70f, -115f, 40f)),
        new Break("Lower leg R", 5.18f, 0.5f, Heals, V(0.04f, -0.13f, 0f), V(-72f, 90f, 0f)),
        new Break("Foot R", 7.1f, 0.4f, 8.85f, V(0f, -0.05f, 0f), V(55f, 150f, 0f)),
        new Break("Head", 5.9f, 1.3f, Neck, V(0.02f, 0.08f, -0.02f), V(-8f, 168f, 12f)),
    };

    // How far a piece of the spine sticks out of his back; 0 is the lowest one.
    public static float SpineAt(int i, float t) => t >= Slams ? 0f : TripCast.Snap(t, SpineOut + i * SpineOuts, 0.5f) * (1f - TripCast.Snap(t, Spine + i * SpineBacks, 0.16f));

    // How crooked the trunk is: every piece that goes back takes a part of it away.
    public static float Crooked(float t)
    {
        float all = 0f;
        for (int i = 0; i < Bones; i++) all += SpineAt(i, t);
        return all / Bones;
    }

    static float Pull(float t, float at) => Mathf.Sin(Mathf.Clamp01((t - at) / 0.36f) * Mathf.PI);

    // From 0 on the floor to 1 in the air.
    public static float Height(float t)
    {
        if (t < Lifts) return 0.05f * Pull(t, First) + 0.1f * Pull(t, Second);
        if (t < Drops) return FilmTrack.Rise(t, Lifts, Up - Lifts);
        float fall = Mathf.Clamp01((t - Drops) / (Slams - Drops));
        return 1f - fall * fall;
    }

    // How far the whole of him has turned around, in degrees: slowly up, faster while he is taken apart, and right again at the end.
    static readonly float[] Turning = { Lifts, 0f, Up, 50f, Held, 170f, Heals, 190f, Bursts, 360f };
    public static float Turned(float t) => FilmTrack.At(Turning, t);

    public static float Ignited(int corner, float t) => Mathf.Clamp01((t - Ignites - corner * IgniteEvery) / 0.55f);

    // One slow soft beat of his heart, from 0 to 1. Never faster than once a second, so the light never flickers.
    public static float Heart(float t) => 0.5f - 0.5f * Mathf.Cos(t / HeartEvery * 2f * Mathf.PI);
    const float HeartEvery = 1.15f;

    // What the view feels of every bone that goes home, and of the floor.
    public static float Knock(float t)
    {
        float all = t < Slams ? 0f : 1.3f * Mathf.Exp(-6f * (t - Slams)) * Mathf.Sin(34f * (t - Slams));
        if (t >= Bursts) all += 1.5f * Mathf.Exp(-3.5f * (t - Bursts)) * Mathf.Sin(29f * (t - Bursts));
        foreach (Break one in Breaks) if (t >= one.Back) all += 0.35f * Mathf.Exp(-9f * (t - one.Back)) * Mathf.Sin(38f * (t - one.Back));
        return all;
    }

    // ---- What is heard

    public readonly struct Sound
    {
        public readonly float At, Loud, Pitch;
        public readonly string Name;
        public Sound(float at, string name, float loud, float pitch = 1f) => (At, Name, Loud, Pitch) = (at, name, loud, pitch);
    }

    static readonly string[] Outs = { "Turn arm", "Turn stretch", "Turn twitch", "Turn neck", "Turn ribs", "Turn twitch", "Turn arm", "Turn fingers", "Turn twitch", "Turn ribs", "Turn neck", "Turn twitch", "Turn stretch" };

    // In the order of time.
    public static readonly Sound[] Sounds = MakeSounds();

    static Sound[] MakeSounds()
    {
        var all = new List<Sound>
        {
            new Sound(0f, "Ritual candles", 0.8f), new Sound(Heartbeat, "Trip heart", 1f, 0.7f), new Sound(First, "Turn twitch", 0.7f, 0.8f), new Sound(Second, "Turn ribs", 0.8f, 0.85f),
            new Sound(Lifts, "Ritual lift", 1f), new Sound(Lifts, "Turn drone", 0.5f), new Sound(Lifts + 0.4f, "Glass trembles", 0.8f), new Sound(FirstJar - 0.3f, "Glass trembles", 0.9f, 1.15f),
            new Sound(Loose - 0.4f, "Ritual choir", 0.9f), new Sound(Loose - 0.4f, "Ritual bass", 1f), new Sound(Loose, "Ritual ghosts", 0.9f), new Sound(Loose, "Trip giant breathes", 1f, 0.6f), new Sound(Loose + 0.7f, "Whispers behind", 0.7f, 0.8f), new Sound(Held - 0.1f, "Trip huge wood", 0.8f, 0.7f), new Sound(Held + 0.6f, "Trip tiny voices", 0.9f, 0.62f),
            new Sound(Bursts, "Ritual pillar", 1f), new Sound(Bursts + 0.05f, "Ritual wave", 1f),
            new Sound(Slams, "Ritual slam", 1f), new Sound(Gasps, "Ritual gasp", 1f), new Sound(Gasped + 1.3f, "Breathing close", 0.7f), new Sound(12.6f, "Ritual rune", 0.3f, 1.3f),
        };
        for (int i = 0; i < Corners; i++) all.Add(new Sound(Ignites + i * IgniteEvery, "Ritual rune", 0.8f, 0.85f + 0.06f * i));
        for (int i = 0; i < Jars; i++) all.Add(new Sound(FirstJar + i * JarEvery, "Ritual jar", 0.8f, 0.92f + 0.05f * (i % 4)));
        for (float at = 5.2f; at < Bursts; at += HeartEvery) all.Add(new Sound(at, "Trip heart", 0.7f, 0.8f));
        for (int i = 0; i < Breaks.Length; i++)
        {
            all.Add(new Sound(Breaks[i].Out, Outs[i], 0.75f, 0.9f));
            // Higher and tighter, the faster they go. The neck is the last one and has its own.
            float late = Mathf.InverseLerp(Heals, Neck, Breaks[i].Back);
            all.Add(Breaks[i].Back == Neck ? new Sound(Neck, "Ritual neck", 1f) : new Sound(Breaks[i].Back, "Ritual crack", 1f, Mathf.Lerp(0.85f, 1.2f, late)));
        }
        all.Add(new Sound(Spine, "Ritual spine", 1f));
        all.Sort((a, b) => a.At.CompareTo(b.At));
        return all.ToArray();
    }
}
