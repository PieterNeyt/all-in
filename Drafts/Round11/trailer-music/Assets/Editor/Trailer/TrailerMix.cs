using System;
using System.IO;
using System.Linq;
using UnityEngine;
using static TrailerBand;

// Puts the music of the trailer together. Loudness stands in the table in decibels, so a part that gets another length keeps its place.
public static class TrailerMix
{
    const int Rate = Track.Rate;
    static float Size(float decibel) => Mathf.Pow(10f, decibel / 20f);

    public static string Make(string timing, string path)
    {
        TrailerTable table = TrailerTable.Read(timing);
        var music = new Track(table.Length);
        foreach (TrailerTable.Part part in table.Parts)
        {
            var score = new TrailerScore(part);
            Put(music, Room(score.Dry, score.Far, 2.4f), part.Start, part.End - part.Start, part.Loud, table);
        }
        foreach (TrailerTable.Span rise in table.Rises)
        {
            float length = rise.End - rise.Start;
            Track dry = new Track(length + 2f), far = new Track(length + 2f);
            dry.Add(0f, Swallow(length), 0.6f);
            far.Add(0f, Swallow(length), 0.3f);
            Put(music, Room(dry, far, 1.6f), rise.Start, length, rise.Loud, table);
        }
        foreach (TrailerTable.Hit hit in table.Hits)
        {
            Track dry = new Track(6f), far = new Track(6f);
            Strike(hit.Kind, dry, far);
            Put(music, Room(dry, far, 2.4f), hit.At, 0.4f, hit.Loud, table);
        }
        Clean(music);
        float top = Mathf.Max(music.Left.Max(Mathf.Abs), music.Right.Max(Mathf.Abs));
        for (int i = 0; i < music.Length; i++)
        {
            // Whoever speaks is heard.
            float t = i / (float)Rate, held = 0.69f / top;
            foreach (TrailerTable.Span room in table.Rooms) held *= Mathf.Lerp(1f, Size(room.Loud), Mathf.SmoothStep(0f, 1f, (t - room.Start + 0.2f) / 0.2f) * Mathf.SmoothStep(0f, 1f, (room.End + 0.3f - t) / 0.3f));
            (music.Left[i], music.Right[i]) = (music.Left[i] * held, music.Right[i] * held);
        }
        music.Save(path);
        return $"{table.Length} s, {table.Parts.Count} parts, {table.Hits.Count} hits";
    }

    static void Strike(string kind, Track dry, Track far)
    {
        void Both(float[] sound, float loud, float side = 0f)
        {
            dry.Add(0f, sound, loud, side);
            far.Add(0f, sound, loud * 0.6f, -side);
        }
        // What was swelling is caught.
        if (kind == "stop")
        {
            Both(Boom(40f, 1.2f), 0.9f);
            Both(Instruments.Drum(33, 0.8f), 0.5f);
        }
        // Dull, somewhere under the floor.
        else if (kind == "low") Both(Boom(35f, 2.8f), 1f);
        // The weight behind the strike of the clock.
        else if (kind == "clock")
        {
            Both(Boom(33f, 3.4f), 1f);
            Both(Tower(38, 5f), 0.3f);
        }
        else if (kind == "door")
        {
            Both(Boom(42f, 1.4f), 1f);
            Both(Instruments.DoorShut(), 0.7f);
        }
        else if (kind == "cut")
        {
            Both(Instruments.Drum(31, 0.8f), 0.8f);
            Both(Boom(44f, 0.8f), 0.5f);
            Both(TrailerBand.Tick(0.7f), 0.7f);
        }
        // The four notes of the tune, all at once and as low as they go.
        else if (kind == "name")
        {
            Both(Boom(31f, 3.7f), 1f);
            Both(Instruments.DoorShut(), 0.5f);
            Both(Braam(26, 3.4f), 0.5f);
            foreach ((int note, float side) in new[] { (38, 0f), (41, -0.5f), (45, 0.5f), (44, 0.2f) })
            {
                Both(Braam(note, 3.4f), 0.2f, side);
                Both(Tower(note + 12, 3.6f), 0.2f, -side);
            }
        }
        else throw new ArgumentException($"No hit is called {kind}.");
    }

    // What is far goes through the hall; low tones do not, they would only turn to mud there.
    static Track Room(Track dry, Track far, float echo)
    {
        Each(far, 170f, (filter, x) => filter.High);
        Track wet = far.Echo(echo);
        dry.Mix(far, _ => 0.35f);
        dry.Mix(wet, _ => 0.6f);
        return dry;
    }

    static void Each(Track track, float tone, Func<Filter, float, float> heard)
    {
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            var filter = new Filter();
            for (int i = 0; i < side.Length; i++)
            {
                filter.Pass(side[i], tone, 0.707f);
                side[i] = heard(filter, side[i]);
            }
        }
    }

    // Sets how loud it is over its own length, and lays it down. In a hush, what already sounds dies out quicker, like a string that is taken in the hand.
    static void Put(Track to, Track from, float at, float length, float loud, TrailerTable table)
    {
        float size = Size(loud) / Loudness(from, length);
        int first = Mathf.RoundToInt(at * Rate);
        for (int i = 0; i < from.Length && first + i < to.Length; i++)
        {
            float t = at + i / (float)Rate, held = size;
            foreach (TrailerTable.Span hush in table.Hushes)
                if (at <= hush.Start && t > hush.Start) held *= Mathf.Exp(-6.9f * (t - hush.Start) / (hush.End - hush.Start));
            to.Left[first + i] += from.Left[i] * held;
            to.Right[first + i] += from.Right[i] * held;
        }
    }

    // As an ear counts it: hardly any low tones, a little more of the high ones.
    static float Loudness(Track track, float length)
    {
        double sum = 0;
        int count = Mathf.Min(track.Length, (int)(length * Rate));
        foreach (float[] side in new[] { track.Left, track.Right })
        {
            Filter low = new Filter(), high = new Filter();
            for (int i = 0; i < count; i++)
            {
                low.Pass(side[i], 60f, 0.6f);
                high.Pass(low.High, 1500f, 0.7f);
                float x = low.High + high.High * 0.58f;
                sum += x * x;
            }
        }
        return Mathf.Sqrt((float)(sum / count / 2));
    }

    // Nothing under the lowest drum, a little less where wood and stone get thick, and less where it hurts.
    static void Clean(Track track)
    {
        Each(track, 30f, (filter, x) => filter.High);
        Each(track, 290f, (filter, x) => x - filter.Band * 0.25f);
        Each(track, 3400f, (filter, x) => x - filter.Band * 0.2f);
    }
}
