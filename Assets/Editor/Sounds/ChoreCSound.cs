using System;
using UnityEditor;
using UnityEngine;
using static SoundKit;
using static TurnSound;

// Of the tasks in the crypt, the drug room and the great hall: nails and coffins, taps and brews, saws and chains.
public static class ChoreCSound
{
    [MenuItem("Hotel/Night/Chore sounds (crypt, drugs, hall)")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Nail struck", 0.62f, () => InRoom(Struck(), 1f, 1f, 0.16f));
        batch.Four("Nail bends", 0.6f, () => InRoom(Bends(), 1.1f, 1f, 0.16f));
        batch.Four("Coffin scrapes", 0.42f, () => InRoom(Scrapes(), 1.6f, 1.1f, 0.14f));
        batch.Four("Coffin thumps", 0.62f, () => InRoom(Thumps(), 1.4f, 1.3f, 0.2f));
        batch.Short("Polite knock", 0.4f, () => InRoom(Knock(), 1.2f, 1.2f, 0.16f));
        batch.Four("Tooth cracks", 0.4f, () => InRoom(Cracks(), 0.8f, 1f, 0.12f));
        batch.Four("Teeth snap", 0.7f, () => InRoom(Snaps(), 1.2f, 1.2f, 0.16f));
        batch.Short("Tooth comes out", 0.55f, () => InRoom(ComesOut(), 1.4f, 1.2f, 0.16f));
        batch.Short("Vampire lisps", 0.6f, () => InRoom(Lisps(), 3.6f, 1.4f, 0.16f));
        batch.Four("Tap gulps", 0.5f, () => InRoom(Gulps(), 1.4f, 0.6f, 0.1f));
        batch.Four("Bottle sniffed", 0.4f, () => InRoom(Sniffed(), 1f, 0.8f, 0.1f));
        batch.Four("Rack burps", 0.65f, () => InRoom(Burps(), 1.6f, 1f, 0.14f));
        batch.Short("Bottle corked", 0.4f, () => InRoom(Corked(), 0.8f, 0.6f, 0.1f));
        batch.Short("Brew foams over", 0.5f, () => InRoom(Foams(), 2.6f, 0.7f, 0.1f));
        batch.Short("Brew goes wrong", 0.62f, () => InRoom(Wrong(), 3f, 0.9f, 0.14f));
        batch.Four("Saw jams", 0.6f, () => InRoom(Jams(), 1.3f, 1.2f, 0.18f));
        batch.Short("Chain drops", 0.62f, () => InRoom(Drops(), 2.6f, 1.8f, 0.24f));
        batch.Short("Beam falls", 0.8f, () => InRoom(Falls(), 3.4f, 2f, 0.26f));
        batch.Air("Tap runs", 0.05f, () => Loop(3f, 0.5f, s => Runs(s)));
        batch.Air("Two man saw", 0.07f, () => Loop(2.2f, 1.2f, s => Bites(s, 720f, 1f)));
        return batch.Report;
    }

    // Many small things that go on without a seam.
    static Track Loop(float length, float echo, Action<float[]> things)
    {
        var loop = new Track(length);
        Happen(loop, echo, 1f, 0.12f, all =>
        {
            things(all.Left);
            Array.Copy(all.Left, all.Right, all.Left.Length);
        });
        return loop;
    }

    // Iron on iron, and under it the hollow box.
    static float[] Struck()
    {
        float[] sound = Empty(0.8f);
        float pitch = R(0.94f, 1.06f);
        Burst(sound, 0f, 3600f, 1.2f, 160f, 0.5f);
        Iron(sound, 0f, 2350f * pitch, 34f, 0.55f);
        Iron(sound, 0.001f, 1180f * pitch, 30f, 0.35f);
        Thud(sound, 0f, 128f * pitch, 17f, 1f);
        Ring(sound, 0f, 265f * pitch, 13f, 0.35f);
        Ring(sound, 0.002f, 480f * pitch, 17f, 0.22f);
        return sound;
    }

    static float[] Bends()
    {
        float[] sound = Empty(0.9f);
        Burst(sound, 0f, 2600f, 1f, 90f, 0.5f);
        Iron(sound, 0f, R(1500f, 1700f), 20f, 0.8f);
        Glide(sound, 0.01f, 1900f, 1150f, 0.12f, 14f, 0.4f);
        Rub(sound, 0.03f, 0.2f, Hinge, t => (180f - 90f * t, 1f - t), 1.7f, 0.5f);
        Thud(sound, 0.01f, 92f, 20f, 0.7f);
        return sound;
    }

    // Nails over the wood from inside, before the lid comes up.
    static float[] Scrapes()
    {
        float[] sound = Empty(1f);
        for (int k = 0; k < 4; k++) Drag(sound, R(0f, 0.03f) + 0.012f * k, R(0.3f, 0.42f), R(1300f, 2100f), 0.9f, t => Mathf.Sin(Mathf.PI * Mathf.Sqrt(t)), 0.35f);
        Rub(sound, 0.32f, 0.45f, Plank, t => (30f + 46f * t, Hump(t)), R(0.75f, 0.9f), 0.9f);
        return sound;
    }

