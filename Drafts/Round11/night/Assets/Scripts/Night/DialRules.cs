using System;

// How the great clock goes with the night, apart from the scene. The night is from seven to twelve: a minute on the dial takes a second.
public static class DialRules
{
    public const int Strokes = 12;
    // The last minute has twelve strokes, and with each of them lamps go out.
    public const float Last = 60f, Between = Last / Strokes;

    // Seconds on the dial since midnight, never more than 0.
    public static float Dial(float left) => -left * 60f;

    // The second of Midnight that shows how many lamps are out. Before the last minute all of them burn; afterwards it goes on by itself.
    public static float Lamps(float left, float over) => left > Last ? -1f : left > 0f ? (Last - left) / Between * Midnight.Stroke : Strokes * Midnight.Stroke + over;

    // How often it has struck tonight: once for every whole minute, and twelve times in the last.
    public static int Struck(float left) => left > Last ? (int)((Night.Length - left) / 60f) : (int)((Night.Length - Last) / 60f) + Math.Min(Strokes - 1, (int)((Last - left) / Between));

    // How many of all lamps of a room are out.
    public static int Out(float left, int lamps) => left > Last ? 0 : Math.Min(lamps, (int)Math.Ceiling((1f + (float)Math.Floor((Last - left) / Between)) * lamps / Strokes));
}
