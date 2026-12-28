using System;

// The voice of a dead friend in the ears of whoever he watches: thin, hollow as in a pipe, far away in a large room, and still to be understood.
// Without Unity. On the audio thread, after the limiter.
public class GhostVoice
{
    // The words live between these two. The pipe: how long in seconds, how far that wanders and how slowly, and how much comes back out of it.
    const float Lowest = 260f, Highest = 3200f, Pipe = 0.0062f, Wanders = 0.0018f, Slowly = 0.17f, Hollow = 0.55f;
    // Of the voice itself, of the room around it, and how that room sounds.
    const float Near = 0.5f, Around = 0.16f, Seconds = 2.2f, Damp = 0.45f;
    const int Line = 1024, Longest = 4096;

    readonly Echo echo;
    readonly float rate, low, high;
    readonly float[] line = new float[Line], room = new float[Longest * 2];
    float under, soft, softer, turn;
    int place;

    public GhostVoice(int rate)
    {
        (this.rate, echo) = (rate, new Echo(rate));
        (low, high) = (Share(Lowest), Share(Highest));
    }

    float Share(float tone) => 1f - MathF.Exp(-2f * MathF.PI * tone / rate);

    // Multiplies data, two sides, with the ghost of the wave. The wave itself is changed too.
    public void Pass(float[] wave, float[] data, int count)
    {
        turn = (turn + Slowly * count / rate) % 1f;
        float late = (Pipe + Wanders * MathF.Sin(2f * MathF.PI * turn)) * rate;
        int whole = (int)late;
        float part = late - whole;
        for (int i = 0; i < count; i++)
        {
            under += low * (wave[i] - under);
            soft += high * (wave[i] - under - soft);
            softer += high * (soft - softer);
            line[place] = softer;
            float before = line[(place - whole) & (Line - 1)], from = line[(place - whole - 1) & (Line - 1)];
            wave[i] = softer + (before + (from - before) * part) * Hollow;
            place = (place + 1) & (Line - 1);
        }
        Array.Fill(room, 1f, 0, count * 2);
        echo.Pass(wave, room, count, Seconds, Damp);
        for (int i = 0; i < count; i++)
            for (int side = 0; side < 2; side++) data[i * 2 + side] *= wave[i] * Near + room[i * 2 + side] * Around;
    }
}