    static float[] Thumps()
    {
        float[] sound = Empty(0.8f);
        float tone = R(58f, 72f);
        Thud(sound, 0f, tone, 11f, 1f);
        Ring(sound, 0f, tone * 3.1f, 13f, 0.45f);
        Ring(sound, 0.004f, tone * 5.3f, 19f, 0.2f);
        Burst(sound, 0f, 420f, 0.8f, 46f, 0.5f);
        // The nails that hold it.
        for (int k = 0; k < 3; k++) Iron(sound, 0.02f + R(0f, 0.09f), R(1700f, 2900f), 50f, 0.07f);
        return sound;
    }

    // One knuckle, and not hard.
    static float[] Knock()
    {
        float[] sound = Empty(0.4f);
        Thud(sound, 0f, 178f, 30f, 0.9f);
        Ring(sound, 0f, 415f, 30f, 0.35f);
        Burst(sound, 0f, 1300f, 1.4f, 130f, 0.3f);
        return sound;
    }

    // A root that gives way in its bone.
    static float[] Cracks()
    {
        float[] sound = Empty(0.4f);
        for (int k = 0; k < 4; k++) Bone(sound, R(0f, 0.12f), R(420f, 900f), R(0.3f, 0.9f));
        Rub(sound, 0f, 0.16f, Plank, t => (70f, Hump(t)), 2.4f, 0.35f);
        return sound;
    }

    static float[] Snaps()
    {
        float[] sound = Empty(0.7f);
        for (int k = 0; k < 5; k++) Bone(sound, R(0f, 0.012f), R(700f, 1600f), R(0.5f, 1f));
        Iron(sound, 0.006f, 1750f, 26f, 0.5f);
        HookSound.Voice(sound, 0.1f, 0.4f, 0.8f, t => (96f - 20f * t, 0f, 0.5f * Hump(t)));
        return sound;
    }

    // Wet, and then it hangs in the pliers.
    static float[] ComesOut()
    {
        float[] sound = Empty(0.8f);
        Glide(sound, 0f, 260f, 900f, 0.07f, 24f, 1f);
        Bone(sound, 0.05f, 560f, 0.9f);
        Hiss(sound, 0.05f, 0.25f, t => (1100f, 1.2f, 0.5f * (1f - t)));
        Iron(sound, 0.32f, 2600f, 30f, 0.25f);
        return sound;
    }

    // The babble of a guest, with air where a tooth was; and a yawn.
    static float[] Lisps()
    {
        float[] said = Babble.Say(new Line { Who = Speaker.Guest, Text = "Shank you." }, 1242), sound = Empty(3.2f);
        int from = (int)(0.8f * Rate);
        for (int i = 0; i < said.Length && from + i < sound.Length; i++) sound[from + i] += said[i];
        Hiss(sound, 0.75f, 0.35f, t => (5200f, 1.6f, 0.4f * Hump(t)));
        HookSound.Voice(sound, 2f, 1f, 0.8f, t => (88f - 26f * t, 0.6f * Hump(t), 0.6f * Hump(t)));
        return sound;
    }

    static float[] Gulps()
    {
        float[] sound = Empty(1.1f);
        float at = 0f;
        for (int k = 0; k < 4; k++)
        {
            float tone = R(95f, 150f);
            Glide(sound, at, tone, tone * 2.4f, 0.13f, 9f, 1f - 0.17f * k);
            Glide(sound, at + 0.012f, tone * 2.1f, tone * 4.4f, 0.1f, 14f, 0.3f);
            at += R(0.13f, 0.2f);
        }
        return sound;
    }

    // Out goes the cork, and in goes the nose.
    static float[] Sniffed()
    {
        float[] sound = Empty(0.9f);
        Glide(sound, 0f, 380f, 760f, 0.05f, 36f, 0.7f);
        foreach (float at in new[] { 0.22f, 0.5f }) Hiss(sound, at, 0.22f, t => (Mathf.Lerp(1100f, 2300f, t), 1.5f, 0.8f * t * Hump(Mathf.Pow(t, 0.7f))));
        return sound;
    }

    // Something in the rack did not like it.
    static float[] Burps()
    {
        float[] sound = Empty(1.2f);
        float tone = R(70f, 92f);
        HookSound.Voice(sound, 0f, R(0.6f, 0.9f), 1f, t => (tone * (1f + 0.5f * Hump(t)), 0.2f + 0.7f * Hump(t), Hump(Mathf.Sqrt(t))));
        for (int k = 0; k < 9; k++) { float bubble = R(160f, 420f); Glide(sound, R(0.1f, 0.9f), bubble, bubble * 1.8f, 0.06f, 26f, R(0.1f, 0.3f)); }
        return sound;
    }

    static float[] Corked()
    {
        float[] sound = Empty(0.5f);
        Rub(sound, 0f, 0.13f, Plank, t => (150f, Hump(t)), 1.8f, 0.5f);
        Glide(sound, 0.12f, 420f, 640f, 0.05f, 34f, 0.8f);
        Iron(sound, 0.13f, 3100f, 24f, 0.2f);
        return sound;
    }

