using System;

// The voice of a friend in the ears of whoever trips: lower but not slower, an octave below it a second voice that comes late, and a wet throat around it.
// Without Unity. What is wanted comes from the main thread, Pass runs on the audio thread. It remembers at most 0.75 s, and that is wiped when it is over.
public class TripVoice
{
    const float Late = 0.19f, Syllable = 0.22f, Backwards = 0.85f, Rests = 3.5f, Heard = 0.02f, Small = 0.001f;
    // Samples at once: in between everything goes in a straight line.
    const int Step = 16;

    // Pitch 1 is their own voice, above 1 is a small creature. The others go from 0 to 1.
    public volatile float Pitch = 1f, Low, Waver, Throat, Back, Tiny, Loud = 1f;

    readonly float rate, soon, fallHeld, fallTop, rise, sink, lowPass, highPass;
    readonly float[] ring, one = new float[Step], two = new float[Step];
    readonly TripGrains first, second;
    float pitch, low, waver, throat, back, tiny, loud, wet;
    float slow, quick, wander, held, top, below, band, body, thin1, thin2;
    // How loud the voice is and was in this syllable, how long it lasts, and where the backwards one is: 1 is over.
    float level, peak, lasts, rests, turned, turnedAt, turnedLoud;
    int place;
    bool isOn;
    volatile bool holds;

    public TripVoice(int rate)
    {
        this.rate = rate;
        int size = 256;
        while (size * 2 <= rate * 0.75f) size *= 2;
        ring = new float[size];
        (first, second) = (new TripGrains(ring, rate, 0f), new TripGrains(ring, rate, Late));
        (soon, rise, sink) = (Share(0.05f, Step), Share(0.004f, Step), Share(0.035f, Step));
        (fallHeld, fallTop, lowPass, highPass) = (1f - Share(0.5f, 1), 1f - Share(0.06f, 1), Share(1f / (2f * MathF.PI * 800f), 1), Share(1f / (2f * MathF.PI * 320f), 1));
    }

    float Share(float seconds, int samples) => 1f - MathF.Exp(-samples / (seconds * rate));

    bool IsWanted => Pitch != 1f || Low > 0f || Waver > 0f || Throat > 0f || Back > 0f || Tiny > 0f || Loud != 1f;
    bool IsSettled => Math.Abs(pitch - 1f) < Small && low < Small && waver < Small && throat < Small && back < Small && tiny < Small && loud > 1f - Small && turned >= 1f;

    // Nobody listens any more: also from the main thread.
    public void Wipe()
    {
        if (!holds) return;
        holds = false;
        Array.Clear(ring, 0, ring.Length);
    }

    public void Pass(float[] wave, int count)
    {
        bool isWanted = IsWanted;
        if (!isOn && !isWanted) return;
        if (!isOn) Begin();
        holds = true;
        for (int i = 0; i < count && isOn; i += Step) Piece(wave, i, Math.Min(Step, count - i), isWanted);
        if (held < 1e-9f) held = top = level = peak = thin1 = thin2 = below = 0f;
    }

    void Piece(float[] wave, int from, int count, bool isWanted)
    {
        int mask = ring.Length - 1;
        float loudest = 0f, per = 1f / count;
        for (int i = 0; i < count; i++)
        {
            float into = wave[from + i];
            ring[(place + i) & mask] = into;
            loudest = Math.Max(loudest, Math.Abs(into));
        }
        Follow(loudest);

        (float lowNow, float throatNow, float tinyNow, float loudNow, float wetNow) = (low, throat, tiny, loud, wet);
        pitch += (Pitch - pitch) * soon;
        low += (Low - low) * soon;
        waver += (Waver - waver) * soon;
        throat += (Throat - throat) * soon;
        back += (Back - back) * soon;
        tiny += (Tiny - tiny) * soon;
        loud += (Loud - loud) * soon;
        wet = Math.Clamp(wet + (isWanted || !IsSettled ? count : -count) / (0.015f * rate), 0f, 1f);
        float lowBy = (low - lowNow) * per, throatBy = (throat - throatNow) * per, tinyBy = (tiny - tinyNow) * per, loudBy = (loud - loudNow) * per, wetBy = (wet - wetNow) * per;

        slow = (slow + 0.43f * count / rate) % 1f;
        quick = (quick + 1.9f * count / rate) % 1f;
        wander = (wander + 0.27f * count / rate) % 1f;
        float ratio = pitch * (1f + waver * (0.05f * Wave(slow) + 0.025f * Wave(quick)));
        // One resonance that wanders, as in a wet tube.
        float g = MathF.Tan(MathF.PI * (520f + 190f * Wave(wander)) / rate), k = 0.3f + g, d = 1f / (1f + g * k);

        first.Read(one, place, count, ratio);
        if (low > Small) second.Read(two, place, count, ratio * 0.5f);
        else Array.Clear(two, 0, Step);
        if (turned < 1f) Turn(count);

        float bandNow = band, bodyNow = body, belowNow = below, thinNow = thin1, thinnerNow = thin2, heldNow = held, topNow = top;
        for (int i = 0; i < count; i++)
        {
            lowNow += lowBy;
            throatNow += throatBy;
            tinyNow += tinyBy;
            loudNow += loudBy;
            wetNow += wetBy;
            belowNow += (two[i] - belowNow) * lowPass;
            float voice = one[i] * (1f - 0.3f * lowNow) + belowNow * lowNow;
            // The tiny number keeps the filter out of the slowest numbers there are.
            float high = (voice + 1e-15f - k * bandNow - bodyNow) * d, now = g * high + bandNow, under = g * now + bodyNow;
            bandNow = g * high + now;
            bodyNow = g * now + under;
            voice += throatNow * (now * 0.55f - voice * 0.5f);
            // Only the top of it is left when it comes out of a tiny mouth.
            thinNow += (voice - thinNow) * highPass;
            float cut = voice - thinNow;
            thinnerNow += (cut - thinnerNow) * highPass;
            voice += (cut - thinnerNow - voice) * tinyNow;

            float into = wave[from + i], size = into < 0f ? -into : into;
            voice = into + (voice - into) * wetNow;
            // Never above what came in.
            heldNow *= fallHeld;
            if (size > heldNow) heldNow = size;
            topNow *= fallTop;
            size = voice < 0f ? -voice : voice;
            if (size > topNow) topNow = size;
            if (topNow > heldNow) voice *= heldNow / topNow;
            wave[from + i] = voice * loudNow;
        }
        (band, body, below, thin1, thin2, held, top) = (bandNow, bodyNow, belowNow, thinNow, thinnerNow, heldNow, topNow);
        place = (place + count) & mask;
        if (wet > 0f) return;
        isOn = false;
        Wipe();
    }

