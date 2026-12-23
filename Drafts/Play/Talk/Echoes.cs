using System;
using UnityEngine;

// The echo of the room you are in, one for all sounds together. Every Ears throws its sound in, and here it comes back from all sides.
// On an object of its own with a source that plays only ones, so that volume and pause work as for every other sound.
[RequireComponent(typeof(AudioSource))]
public class Echoes : MonoBehaviour
{
    const int Longest = 4096;

    readonly object door = new object();
    readonly float[] thrown = new float[Longest], wave = new float[Longest];
    AudioClip ones;
    Echo echo;
    volatile float seconds = 1f, damp = 0.5f;

    void Awake()
    {
        int rate = AudioSettings.outputSampleRate;
        echo = new Echo(rate);
        var source = GetComponent<AudioSource>();
        (source.playOnAwake, source.loop, source.spatialBlend, source.priority) = (false, true, 0f, 0);
        source.clip = ones = Ones(rate);
        source.Play();
    }

    void OnDestroy() => Destroy(ones);

    // Unity turns it up and down for volume and distance, and a filter multiplies what is left with its own sound.
    public static AudioClip Ones(int rate)
    {
        var clip = AudioClip.Create("Ones", rate, 1, rate, false);
        var one = new float[rate];
        Array.Fill(one, 1f);
        clip.SetData(one, 0);
        return clip;
    }

    // Seconds until it is gone. Damp: 0 for bare tiles, 1 for a room full of books.
    public void Become(float seconds, float damp) => (this.seconds, this.damp) = (seconds, damp);

    // On the audio thread, by Ears.
    public void Throw(float[] mono, int count)
    {
        lock (door) for (int i = 0; i < count; i++) thrown[i] += mono[i];
    }

    void OnAudioFilterRead(float[] data, int channels)
    {
        if (echo == null || channels != 2) return;
        int count = Math.Min(data.Length / 2, Longest);
        lock (door)
        {
            Array.Copy(thrown, wave, count);
            Array.Clear(thrown, 0, count);
        }
        echo.Pass(wave, data, count, seconds, damp);
    }
}

// Eight lines that go round and feed each other, each a bit duller every time. Without Unity.
public class Echo
{
    static readonly int[] Lengths = { 1129, 1327, 1523, 1777, 1949, 2203, 2473, 2801 };
    const float LengthRate = 48000f, Brightest = 0.85f, Dullest = 0.12f;

    readonly float[][] lines;
    readonly int[] places = new int[8];
    readonly float[] dull = new float[8], back = new float[8], got = new float[8];
    readonly float rate;
    float seconds = 1f, damp = 0.5f;
    bool isEmpty = true;

    public Echo(int rate)
    {
        this.rate = rate;
        lines = Array.ConvertAll(Lengths, l => new float[(int)(l * rate / LengthRate)]);
    }

    // Multiplies data, two sides, with the echo of the wave.
    public void Pass(float[] wave, float[] data, int count, float wantedSeconds, float wantedDamp)
    {
        float loudest = 0f;
        for (int i = 0; i < count; i++) loudest = Math.Max(loudest, Math.Abs(wave[i]));
        if (loudest < 1e-7f && isEmpty)
        {
            (seconds, damp) = (wantedSeconds, wantedDamp);
            Array.Clear(data, 0, count * 2);
            return;
        }
        // Through a door the one room becomes the other in about half a second.
        float soon = 1f - MathF.Exp(-count / rate * 5f);
        seconds += (wantedSeconds - seconds) * soon;
        damp += (wantedDamp - damp) * soon;
        float pass = Brightest + (Dullest - Brightest) * damp, most = 0f;
        for (int l = 0; l < 8; l++) back[l] = MathF.Pow(10f, -3f * lines[l].Length / rate / seconds);
        // A long echo is made of more rounds, but may not be louder.
        float level = 0.5f * MathF.Sqrt(1f - back[3] * back[3]);
        for (int i = 0; i < count; i++)
        {
            float sum = 0f;
            for (int l = 0; l < 8; l++)
            {
                dull[l] += pass * (lines[l][places[l]] - dull[l]);
                got[l] = dull[l];
                sum += got[l];
            }
            sum *= 0.25f;
            float sound = wave[i];
            for (int l = 0; l < 8; l++)
            {
                float[] line = lines[l];
                line[places[l]] = ((l & 1) == 0 ? sound : -sound) + (got[l] - sum) * back[l];
                if (++places[l] == line.Length) places[l] = 0;
            }
            float left = (got[0] + got[3] - got[4] - got[7]) * level, right = (got[1] + got[2] - got[5] - got[6]) * level;
            most = Math.Max(most, Math.Abs(left) + Math.Abs(right));
            data[i * 2] *= left;
            data[i * 2 + 1] *= right;
        }
        isEmpty = loudest < 1e-7f && most < 1e-6f;
        if (!isEmpty) return;
        foreach (float[] line in lines) Array.Clear(line, 0, line.Length);
        Array.Clear(dull, 0, 8);
    }
}
