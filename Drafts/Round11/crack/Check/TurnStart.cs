using System;
using System.IO;
using UnityEngine;

public static class TurnStart
{
    // From DemonTurn.Sounds.
    static readonly (float at, string name)[] Full =
    {
        (0f, "drone"), (0.62f, "twitch 1"), (1.02f, "twitch 2"), (1.55f, "neck 1"), (1.98f, "neck 2"), (1.98f, "mask"), (2.45f, "spine"), (2.8f, "ribs"), (3.55f, "arm"), (3.8f, "stretch"), (4.42f, "fingers"),
        (5.15f, "jaw"), (5.35f, "tear"), (5.72f, "horns"), (6.42f, "fall"), (6.78f, "breath"), (7.35f, "scream"),
    };
    // Later nights: 5.10 to 5.95, and then 7.10 to 8.10.
    static readonly (float at, string name)[] Short = { (0.05f, "jaw"), (0.25f, "tear"), (0.62f, "horns"), (1.1f, "scream") };

    // The long scream and the two mixes are for the film and for listening, and are no part of the game.
    public static void Main()
    {
        Console.WriteLine(TurnSound.Make("all"));
        SoundKit.Chance = new System.Random(2512);
        Track track = SoundKit.InRoom(TurnSound.Scream(2.5f), 2.5f, 0.9f, 0.08f);
        float size = 0.88f / Peak(track);
        for (int i = 0; i < track.Length; i++) (track.Left[i], track.Right[i]) = (track.Left[i] * size, track.Right[i] * size);
        track.Save("Extra/Turn scream long.wav");
        Mix("full", Full, 8.4f, 8.1f);
        Mix("short", Short, 2.1f, 1.85f);
    }

    static float Peak(Track track)
    {
        float peak = 0f;
        for (int i = 0; i < track.Length; i++) peak = Mathf.Max(peak, Mathf.Max(Mathf.Abs(track.Left[i]), Mathf.Abs(track.Right[i])));
        return peak;
    }

    static void Mix(string name, (float at, string name)[] sounds, float length, float black)
    {
        var mix = new Track(length);
        foreach ((float at, string sound) in sounds)
        {
            byte[] file = File.ReadAllBytes($"Assets/Sounds/Turn {sound}.wav");
            for (int i = 0, first = Mathf.RoundToInt(at * Track.Rate); i < (file.Length - 44) / 4 && first + i < mix.Length; i++)
            {
                mix.Left[first + i] += BitConverter.ToInt16(file, 44 + i * 4) / 32768f;
                mix.Right[first + i] += BitConverter.ToInt16(file, 46 + i * 4) / 32768f;
            }
        }
        for (int i = 0; i < mix.Length; i++)
        {
            float left = Mathf.Clamp01((black - i / (float)Track.Rate) / 0.005f);
            (mix.Left[i], mix.Right[i]) = (mix.Left[i] * left, mix.Right[i] * left);
        }
        // Above 1 the game would clip.
        Console.WriteLine($"mix {name}: peak {Peak(mix):F2}");
        mix.Save($"Extra/Turn mix {name}.wav");
    }
}
