using UnityEngine;

// On the AudioSource of a voice: somebody without a tongue. Every step works the same for loud and soft, so it does not matter whether the distance is already in the sound.
[RequireComponent(typeof(AudioSource))]
public class Mumble : MonoBehaviour
{
    const float Near = 1.5f, Far = 12f, NearShare = 0.7f;
    const float Chest = 160f, LipsOpen = 2300f, LipsShut = 700f;
    const float Smear = 0.6f, Attack = 0.06f;
    const float Wobble = 0.0016f, WobbleMiddle = 0.006f, Loudness = 1.5f;
    const int Block = 32;
    static readonly float[] Echoes = { 0.0113f, 0.0179f, 0.0271f, 0.0383f };

    // 0 is a healthy voice, 1 has no tongue.
    [Range(0f, 1f)] public float Amount = 1f;

    // One side of the sound; a voice without place is the same on both.
    class Side
    {
        public Sieve Chest, LipsIn, LipsOut, Mouth;
        public float Fast, Slow;
        public readonly float[][] Smears = new float[Echoes.Length][];
        public readonly int[] At = new int[Echoes.Length];
        public float[] Wet;
        public int WetAt;
    }

    readonly Side[] sides = { new Side(), new Side() };
    Transform listener;
    float rate, time, now;
    volatile float aim;

    void Awake()
    {
        rate = AudioSettings.outputSampleRate;
        foreach (Side side in sides)
        {
            for (int i = 0; i < Echoes.Length; i++) side.Smears[i] = new float[(int)(Echoes[i] * rate)];
            side.Wet = new float[(int)(0.02f * rate)];
        }
    }

    void Start() => listener = FindAnyObjectByType<AudioListener>().transform;

    void Update()
    {
        float away = Mathf.InverseLerp(Near, Far, Vector3.Distance(listener.position, transform.position));
        aim = Amount * Mathf.Lerp(NearShare, 1f, away);
    }

    // Expects stereo, as in the audio settings of the project.
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (now == 0f && aim == 0f) return;
        int frames = data.Length / channels;
        for (int first = 0; first < frames; first += Block)
        {
            int last = Mathf.Min(first + Block, frames);
            float step = (last - first) / rate;
            now = Mathf.MoveTowards(now, aim, step * 2f);
            time += step;
            // Two waves that never fall together, so it does not sound like a machine.
            float wave = Mathf.Sin(time * 17f) * 0.6f + Mathf.Sin(time * 27.7f) * 0.4f, slow = Mathf.Sin(time * 12.1f) * 0.5f + Mathf.Sin(time * 20.9f) * 0.5f;
            for (int side = 0; side < sides.Length; side++) Speak(sides[side], data, side, channels, first, last, wave, slow);
        }
    }

    void Speak(Side side, float[] data, int channel, int channels, int first, int last, float wave, float slow)
    {
        float lips = LipsOpen * Mathf.Pow(LipsShut / LipsOpen, now), wet = Mathf.Clamp01(now * 4f), smear = Smear * now;
        side.Chest.Tune(Chest, 0.7f, rate);
        side.LipsIn.Tune(lips, 0.55f, rate);
        side.LipsOut.Tune(lips, 1.3f, rate);
        side.Mouth.Tune(560f + 170f * slow, 3f, rate);
        float quick = 1f - Mathf.Exp(-1f / (0.002f * rate)), fall = 1f - Mathf.Exp(-1f / (0.02f * rate)), late = 1f - Mathf.Exp(-1f / (Attack * rate));
        float behind = (WobbleMiddle + Wobble * wave * now) * rate;
        int whole = (int)behind;
        float part = behind - whole;
        for (int i = first * channels + channel; i < last * channels; i += channels)
        {
            float dry = data[i];
            side.Chest.Pass(dry);
            float sound = side.Chest.High, size = Mathf.Abs(sound);

            // What begins suddenly is a consonant: it is held back until the slow measure has caught up.
            side.Fast += (size - side.Fast) * (size > side.Fast ? quick : fall);
            side.Slow += (size * 2.2f - side.Slow) * late;
            sound *= Mathf.Min(1f, (side.Slow + 1e-9f) / (side.Fast + 1e-9f));

            side.LipsIn.Pass(sound);
            side.LipsOut.Pass(side.LipsIn.Low);
            side.Mouth.Pass(side.LipsOut.Low);
            sound = side.LipsOut.Low + side.Mouth.Band * 0.35f * now;

            // Four short echoes that change no tone but run the sounds into each other.
            for (int k = 0; k < side.Smears.Length; k++)
            {
                float[] line = side.Smears[k];
                int at = side.At[k];
                float heard = line[at], into = sound + heard * smear;
                line[at] = into;
                sound = heard - into * smear;
                side.At[k] = at + 1 == line.Length ? 0 : at + 1;
            }

            float[] spit = side.Wet;
            spit[side.WetAt] = sound;
            int one = side.WetAt - whole, two = one - 1;
            if (one < 0) one += spit.Length;
            if (two < 0) two += spit.Length;
            sound = Mathf.Lerp(spit[one], spit[two], part);
            side.WetAt = side.WetAt + 1 == spit.Length ? 0 : side.WetAt + 1;

            data[i] = Mathf.Lerp(dry, sound * Loudness, wet);
        }
    }
}
