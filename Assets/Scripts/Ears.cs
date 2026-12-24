using System;
using UnityEngine;

// On an AudioSource, below all other filters: where the sound comes from for two ears, and what the walls leave of it.
// Unity pans before this filter gets the sound. So the source has spatialBlend 1, spread 0, panStereo 0, no doppler and no
// spatializer: Unity then does the distance only, and both sides are put together again here. The Mixer says where from.
[RequireComponent(typeof(AudioSource))]
public class Ears : MonoBehaviour
{
    readonly float[] thrown = new float[4096];
    Head head;
    // Made by the Mixer of the scene.
    [NonSerialized] public Echoes Echoes;

    void Awake() => head = new Head(AudioSettings.outputSampleRate);

    // What walls, doors and the way around leave of it, from 0 to 1. Without the distance.
    public float Left => head.Loud;

    // Way: from the listener, as the listener is turned. Apart: 0 is in the middle of the head, 1 is a clear direction.
    // Tone in Hz. Echo: how much goes to the echo of the room. Full is for headphones, otherwise only louder on one side.
    public void Aim(Vector3 way, float apart, float tone, float loudness, float echo, bool isFull)
    {
        way = way.normalized * apart;
        head.Aim(way.x, way.y, way.z, tone, loudness, echo, isFull);
    }

    // A new sound at another place may not glide there from the old one.
    public void Forget() => head.Forget();

    void OnAudioFilterRead(float[] data, int channels)
    {
        // The game is always in stereo.
        if (channels != 2 || head == null) return;
        Echoes room = Echoes;
        if (head.Pass(data, thrown) && !ReferenceEquals(room, null)) room.Throw(thrown, data.Length / 2);
    }
}

// The counting of Ears, without Unity. Aim on the main thread, Pass on the audio thread. Every number is whole by itself and
// glides during one block, so it does not matter when a new one comes in.
public class Head
{
    public const float Radius = 0.0875f, SoundSpeed = 343f;
    const int Line = 256;
    const float Middle = 0.70710678f, Open = 20000f, BackTone = 3000f, UpTone = 8000f;

    // What is wanted, and one for each: where it is now.
    volatile float echo, leftLate, rightLate, leftBright = 1f, rightBright = 1f, leftLoud = Middle, rightLoud = Middle, dull, up, pass = 1f, loud = 1f, full;
    volatile bool isNew = true;
    float leftLateNow, rightLateNow, leftBrightNow, rightBrightNow, leftLoudNow, rightLoudNow, dullNow, upNow, passNow, loudNow, echoNow, fullNow, leftShareNow, rightShareNow;

    readonly float rate, k, beta, pole, backPass, b, a1, a2;
    readonly float[] line = new float[Line];
    int place;
    float wall1, wall2, back, u1, u2, v1, v2, leftIn, leftOut, rightIn, rightOut;
    bool isEmpty = true;

    public Head(int rate)
    {
        this.rate = rate;
        (k, beta) = (2f * rate, 2f * SoundSpeed / Radius);
        pole = (beta - k) / (beta + k);
        backPass = 1f - MathF.Exp(-2f * MathF.PI * BackTone / rate);
        // A band around 8 kHz.
        float turn = 2f * MathF.PI * UpTone / rate, wide = MathF.Sin(turn) / 2.8f;
        (b, a1, a2) = (wide / (1f + wide), -2f * MathF.Cos(turn) / (1f + wide), (1f - wide) / (1f + wide));
    }

    // Seconds after the middle of the head, for an ear that is turned this far away from the sound (Woodworth).
    public static float Delay(float cosine) => Radius / SoundSpeed * (cosine > 0f ? -cosine : MathF.Asin(Math.Min(1f, -cosine)));

    // How much of the high tones is left at that ear: 2 straight in front of it, 0.1 in the shadow (Brown and Duda, 1998).
    public static float Bright(float cosine) => 1.05f + 0.95f * MathF.Cos(MathF.Acos(Math.Clamp(cosine, -1f, 1f)) * 1.2f);

    // x to the right, y up, z forward. Shorter than 1 is less clear where it is.
    public void Aim(float x, float y, float z, float tone, float loudness, float echo, bool isFull)
    {
        this.echo = echo;
        const float First = 2f;
        float width = Radius / SoundSpeed * rate;
        (leftLate, rightLate) = (First + width + Delay(-x) * rate, First + width + Delay(x) * rate);
        (leftBright, rightBright) = (Bright(-x), Bright(x));
        float side = (Math.Clamp(x, -1f, 1f) + 1f) * MathF.PI / 4f;
        (leftLoud, rightLoud) = (MathF.Cos(side), MathF.Sin(side));
        dull = Math.Max(0f, -z) * 0.45f;
        // Only a hint: what really tells height is the shape of your own ear. Up to 5 dB above and 3 dB below.
        up = y > 0f ? y * 0.78f : y * 0.3f;
        pass = tone >= Open ? 1f : 1f - MathF.Exp(-2f * MathF.PI * tone / rate);
        (loud, full) = (loudness, isFull ? 1f : 0f);
    }

    public void Forget() => isNew = true;
    public float Loud => loud;

