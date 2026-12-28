using System;
using UnityEngine;
using static SoundKit;

// The air of the cellar, and the tasks of the kitchen, the torture room and the cellar: a soup with an opinion, meat that runs, keys, straps, a barrel with somebody in it and a bucket.
public static class ChoreDeepSound
{
    static readonly (float tone, float ring, float size)[] Cask = { (74f, 8f, 1f), (139f, 11f, 0.8f), (262f, 13f, 0.4f) }, Handle = { (520f, 16f, 1f), (1180f, 20f, 0.6f), (2050f, 24f, 0.3f) };

    const float Loop = 48f;

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Air("Room wine cellar", 0.02f, CellarAir);
        batch.Short("Chore slurp", 0.5f, () => InRoom(Slurp(), 1.2f, 1.6f, 0.12f));
        batch.Four("Chore soup spits", 0.6f, () => InRoom(Spits(), 1.8f, 2f, 0.25f));
        batch.Short("Chore cauldron belches", 0.75f, () => InRoom(Belches(), 3f, 2.2f, 0.3f));
        batch.Four("Chore meat hops", 0.25f, () => InRoom(Hops(), 0.8f, 1.8f, 0.2f));
        batch.Four("Chore meat squeals", 0.5f, () => InRoom(Squeals(), 1.4f, 1.8f, 0.2f));
        batch.Four("Chore lid bangs", 0.75f, () => InRoom(LidBangs(), 2.6f, 2.4f, 0.3f));
        batch.Four("Chore keys jingle", 0.3f, () => InRoom(Jingles(), 1f, 1.8f, 0.2f));
        batch.Four("Chore key scrapes", 0.35f, () => InRoom(Scrapes(), 0.8f, 1.6f, 0.15f));
        batch.Four("Chore maiden knocks", 0.8f, () => InRoom(MaidenKnocks(), 3f, 2.8f, 0.4f));
        batch.Short("Chore lock gives", 0.6f, () => InRoom(LockGives(), 2.2f, 2.4f, 0.3f));
        batch.Short("Chore maiden breathes", 0.7f, () => InRoom(MaidenBreathes(), 5.2f, 2.6f, 0.35f));
        batch.Four("Chore buckle clicks", 0.4f, () => InRoom(Clicks(), 0.7f, 1.6f, 0.15f));
        batch.Four("Chore strap falls", 0.45f, () => InRoom(StrapFalls(), 1.2f, 1.8f, 0.2f));
        batch.Four("Chore strap slaps", 0.75f, () => InRoom(StrapSlaps(), 1.6f, 2.4f, 0.35f));
        batch.Four("Chore guest stirs", 0.45f, () => InRoom(Stirs(), 1.8f, 1.8f, 0.2f));
        batch.Short("Chore guest thanks", 0.6f, () => InRoom(Thanks(), 3.8f, 1.8f, 0.25f));
        batch.Four("Chore barrel bumps", 0.75f, () => InRoom(Bumps(), 2f, 2.6f, 0.4f));
        batch.Four("Chore barrel inside", 0.55f, () => InRoom(Inside(), 1.2f, 1.8f, 0.2f));
        batch.Air("Chore barrel rolls", 0.07f, () =>
        {
            var loop = new Track(5f);
            Happen(loop, 1.8f, 1f, 0.3f, l =>
            {
                float[] s = Empty(6f);
                Drag(s, 0f, 6f, 130f, 0.5f, t => 0.8f + 0.2f * Mathf.Sin(t * 40f), 1f);
                Rub(s, 0f, 5.8f, Cask, t => (15f + 4f * Mathf.Sin(t * 23f), 0.5f + 0.3f * Mathf.Sin(t * 37f)), 1f, 0.6f);
                l.Add(0f, s, 1f);
            });
            return loop;
        });
        batch.Four("Chore bucket handle", 0.3f, () => InRoom(Handles(), 0.9f, 2f, 0.25f));
        batch.Four("Chore bucket scoops", 0.5f, () => InRoom(Scoops(), 1.4f, 2.2f, 0.3f));
        batch.Four("Chore bucket pours", 0.55f, () => InRoom(Pours(), 2.4f, 2.4f, 0.3f));
        return batch.Report;
    }

    // ---- The air

    // Water that runs below the grates, air through the bars, casks that work, and the lamp on its chain.
    static Track CellarAir()
    {
        Track loop = Blow(Loop, ear =>
        {
            Filter chest = new Filter(), bars = new Filter(), ditch = new Filter();
            float seed = 7.9f + ear * 0.7f;
            return (at, noise) =>
            {
                float gust = Drift(at / Loop, seed), runs = Drift(at / Loop, seed + 2.6f);
                chest.Pass(noise, 80f + 60f * gust, 0.9f);
                bars.Pass(noise, 236f + 50f * gust, 15f);
                ditch.Pass(noise, 640f + 380f * runs, 2.2f);
                return chest.Low * (0.3f + 0.35f * gust) + bars.Band * 0.05f * gust * gust + ditch.Band * 0.035f * (0.3f + runs);
            };
        });
        Happen(loop, 2.8f, 0.35f, 0.45f, things =>
        {
            for (float at = 0.6f; at < Loop; at += R(0.7f, 2.1f))
            {
                float[] bubble = Empty(0.3f);
                Glide(bubble, 0f, R(260f, 420f), R(520f, 860f), 0.06f, 30f, 0.6f);
                things.Add(at, bubble, R(0.03f, 0.07f), R(-0.3f, 0.5f));
            }
            foreach ((float at, float side) in new[] { (8.3f, -0.7f), (20.9f, 0.6f), (37.6f, -0.4f) })
            {
                float[] cask = Empty(1.6f);
                Rub(cask, 0f, 1.2f, Cask, t => (8f + 5f * Hump(t), Hump(t)), 1.1f, 1f);
                things.Add(at, cask, 0.14f, side);
            }
            foreach ((float at, float side) in new[] { (14.2f, 0.2f), (16.9f, 0.25f), (33.1f, 0.2f) })
            {
                float[] chain = Empty(1f);
                Rub(chain, 0f, 0.7f, Hinge, t => (19f - 6f * t, Hump(t)), 1.2f, 0.6f);
                things.Add(at, chain, 0.04f, side);
            }
            // Once, in one of the cells: something heavy that turns over.
            float[] turns = Empty(1.8f);
            Drag(turns, 0f, 1f, 150f, 0.5f, Hump, 0.6f);
            Thud(turns, 1.05f, 74f, 16f, 0.8f);
            things.Add(27.4f, turns, 0.11f, -0.8f);
        });
        return loop;
    }

    // ---- The kitchen

    static float[] Slurp()
    {
        float[] sound = Empty(1f);
        Hiss(sound, 0f, 0.45f, t => (Mathf.Lerp(900f, 2600f, t), 4f, Hump(Mathf.Sqrt(t)) * (0.6f + 0.4f * Mathf.Sin(t * 130f))));
        Glide(sound, 0.55f, 190f, 420f, 0.1f, 20f, 0.7f);
        Glide(sound, 0.63f, 260f, 120f, 0.12f, 18f, 0.5f);
        return sound;
    }

    static float[] Spits()
    {
        float[] sound = Empty(1.2f);
        Hiss(sound, 0f, 0.16f, t => (Mathf.Lerp(1800f, 600f, t), 0.8f, 1f - t));
        HookSound.Voice(sound, 0.02f, 0.3f, 1f, t => (105f - 30f * t, 0.6f * Hump(t), 0.5f * Hump(t)));
        for (int i = 0; i < 7; i++) Glide(sound, R(0.12f, 0.7f), R(280f, 500f), R(600f, 1100f), 0.05f, 40f, R(0.15f, 0.4f));
        return sound;
    }

    // Long, low and content.
    static float[] Belches()
    {
        float[] sound = Empty(2.2f);
        HookSound.Voice(sound, 0.05f, 1.3f, 1.2f, t => (62f + 16f * Mathf.Sin(t * 9f) - 14f * t, 0.75f * Hump(Mathf.Sqrt(t)), 1f * Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 12; i++) Glide(sound, R(0f, 1.3f), R(80f, 150f), R(200f, 330f), 0.09f, 18f, R(0.2f, 0.5f));
        Hiss(sound, 1.25f, 0.7f, t => (Mathf.Lerp(700f, 300f, t), 1.2f, 0.35f * Hump(t)));
        return sound;
    }

    static float[] Hops()
    {
        float[] sound = Empty(0.4f);
        Thud(sound, 0f, R(120f, 145f), 38f, 0.8f);
        Burst(sound, 0f, 2100f, 2f, 140f, 0.5f);
        Hiss(sound, 0.01f, 0.09f, t => (620f, 1.4f, 0.4f * (1f - t)));
        return sound;
    }

    static float[] Squeals()
    {
        float[] sound = Empty(1f);
        float tone = R(520f, 640f);
        HookSound.Voice(sound, 0f, 0.32f, 0.9f, t => (tone * (1f + 0.5f * Hump(t)), 0.7f * Hump(t), 0.9f * Hump(Mathf.Sqrt(t))));
        HookSound.Voice(sound, 0.38f, 0.2f, 0.9f, t => (tone * (1.25f - 0.3f * t), 0.6f * Hump(t), 0.6f * Hump(t)));
        return sound;
    }

    static float[] LidBangs()
    {
        float[] sound = Empty(2f);
        Thud(sound, 0f, 92f, 18f, 0.8f);
        Iron(sound, 0f, R(205f, 230f), 5f, 1f);
        Iron(sound, 0.005f, R(520f, 570f), 8f, 0.5f);
        float at = 0.11f;
        for (int i = 0; i < 6; i++) { Iron(sound, at, R(230f, 260f), 15f, 0.35f * Mathf.Exp(-i * 0.4f)); at += Mathf.Lerp(0.1f, 0.04f, i / 5f); }
        return sound;
    }

    // ---- The torture room

    static float[] Jingles()
    {
        float[] sound = Empty(0.7f);
        for (int i = 0; i < 6; i++)
        {
            float at = R(0f, 0.22f);
            Ring(sound, at, R(2300f, 5200f), R(24f, 40f), R(0.2f, 0.5f));
            Burst(sound, at, R(3000f, 5000f), 2f, 220f, 0.3f);
        }
        return sound;
    }

    static float[] Scrapes()
    {
        float[] sound = Empty(0.4f);
        for (int i = 0; i < 4; i++) Iron(sound, i * 0.028f + R(0f, 0.008f), R(1300f, 1900f), 70f, R(0.3f, 0.7f));
        Hiss(sound, 0f, 0.14f, t => (3100f, 2f, 0.35f * Hump(t)));
        return sound;
    }

    // Three times, with something soft, on the inside of the iron.
    static float[] MaidenKnocks()
    {
        float[] sound = Empty(2f);
        foreach (float at in new[] { 0f, 0.27f, 0.5f })
        {
            Thud(sound, at, R(70f, 80f), 13f, 1f);
            Iron(sound, at, R(96f, 108f), 5f, 0.6f);
            Hiss(sound, at, 0.05f, t => (500f, 1f, 0.4f * (1f - t)));
        }
        return sound;
    }

    static float[] LockGives()
    {
        float[] sound = Empty(1.6f);
        Rub(sound, 0f, 0.3f, Hinge, t => (24f, Hump(t)), 0.7f, 0.5f);
        Iron(sound, 0.32f, 310f, 14f, 1f);
        Thud(sound, 0.32f, 105f, 20f, 0.8f);
        Iron(sound, 0.4f, 740f, 24f, 0.4f);
        return sound;
    }

    // A hinge that has waited long, and a breath that has waited longer.
    static float[] MaidenBreathes()
    {
        float[] sound = Empty(4.4f);
        Rub(sound, 0f, 3f, Hinge, t => (9f + 14f * Hump(t), Hump(t)), 0.55f, 0.55f);
        Hiss(sound, 0.7f, 2.9f, t => (Mathf.Lerp(950f, 330f, t), 1.2f, 1.2f * Hump(Mathf.Pow(t, 0.45f))));
        HookSound.Voice(sound, 0.8f, 2.4f, 1.1f, t => (64f - 18f * t, 0.35f, 0.3f * Hump(t)));
        return sound;
    }

    static float[] Clicks()
    {
        float[] sound = Empty(0.4f);
        Iron(sound, 0f, R(1500f, 1700f), 46f, 1f);
        Iron(sound, 0.035f, R(2300f, 2600f), 60f, 0.5f);
        return sound;
    }

    static float[] StrapFalls()
    {
        float[] sound = Empty(0.9f);
        Hiss(sound, 0f, 0.24f, t => (Mathf.Lerp(1500f, 700f, t), 1.4f, 0.6f * Hump(t)));
        Thud(sound, 0.26f, 210f, 40f, 0.6f);
        Iron(sound, 0.27f, R(900f, 1050f), 26f, 0.5f);
        Iron(sound, 0.36f, R(900f, 1050f), 32f, 0.25f);
        return sound;
    }

    static float[] StrapSlaps()
    {
        float[] sound = Empty(1f);
        Burst(sound, 0f, 1500f, 0.7f, 60f, 1.3f);
        Thud(sound, 0f, 140f, 26f, 0.8f);
        HookSound.Voice(sound, 0.09f, 0.4f, 1f, t => (150f + 50f * Hump(t), 0.45f * Hump(t), 0.7f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    static float[] Stirs()
    {
        float[] sound = Empty(1.4f);
        Hiss(sound, 0f, 0.6f, t => (1300f, 0.9f, 0.4f * Hump(t)));
        HookSound.Voice(sound, 0.15f, 0.9f, 1f, t => (92f - 18f * t, 0.25f * Hump(t), 0.6f * Hump(t)));
        return sound;
    }

    static float[] Thanks()
    {
        float[] said = Babble.Say(new Line { Who = Speaker.Guest, Text = "Thank you." }, 1651), sound = Empty(3f);
        int from = (int)(0.9f * Rate);
        Hiss(sound, 0f, 0.85f, t => (Mathf.Lerp(600f, 1400f, t), 3f, 0.5f * Hump(t)));
        for (int i = 0; i < said.Length && from + i < sound.Length; i++) sound[from + i] += said[i];
        Hiss(sound, 1.9f, 1f, t => (Mathf.Lerp(1100f, 400f, t), 1.4f, 0.5f * Hump(Mathf.Sqrt(t))));
        return sound;
    }

    // ---- The cellar

    static float[] Bumps()
    {
        float[] sound = Empty(1.4f);
        Thud(sound, 0f, R(62f, 72f), 12f, 1.2f);
        foreach ((float tone, float ring, float size) in Cask) Ring(sound, 0f, tone * R(0.97f, 1.03f), ring, size * 0.7f);
        Hiss(sound, 0.05f, 0.5f, t => (430f, 1.6f, 0.5f * Hump(t)));
        return sound;
    }

    // Heavy, soft and wet, and last of all a heel.
    static float[] Inside()
    {
        float[] sound = Empty(0.8f);
        Thud(sound, 0f, R(84f, 98f), 17f, 1f);
        Hiss(sound, 0f, 0.3f, t => (520f, 1.8f, 0.6f * Hump(t)));
        Thud(sound, R(0.13f, 0.18f), 190f, 34f, 0.45f);
        return sound;
    }

    static float[] Handles()
    {
        float[] sound = Empty(0.6f);
        Rub(sound, 0f, 0.2f, Handle, t => (30f, Hump(t)), 1f, 0.5f);
        Iron(sound, 0.18f, R(700f, 800f), 24f, 0.6f);
        return sound;
    }

    static float[] Scoops()
    {
        float[] sound = Empty(1f);
        Hiss(sound, 0f, 0.5f, t => (Mathf.Lerp(380f, 800f, t), 1.3f, 0.8f * Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 9; i++) Glide(sound, R(0f, 0.55f), R(150f, 260f), R(340f, 600f), 0.08f, 26f, R(0.25f, 0.6f));
        return sound;
    }

    static float[] Pours()
    {
        float[] sound = Empty(1.9f);
        Hiss(sound, 0f, 1f, t => (Mathf.Lerp(1100f, 650f, t), 0.8f, Hump(Mathf.Sqrt(t))));
        for (int i = 0; i < 18; i++) Glide(sound, R(0.1f, 1.5f), R(180f, 420f), R(400f, 900f), 0.07f, 26f, R(0.15f, 0.45f));
        return sound;
    }
}