    static float[] Foams()
    {
        float[] sound = Empty(2.2f);
        Hiss(sound, 0f, 2f, t => (2600f + 1500f * Mathf.Sin(t * 5f), 0.5f, Mathf.Pow(1f - t, 1.4f)));
        for (int k = 0; k < 60; k++) { float t = Mathf.Pow(R(0f, 1f), 1.4f) * 1.9f, tone = R(500f, 1700f); Glide(sound, t, tone, tone * 1.7f, 0.03f, 55f, 0.24f * (1f - t / 2.2f)); }
        return sound;
    }

    // It curdles, spits, and something in the vat does not like it.
    static float[] Wrong()
    {
        float[] sound = Foams();
        Array.Resize(ref sound, (int)(2.7f * Rate));
        Burst(sound, 0f, 900f, 0.6f, 24f, 1f);
        Glide(sound, 0f, 190f, 52f, 0.4f, 5f, 1f);
        Hiss(sound, 0.02f, 2.4f, t => (1200f + 2600f * (1f - t), 0.8f, 1.2f * Mathf.Exp(-2.4f * t)));
        HookSound.Voice(sound, 0.25f, 1.6f, 1f, t => (Mathf.Lerp(64f, 43f, t), 0.3f * Hump(t), 0.5f * Hump(t)));
        return sound;
    }

    static float[] Jams()
    {
        float[] sound = Empty(0.9f);
        float tone = R(1450f, 1900f);
        Rub(sound, 0f, 0.3f, Hinge, t => (420f - 260f * t, 1f - 0.6f * t), 2.1f, 1f);
        Glide(sound, 0f, tone, tone * 0.72f, 0.16f, 8f, 0.6f);
        Glide(sound, 0.01f, tone * 1.52f, tone * 1.2f, 0.14f, 10f, 0.35f);
        Iron(sound, 0.16f, 900f, 14f, 0.6f);
        return sound;
    }

    // It parts, and both ends swing against the door.
    static float[] Drops()
    {
        float[] sound = Empty(2f);
        Iron(sound, 0f, 2700f, 16f, 1f);
        Iron(sound, 0f, 1340f, 13f, 0.7f);
        for (int k = 0; k < 22; k++) RoomSound.Link(sound, 0.05f + 0.4f * Mathf.Sqrt(k / 22f) + R(0f, 0.02f), R(0.15f, 0.4f));
        foreach ((float at, float size) in new[] { (0.44f, 1f), (0.78f, 0.5f), (1.12f, 0.28f), (1.44f, 0.14f) })
        {
            Thud(sound, at, 84f, 15f, size);
            for (int k = 0; k < 7; k++) RoomSound.Link(sound, at + R(0f, 0.07f), size * R(0.2f, 0.5f));
        }
        return sound;
    }

    static float[] Falls()
    {
        float[] sound = Empty(2.8f);
        // The last wood tears.
        for (int k = 0; k < 16; k++) Burst(sound, 0.02f * k + R(0f, 0.015f), R(700f, 2300f), 1.5f, 90f, R(0.2f, 0.7f));
        Rub(sound, 0.05f, 0.5f, Plank, t => (40f + 100f * t, Hump(t)), 0.65f, 1f);
        foreach ((float at, float tone, float size) in new[] { (0.62f, 47f, 1.6f), (0.7f, 61f, 1.2f), (0.98f, 58f, 0.6f), (1.14f, 71f, 0.35f) })
        {
            Thud(sound, at, tone, 8f, size);
            Ring(sound, at, tone * 4.3f, 13f, size * 0.35f);
            Burst(sound, at, 340f, 0.6f, 34f, size * 0.6f);
        }
        Iron(sound, 0.66f, 620f, 9f, 0.25f);
        return sound;
    }

    static void Runs(float[] sound)
    {
        Hiss(sound, 0f, 3.6f, t => (1900f + 300f * Mathf.Sin(t * 60f), 0.6f, 0.2f * Mathf.Min(1f, Mathf.Min(t, 1f - t) * 6f)));
        for (int k = 0; k < 90; k++) { float tone = R(380f, 1150f); Glide(sound, R(0f, 3f), tone, tone * R(1.2f, 1.7f), R(0.02f, 0.05f), R(28f, 55f), R(0.1f, 0.32f)); }
    }

    // Teeth, one after the other, never quite alike.
    static void Bites(float[] sound, float tone, float grit)
    {
        float length = tone > 1000f ? 2f : 2.2f, step = tone > 1000f ? 0.0085f : 0.021f;
        for (float at = 0f; at < length; at += step * R(0.8f, 1.2f)) Burst(sound, at, tone * R(0.75f, 1.3f), 1.6f, 1.1f / step, grit * R(0.35f, 0.8f));
        Hiss(sound, 0f, length * 1.2f, t => (tone * 1.5f, 0.7f, 0.12f * Mathf.Min(1f, Mathf.Min(t, 1f - t) * 6f)));
    }
}

