using System;
using System.Collections.Generic;
using UnityEngine;

public enum Speaker { Driver, Nerd, Tourist, Bro, Host, Guest, Gerald, Radio }

public enum View { Behind, Van, World }

// One camera position. The van starts at a distance on the road and keeps driving, or stands still at the end.
public struct Shot
{
    public float Start, Distance, Zoom, Speed;
    // Where it is sharp, as a share of the way to what it looks at. 0 keeps everything sharp.
    public float Focus;
    public View View;
    public Vector3 From, FromEnd, To, ToEnd;
    public bool IsParked => Speed == 0f;
}

// The words are the plan, the voices only babble along with them.
public struct Line
{
    public float Start;
    public Speaker Who;
    public string Text;
    // In the game somebody reads along; in the film everything is said to the picture.
    public bool IsRead;
    // The friends chatter, the others take their time.
    public float Length => Text.Length / (Who >= Speaker.Host ? IsRead ? 14f : 15f : IsRead ? 16f : 19.5f) + 0.15f;
    // How long the words stay on the screen, and so how long nobody else speaks.
    public float Shown => Mathf.Max(1.8f, Text.Length / 13f + 0.5f);
}

// The opening on paper: what is seen, said and heard, and when. Picture and sound both read this.
public static class Plan
{
    public const float Duration = 70.4f, RoadLength = 704f, FullSpeed = 11f;
    public const float Passing = 20f, Reading = 22.6f, Arrival = 27.3f, Courtyard = 33.5f, GateMoves = 35.8f, GateShut = 38.3f, EngineOff = 39.3f, HostSpeaks = 42.9f, LightsFail = 49f, Midnight = 50.6f;
    public const float Unload = 53.1f, Stairs = 56.2f, Leave = 60.4f, HostEnters = 64.4f, HostWaves = 66.3f, DoorsMove = 67f, DoorsShut = 68.2f;
    // The review is on the screen while it is read aloud. Whoever pays attention knows the face later.
    public const float ReviewShown = 23.2f, ReviewGone = 27f;
    const float Braking = 2.5f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static readonly Shot[] Shots =
    {
        new Shot { Start = 0f, Distance = 12f, Speed = 11f, View = View.Behind, Zoom = 46f },
        new Shot { Start = 5.6f, Distance = 112f, Speed = 11f, View = View.Van, From = V(0.05f, 1.84f, 1.78f), FromEnd = V(-0.05f, 1.82f, 1.72f), To = V(0f, 1.47f, -0.6f), Zoom = 50f, Focus = 0.6f },
        new Shot { Start = 11.7f, Distance = 200f, Speed = 11f, View = View.Van, From = V(1.45f, 1.72f, 2.45f), FromEnd = V(1.3f, 1.7f, 2.3f), To = V(0.1f, 1.53f, 0.1f), Zoom = 37f, Focus = 0.95f },
        // Outside for a moment: two shots in the van in a row look like something was cut away. They already talk before we are back inside.
        new Shot { Start = Passing, Distance = 273f, Speed = 11f, View = View.World, From = V(-1.4f, 10.5f, -227.6f), FromEnd = V(-1.2f, 10.4f, -227.4f), To = V(-23f, 11.3f, -238f), ToEnd = V(-7f, 10.4f, -225.5f), Zoom = 42f },
        new Shot { Start = Reading, Distance = 332f, Speed = 11f, View = View.Van, From = V(-0.12f, 1.8f, 1.8f), FromEnd = V(0f, 1.79f, 1.7f), To = V(0.12f, 1.5f, -0.3f), Zoom = 47f, Focus = 0.65f },
        // A small van, a large mistake.
        new Shot { Start = Arrival, Distance = 616f, Speed = 8.6f, View = View.World, From = V(-37f, 51f, -84f), FromEnd = V(2f, 68f, -128f), To = V(-47f, 46.5f, -58f), ToEnd = V(-3f, 76f, 0f), Zoom = 50f },
        new Shot { Start = Courtyard, Distance = 674f, Speed = 7f, View = View.World, From = V(-3.7f, 51.2f, -25.2f), FromEnd = V(-3.5f, 51.5f, -24.2f), To = V(0.6f, 52.6f, -46f), Zoom = 50f },
        new Shot { Start = 39.5f, View = View.Van, From = V(0f, 1.4f, -0.55f), FromEnd = V(0f, 1.44f, -0.2f), To = V(0f, 1.95f, 6.25f), Zoom = 34f, Focus = 1f },
        new Shot { Start = HostSpeaks, View = View.World, From = V(1.5f, 52f, -22.6f), FromEnd = V(1.3f, 52.05f, -22.1f), To = V(0f, 52.25f, -18.75f), Zoom = 32f, Focus = 1f },
        new Shot { Start = 46.5f, View = View.Van, From = V(0f, 1.82f, 1.8f), FromEnd = V(0.05f, 1.81f, 1.7f), To = V(0.05f, 1.47f, -0.6f), Zoom = 49f, Focus = 0.6f },
        new Shot { Start = 48.6f, View = View.World, From = V(0.5f, 52.5f, -20.9f), FromEnd = V(0.22f, 52.62f, -19.95f), To = V(0f, 52.66f, -18.7f), Zoom = 33f, Focus = 1f },
        // From the side, so everybody can be told apart: who waits on the left, the van on the right.
        new Shot { Start = Unload, View = View.World, From = V(4.5f, 51.6f, -31.4f), FromEnd = V(3.9f, 51.5f, -31.2f), To = V(-0.5f, 50.85f, -30.1f), Zoom = 45f },
        // One after the other, past the candles.
        new Shot { Start = Stairs, View = View.World, From = V(6.6f, 52.5f, -23.6f), FromEnd = V(6.2f, 53.4f, -20.8f), To = V(0f, 51.3f, -21f), ToEnd = V(0f, 52.5f, -17.6f), Zoom = 40f },
        // Up to the doors behind the last one. They shut in front of the camera, with the hall in between, and the game goes on in that hall.
        new Shot { Start = Leave, View = View.World, From = V(1.7f, 53.6f, -21.6f), FromEnd = V(-0.2f, 55f, -17f), To = V(0.1f, 54f, -13.5f), ToEnd = V(0f, 55f, -7f), Zoom = 50f },
    };