    // Thrown gets what goes to the echo. False when there was nothing at all.
    public bool Pass(float[] data, float[] thrown)
    {
        int count = data.Length / 2;
        float left = 0f, right = 0f;
        for (int i = 0; i < data.Length; i += 2)
        {
            left += Math.Abs(data[i]);
            right += Math.Abs(data[i + 1]);
        }
        if (left + right < 1e-7f)
        {
            // The last bit of the sound is still in the line.
            if (isEmpty) return false;
            isEmpty = true;
            (left, right) = (leftShareNow, rightShareNow);
        }
        else isEmpty = false;
        // The same strength as both sides had together, whatever way Unity divided it.
        float all = MathF.Sqrt(left * left + right * right);
        (float leftShare, float rightShare) = all > 0f ? (left / all, right / all) : (Middle, Middle);
        if (isNew)
        {
            isNew = false;
            (leftLateNow, rightLateNow, leftBrightNow, rightBrightNow, leftLoudNow, rightLoudNow) = (leftLate, rightLate, leftBright, rightBright, leftLoud, rightLoud);
            (dullNow, upNow, passNow, loudNow, echoNow, fullNow, leftShareNow, rightShareNow) = (dull, up, pass, loud, echo, full, leftShare, rightShare);
            Clear();
        }
        float per = 1f / count;
        float leftLateBy = (leftLate - leftLateNow) * per, rightLateBy = (rightLate - rightLateNow) * per, leftBrightBy = (leftBright - leftBrightNow) * per, rightBrightBy = (rightBright - rightBrightNow) * per;
        float leftLoudBy = (leftLoud - leftLoudNow) * per, rightLoudBy = (rightLoud - rightLoudNow) * per, dullBy = (dull - dullNow) * per, upBy = (up - upNow) * per, passBy = (pass - passNow) * per, loudBy = (loud - loudNow) * per, echoBy = (echo - echoNow) * per;
        float fullWanted = full, fullBy = (fullWanted - fullNow) * per, leftShareBy = (leftShare - leftShareNow) * per, rightShareBy = (rightShare - rightShareNow) * per;
        bool hasHead = fullWanted > 0f || fullNow > 0f;
        float over = 1f / (k + beta);

        for (int i = 0; i < data.Length; i += 2)
        {
            leftShareNow += leftShareBy;
            rightShareNow += rightShareBy;
            passNow += passBy;
            loudNow += loudBy;
            leftLoudNow += leftLoudBy;
            rightLoudNow += rightLoudBy;
            wall1 += passNow * (data[i] * leftShareNow + data[i + 1] * rightShareNow - wall1);
            wall2 += passNow * (wall1 - wall2);
            float sound = wall2 * loudNow;
            echoNow += echoBy;
            thrown[i >> 1] = sound * echoNow;
            (left, right) = (sound * leftLoudNow, sound * rightLoudNow);
            if (hasHead)
            {
                leftLateNow += leftLateBy;
                rightLateNow += rightLateBy;
                leftBrightNow += leftBrightBy;
                rightBrightNow += rightBrightBy;
                dullNow += dullBy;
                upNow += upBy;
                fullNow += fullBy;
                back += backPass * (sound - back);
                sound -= dullNow * (sound - back);
                float band = b * (sound - u2) - a1 * v1 - a2 * v2;
                (u2, u1, v2, v1) = (u1, sound, v1, band);
                line[place] = sound + band * upNow;
                float near = At(leftLateNow), far = At(rightLateNow);
                place = (place + 1) & (Line - 1);
                leftOut = ((leftBrightNow * k + beta) * near + (beta - leftBrightNow * k) * leftIn) * over - pole * leftOut;
                rightOut = ((rightBrightNow * k + beta) * far + (beta - rightBrightNow * k) * rightIn) * over - pole * rightOut;
                (leftIn, rightIn) = (near, far);
                left += (leftOut * Middle - left) * fullNow;
                right += (rightOut * Middle - right) * fullNow;
            }
            (data[i], data[i + 1]) = (left, right);
        }
        // Exactly there, otherwise it drifts away in small errors.
        (leftLateNow, rightLateNow, leftBrightNow, rightBrightNow) = hasHead ? (leftLateNow, rightLateNow, leftBrightNow, rightBrightNow) : (leftLate, rightLate, leftBright, rightBright);
        (fullNow, leftShareNow, rightShareNow) = (fullWanted, leftShare, rightShare);
        if (isEmpty || !hasHead) ClearHead();
        if (isEmpty) (wall1, wall2) = (0f, 0f);
        return true;
    }

    // Between four samples, so that a moving sound stays clear.
    float At(float late)
    {
        int whole = (int)late;
        float t = late - whole;
        int i = place - whole + Line;
        float before = line[(i + 1) & (Line - 1)], from = line[i & (Line - 1)], to = line[(i - 1) & (Line - 1)], after = line[(i - 2) & (Line - 1)];
        float c1 = 0.5f * (to - before), c2 = before - 2.5f * from + 2f * to - 0.5f * after, c3 = 0.5f * (after - before) + 1.5f * (from - to);
        return ((c3 * t + c2) * t + c1) * t + from;
    }

    void Clear()
    {
        (wall1, wall2) = (0f, 0f);
        ClearHead();
    }

    void ClearHead()
    {
        Array.Clear(line, 0, Line);
        (back, u1, u2, v1, v2, leftIn, leftOut, rightIn, rightOut) = (0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
    }
}