    static float Wave(float turn) => MathF.Sin(2f * MathF.PI * turn);

    // When a syllable is over it comes once more, backwards, in the hole behind it.
    void Follow(float size)
    {
        level += (size - level) * (size > level ? rise : sink);
        rests += Step / rate;
        if (level > Math.Max(Heard, peak * 0.35f))
        {
            lasts += Step / rate;
            peak = Math.Max(peak, level);
            return;
        }
        if (lasts > 0.12f && rests > Rests && back > 0.05f) (turned, turnedAt, turnedLoud, rests) = (0f, 2f, back, 0f);
        (lasts, peak) = (0f, level);
    }

    void Turn(int count)
    {
        for (int i = 0; i < count; i++)
        {
            turned += 1f / (Syllable * rate);
            turnedAt += 1f + Backwards;
            float hump = Math.Max(0f, 4f * turned * (1f - turned)) * turnedLoud;
            one[i] = one[i] * (1f - 0.4f * hump) + first.At(place + i, turnedAt) * hump;
        }
    }

    void Begin()
    {
        (isOn, wet, pitch, low, waver, throat, back, tiny, loud) = (true, 0f, 1f, 0f, 0f, 0f, 0f, 0f, 1f);
        (held, top, below, band, body, thin1, thin2, level, peak, lasts, rests, turned) = (0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, Rests, 1f);
        first.Begin();
        second.Begin();
    }
}

// Reads a voice that is still coming in at another speed, a little behind it. When it is too far behind, or almost too close, a second
// grain begins where the wave looks the same, and the two cross in 9 ms: so the tone changes and the pace does not.
public class TripGrains
{
    const float Longest = 0.026f, Search = 0.0135f, Cross = 0.009f, Window = 0.01f;
    const int Every = 8, Apart = 6;

    readonly float[] ring;
    readonly int mask, search, cross, window;
    readonly float from, longest;
    float behind, old, share;

    public TripGrains(float[] ring, int rate, float late)
    {
        (this.ring, mask) = (ring, ring.Length - 1);
        (search, cross, window) = ((int)(Search * rate), (int)(Cross * rate), (int)(Window * rate));
        (from, longest) = (late * rate + 2f, late * rate + Longest * rate);
    }

    public void Begin() => (behind, share) = (from, 1f);

    // The voice is in the ring up to and with place + count - 1.
    public void Read(float[] to, int place, int count, float ratio)
    {
        // Reading faster it may not come past the present while they cross.
        if (share >= 1f && (ratio < 1f ? behind > longest : ratio > 1f && behind < from + (cross + count) * (ratio - 1f))) Jump(place, ratio < 1f ? from : longest - search);
        for (int i = 0; i < count; i++)
        {
            behind = Math.Max(2f, behind + 1f - ratio);
            to[i] = At(place + i, behind);
            if (share >= 1f) continue;
            old = Math.Max(2f, old + 1f - ratio);
            share = Math.Min(1f, share + 1f / cross);
            float before = At(place + i, old);
            to[i] = before + (to[i] - before) * share * share * (3f - 2f * share);
        }
    }

    // Where the last 10 ms look most like what is heard now.
    void Jump(int place, float least)
    {
        int now = place - (int)behind, start = place - (int)least, best = start;
        float most = 0f;
        for (int k = 0; k < search; k += Apart) Weigh(now, start - k, ref best, ref most);
        int coarse = best;
        for (int k = 1 - Apart; k < Apart; k++) if (coarse + k <= start) Weigh(now, coarse + k, ref best, ref most);
        (old, behind, share) = (behind, place - best + (behind - (int)behind), 0f);
    }

    void Weigh(int now, int there, ref int best, ref float most)
    {
        float[] ring = this.ring;
        int mask = this.mask, window = this.window;
        float same = 0f, all = 1e-9f;
        for (int i = 0; i < window; i += Every)
        {
            float b = ring[(there - i) & mask];
            same += ring[(now - i) & mask] * b;
            all += b * b;
        }
        if (same <= 0f || same * same <= most * all) return;
        (best, most) = (there, same * same / all);
    }

    // Between four samples.
    public float At(int place, float late)
    {
        float[] ring = this.ring;
        int whole = (int)late, i = place - whole, mask = this.mask;
        float t = late - whole, before = ring[(i + 1) & mask], from = ring[i & mask], to = ring[(i - 1) & mask], after = ring[(i - 2) & mask];
        float c1 = 0.5f * (to - before), c2 = before - 2.5f * from + 2f * to - 0.5f * after, c3 = 0.5f * (after - before) + 1.5f * (from - to);
        return ((c3 * t + c2) * t + c1) * t + from;
    }
}