    // In the van, in the order of Speaker.
    public static readonly Vector3[] Seats = { V(-0.43f, 0f, 0.66f), V(0.43f, 0f, 0.66f), V(-0.43f, 0f, -0.64f), V(0.43f, 0f, -0.64f) };

    static Vector2 P(float x, float z) => new Vector2(x, z);

    // To the door in a row, and inside everybody finds a place of their own. The places are three steps of the stairs apart, and from where every foot comes down on the middle of a step.
    static readonly (float across, float climbs, float enters, Vector2 inside)[] Row =
    {
        (0.3f, -19.358f, -14.738f, P(1.1f, -11.6f)), (-0.25f, -20.618f, -15.998f, P(0.2f, -11.7f)), (0.25f, -21.878f, -17.258f, P(-1.05f, -11.8f)), (-0.2f, -23.138f, -18.518f, P(-0.5f, -12.1f)),
    };
    public const int LastInRow = 3;

    // Whoever is there closes up, at the end of the row that the camera is behind.
    public static int PlaceInRow(int nth, int count) => nth + Mathf.Min(2, Row.Length - count);

    public static Walk Climb(int place)
    {
        var at = Row[place];
        return new Walk { Start = Stairs, Go = Stairs - 0.6f, Speed = 0.95f, Stride = 0.84f, Path = new[] { P(at.across, at.climbs - 0.38f), P(at.across, 0f) } };
    }

    public static Walk Enter(int place)
    {
        var at = Row[place];
        Vector2 from = P(at.across, at.enters - 0.38f), door = P(at.across * 0.6f, -14.2f);
        return new Walk { Start = Leave, Go = Leave - 0.6f, Speed = 0.95f, Stride = 0.84f, Path = new[] { from, door, at.inside }, Stop = (door - from).magnitude + (at.inside - door).magnitude };
    }

    public static readonly Walk HostWalk = new Walk { Start = HostEnters, Go = HostEnters, Speed = 1.5f, Path = new[] { P(1.8f, -15.85f), P(0.7f, -14.4f), P(0.15f, -12.9f) }, Stop = 3.4f, TurnsAround = HostWaves - 0.45f };

    // The twelve steps in front of the door.
    const float Ground = 50f, FirstStep = -20.2f, Deep = 0.42f, High = 0.25f;

    public static Vector3 Tread(Vector3 point)
    {
        int step = Mathf.Clamp(Mathf.FloorToInt((point.z - FirstStep) / Deep) + 1, 0, 12);
        if (step > 0 && step < 12) point.z = FirstStep + (step - 0.5f) * Deep;
        return new Vector3(point.x, Ground + step * High, point.z);
    }

    public static float Slope(float z) => Ground + Mathf.Clamp((z - FirstStep) / Deep + 0.5f, 0f, 12f) * High;

    // The line over the edges of the steps: nothing that is carried comes below it.
    public static float Over(float z) => Slope(z + Deep / 2f);

    // From 0 to 1: whoever climbs keeps the knees bent.
    public static float OnStairs(float z) => Mathf.SmoothStep(0f, 1f, (z + 20.7f) / 0.5f) * (1f - Mathf.SmoothStep(0f, 1f, (z + 15.5f) / 0.6f));

    public static readonly string[] Names = { "THE BIG ONE", "THE NERD", "PIP THE TOURIST", "THE GYM BRO", "THE HOST", "", "GERALD", "THE RADIO" };
    public static readonly string[] Colors = { "#8fe0b8", "#f1ead2", "#ff9d7a", "#ff8fc4", "#e8d34a", "#b9b2a6", "#ffb35c", "#9fc7e8" };

