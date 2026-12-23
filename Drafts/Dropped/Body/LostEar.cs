using UnityEngine;

// On the listener. The side of a lost ear sounds dull, and now and then somebody without words is very close to it.
[RequireComponent(typeof(AudioListener))]
public class LostEar : MonoBehaviour
{
    const float Open = 18000f, Dull = 650f, Quiet = 0.6f, Fading = 1.5f;
    const float WaitLeast = 60f, WaitMost = 120f, WhisperLoudness = 0.09f;
    const int Block = 32, SyllablesLeast = 4, SyllablesMost = 8;

    Losses losses;
    float rate;
    volatile float leftAim, rightAim;

    // From here on only the sound thread.
    float left, right, wait;
    Sieve leftEar, rightEar, throat, mouth, teeth;
    uint chance = 2463534242;
    int syllables;
    float at, length, sharp, low, high, lowAim, highAim;
    bool isLeft;

    void Awake()
    {
        losses = GetComponentInParent<Losses>();
        rate = AudioSettings.outputSampleRate;
        wait = Between(WaitLeast, WaitMost);
        (low, high) = (650f, 1500f);
    }

    void OnEnable()
    {
        losses.Changed += Listen;
        Listen();
    }

    void OnDisable() => losses.Changed -= Listen;

    void Listen()
    {
        leftAim = losses.Has(Part.EarLeft) ? 0f : 1f;
        rightAim = losses.Has(Part.EarRight) ? 0f : 1f;
    }

    // Expects stereo, as in the audio settings of the project.
    void OnAudioFilterRead(float[] data, int channels)
    {
        if (left + right + leftAim + rightAim == 0f) return;
        int frames = data.Length / channels;
        for (int first = 0; first < frames; first += Block)
        {
            int last = Mathf.Min(first + Block, frames);
            float step = (last - first) / rate;
            left = Mathf.MoveTowards(left, leftAim, step / Fading);
            right = Mathf.MoveTowards(right, rightAim, step / Fading);
            if (left > 0f) Dampen(ref leftEar, left, data, 0, channels, first, last);
            if (right > 0f) Dampen(ref rightEar, right, data, 1, channels, first, last);
            if (syllables > 0) Whisper(data, channels, first, last);
            else if ((wait -= step) < 0f) Begin();
        }
    }

    void Dampen(ref Sieve ear, float lost, float[] data, int side, int channels, int first, int last)
    {
        ear.Tune(Open * Mathf.Pow(Dull / Open, lost), 0.6f, rate);
        float loud = Mathf.Lerp(1f, Quiet, lost);
        for (int i = first * channels + side; i < last * channels; i += channels)
        {
            ear.Pass(data[i]);
            data[i] = ear.Low * loud;
        }
    }

    void Begin()
    {
        wait = Between(WaitLeast, WaitMost);
        isLeft = leftAim > 0f && (rightAim == 0f || Between(0f, 1f) < 0.5f);
        syllables = (int)Between(SyllablesLeast, SyllablesMost);
        Speak();
    }

    // The next syllable: only air, through another shape of the mouth.
    void Speak()
    {
        // Sometimes a breath in between.
        at = Between(0f, 1f) < 0.25f ? -Between(0.12f, 0.35f) : 0f;
        length = Between(0.16f, 0.42f);
        sharp = Between(0.1f, 0.5f);
        (lowAim, highAim) = (Between(450f, 900f), Between(1100f, 2200f));
    }

    void Whisper(float[] data, int channels, int first, int last)
    {
        float glide = 1f - Mathf.Exp(-(last - first) / rate * 28f);
        low += (lowAim - low) * glide;
        high += (highAim - high) * glide;
        throat.Tune(low, 4f, rate);
        mouth.Tune(high, 6f, rate);
        teeth.Tune(4600f, 1.5f, rate);
        float lost = isLeft ? left : right;
        for (int i = first * channels + (isLeft ? 0 : 1); i < last * channels; i += channels)
        {
            at += 1f / rate;
            float t = Mathf.Clamp01(at / length), swell = Mathf.Sin(Mathf.PI * t * (1.4f - 0.4f * t)), noise = Between(-1f, 1f);
            swell *= swell;
            throat.Pass(noise);
            mouth.Pass(noise);
            teeth.Pass(noise);
            data[i] += (throat.Band * 0.5f + mouth.Band * 0.6f + teeth.Band * 0.16f * sharp) * swell * lost * WhisperLoudness;
        }
        if (at < length) return;
        syllables--;
        Speak();
    }

    // Unity's own chance may not be used on the sound thread.
    float Between(float least, float most)
    {
        chance ^= chance << 13;
        chance ^= chance >> 17;
        chance ^= chance << 5;
        return least + (most - least) * (chance / 4294967296f);
    }
}
