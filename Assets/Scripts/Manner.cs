using System;
using System.Collections.Generic;

// How everybody cuts up the same words. The voice (Babble) and the mouth (Voice) both follow it, inside the time of the line.
public static class Manner
{
    // Shorter than this a syllable is only a tick.
    const float Shortest = 0.045f;

    public static List<Plan.Syllable> Syllables(Line line)
    {
        List<Plan.Syllable> plain = Plan.Syllables(line);
        var all = new List<Plan.Syllable>();
        for (int i = 0; i < plain.Count; i++)
        {
            Plan.Syllable now = plain[i];
            float next = i + 1 < plain.Count ? plain[i + 1].At : line.Length, room = next - now.At;
            // After a comma or a full stop everybody breathes.
            if (now.IsLast) room = Math.Min(room, 0.34f);
            switch (line.Who)
            {
                // Slow: two syllables become one long one.
                case Speaker.Driver:
                    if (!now.IsLast && i + 1 < plain.Count && !plain[i + 1].IsLast && room < 0.3f)
                    {
                        room += (i + 2 < plain.Count ? plain[i + 2].At : line.Length) - next;
                        i++;
                    }
                    now.Length = Math.Min(room * 0.92f, 0.42f);
                    all.Add(now);
                    break;
                // Hesitates: every fourth syllable he begins twice, with a hole in between.
                case Speaker.Nerd:
                    if (i % 4 == 1 && room > 0.13f)
                    {
                        all.Add(Cut(now, 0f, Shortest));
                        all.Add(Cut(now, room * 0.62f, room * 0.36f));
                    }
                    else all.Add(Cut(now, 0f, Math.Min(room * 0.8f, 0.16f)));
                    break;
                // Twice as many syllables as there are.
                case Speaker.Tourist:
                    if (room > 0.1f) all.Add(Cut(now, 0f, room * 0.42f));
                    all.Add(room > 0.1f ? Cut(now, room * 0.5f, room * 0.42f) : now);
                    break;
                // Short, and a hole after every one.
                case Speaker.Bro:
                    now.Length = Math.Clamp(room * 0.5f, Shortest, 0.11f);
                    all.Add(now);
                    break;
                // Everything flows into the next.
                case Speaker.Host:
                    now.Length = Math.Min(room, 0.34f);
                    all.Add(now);
                    break;
                // On a stage: one long, two short.
                case Speaker.Gerald:
                    now.Length = i % 3 == 0 ? Math.Min(room * 0.98f, 0.3f) : Math.Max(room * 0.45f, Shortest);
                    all.Add(now);
                    break;
                default:
                    all.Add(now);
                    break;
            }
        }
        return all;
    }

    static Plan.Syllable Cut(Plan.Syllable from, float later, float length)
    {
        (from.At, from.Length) = (from.At + later, length);
        return from;
    }
}