    public static int ShotIndex(float at) => Mathf.Max(0, Array.FindLastIndex(Shots, s => s.Start <= at));

    public static Shot ShotAt(float at) => Shots[ShotIndex(at)];

    public static float DistanceAt(float at)
    {
        Shot shot = ShotAt(at);
        if (shot.IsParked) return RoadLength;
        float left = RoadLength - shot.Distance, brake = shot.Speed * shot.Speed / (2f * Braking), driven = (at - shot.Start) * shot.Speed;
        if (driven < left - brake) return shot.Distance + driven;
        float t = Mathf.Min(at - shot.Start - (left - brake) / shot.Speed, shot.Speed / Braking);
        return RoadLength - brake + shot.Speed * t - Braking * t * t / 2f;
    }

    // 1 is full speed.
    public static float PaceAt(float at) => ShotAt(at).IsParked ? 0f : Mathf.Clamp01((DistanceAt(at + 0.02f) - DistanceAt(at)) / 0.02f / FullSpeed);

    // 0 is open, 1 is shut. Heavy: slow at first, then it falls into the lock.
    public static float GateAt(float at)
    {
        float t = Mathf.InverseLerp(GateMoves, GateShut, at);
        return Mathf.Clamp01(t * t * 0.75f + t * 0.25f + Mathf.Sin(t * 23f) * 0.012f * (1f - t));
    }

    const string Vowels = "aeiou";

    public struct Syllable
    {
        public float At, Length;
        public int Vowel; // a, e, i, o, u
        public char Before;
        public bool IsLast, IsAsked;
    }

    // A syllable sits exactly where its letter appears in the subtitle. The voice and the mouth both follow these.
    public static List<Syllable> Syllables(Line line)
    {
        bool IsVowel(char letter) => (Vowels + "y").IndexOf(char.ToLower(letter)) >= 0;
        var all = new List<Syllable>();
        string text = line.Text;
        for (int i = 0; i < text.Length; i++)
        {
            if (!IsVowel(text[i]) || i > 0 && IsVowel(text[i - 1])) continue;
            int end = text.IndexOfAny(new[] { '.', '!', '?', ',' }, i);
            bool isLast = end >= 0 && end - i < 5;
            all.Add(new Syllable { At = i / (float)text.Length * line.Length, Vowel = Mathf.Max(0, Vowels.IndexOf(char.ToLower(text[i]) == 'y' ? 'i' : char.ToLower(text[i]))), Before = i > 0 ? char.ToLower(text[i - 1]) : ' ', IsLast = isLast, IsAsked = isLast && text[end] == '?' });
        }
        for (int i = 0; i < all.Count; i++)
        {
            Syllable now = all[i];
            now.Length = Mathf.Min(((i + 1 < all.Count ? all[i + 1].At : line.Length) - now.At) * 0.93f, now.IsLast ? 0.3f : 0.2f);
            all[i] = now;
        }
        return all;
    }

    static readonly float[] Openness = { 1f, 0.66f, 0.42f, 0.8f, 0.45f }, Roundness = { 0f, 0f, 0f, 0.75f, 1f };
    static readonly List<Syllable>[] spoken = Array.ConvertAll(DriveTalk.Lines, Manner.Syllables);

    // How far the mouth of a line is open, and how round. A moment ahead of the sound, as in life.
    public static (float open, float round) MouthAt(int line, float since) => MouthOf(spoken[line], since);

    public static (float open, float round) MouthOf(List<Syllable> syllables, float since)
    {
        float open = 0f, round = 0f;
        foreach (Syllable s in syllables)
        {
            float t = since + 0.03f - s.At, size = Mathf.SmoothStep(0f, 1f, (t + 0.03f) / 0.08f) * Mathf.SmoothStep(0f, 1f, (s.Length + 0.06f - t) / 0.1f);
            open = Mathf.Max(open, size * Openness[s.Vowel]);
            round = Mathf.Max(round, size * Roundness[s.Vowel]);
        }
        return (open, round);
    }

    // The front doors, in degrees: shut while there is no hall behind them, a crack while the host talks, wide for the guests, and then shut.
    public static float DoorsAt(float at)
    {
        float t = Mathf.InverseLerp(DoorsMove, DoorsShut, at);
        return at < EngineOff ? 0f : at < Stairs - 1f ? 14f : 88f * (1f - t * t);
    }

    // The boot falls open, with one bounce.
    public static float TailgateAt(float at)
    {
        float t = Mathf.Max(0f, (at - Unload) * Unpacking.Pace - Unpacking.Gate);
        return t < 0.4f ? 96f * t * t / 0.16f : 96f - 7f * Mathf.Abs(Mathf.Sin((t - 0.4f) * 9f)) * Mathf.Exp(-(t - 0.4f) * 5f);
    }
}
