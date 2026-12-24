using UnityEditor;
using UnityEngine;
using static SoundKit;

// Gerald's coins and rope, what his things do, the locks, and the bang.
public static class ShopSound
{
    [MenuItem("Hotel/Parts/Gerald sounds")]
    static void MakeAll() => Debug.Log(Make());

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        batch.Four("Coins ring", 0.4f, () => InRoom(Coins(), 1.6f, 0.6f, 0.12f));
        batch.Four("Rope creaks", 0.35f, () => InRoom(Rope(), 2.4f, 0.6f, 0.15f));
        batch.Air("Rain on the sill", 0.05f, () => Blow(9f, ear => Rain()));
        batch.Short("Torch clicks", 0.35f, () => InRoom(Click(), 0.4f, 0.4f, 0.08f));
        batch.Short("Goggles whine", 0.2f, () => InRoom(Whine(), 1.4f, 0.4f, 0.05f));
        batch.Four("Horn blows", 0.9f, () => InRoom(Horn(), 3f, 2.6f, 0.35f));
        batch.Four("Broom swishes", 0.35f, () => InRoom(Swish(), 0.9f, 0.6f, 0.1f));
        batch.Short("Broom breaks", 0.8f, () => InRoom(Snap(true), 1.8f, 1.8f, 0.3f));
        batch.Air("Seal hums", 0.1f, () => Blow(6f, ear => Hum(ear)));
        batch.Short("Seal opens", 0.8f, () => InRoom(Unseal(), 4f, 3f, 0.4f));
        batch.Air("Weld hiss", 0.12f, () => Blow(4f, ear => Arc()), AudioClipLoadType.DecompressOnLoad);
        batch.Short("Iron falls", 0.8f, () => InRoom(Plates(), 3.4f, 2.6f, 0.35f));
        batch.Four("Planks crack", 0.7f, () => InRoom(Snap(false), 1.8f, 2.2f, 0.3f));
        batch.Short("Planks fall", 0.85f, () => InRoom(Boards(), 3.4f, 2.6f, 0.35f));
        batch.Air("Fuse burns", 0.08f, () => Blow(4f, ear => Fuse()), AudioClipLoadType.DecompressOnLoad);
        batch.Short("Great bang", 0.98f, () => InRoom(Bang(), 9f, 5f, 0.5f));
        return batch.Report;
    }

    static float[] Coins()
    {
        float[] sound = Empty(1f);
        float at = 0.01f;
        for (int i = 0; i < 6; i++)
        {
            float tone = R(3100f, 5200f);
            foreach ((float ratio, float size) in new[] { (1f, 1f), (1.53f, 0.6f), (2.31f, 0.3f) }) Ring(sound, at, tone * ratio, 22f, size * R(0.5f, 1f) / (1f + i * 0.4f));
            Burst(sound, at, 5200f, 2f, 160f, 0.3f);
            at += R(0.05f, 0.13f);
        }
        return sound;
    }

    static float[] Rope()
    {
        float[] sound = Empty(1.9f);
        Rub(sound, 0f, 1.7f, Plank, t => (Mathf.Lerp(16f, 34f, Hump(t)), Hump(t)), R(0.9f, 1.25f), 0.7f);
        return sound;
    }

    static System.Func<float, float, float> Rain()
    {
        Filter wide = new Filter(), low = new Filter(), drop = new Filter();
        float hit = 0f;
        return (t, noise) =>
        {
            wide.Pass(noise, 3400f, 0.6f);
            low.Pass(noise, 700f, 0.7f);
            if (R(0f, 1f) < 0.0007f) hit = R(0.3f, 1f);
            hit *= 0.994f;
            drop.Pass(noise * hit, 1500f, 4f);
            return wide.Band * 0.3f + low.Band * 0.25f + drop.Band;
        };
    }

    static float[] Click()
    {
        float[] sound = Empty(0.25f);
        Burst(sound, 0f, 2600f, 3f, 260f, 1f);
        Burst(sound, 0.045f, 1700f, 3f, 200f, 0.7f);
        return sound;
    }

    // A capacitor that has seen better years.
    static float[] Whine()
    {
        float[] sound = Empty(1.1f);
        Glide(sound, 0.03f, 900f, 5600f, 0.7f, 3f, 0.5f);
        Burst(sound, 0f, 2100f, 3f, 220f, 1f);
        return sound;
    }

    // Two reeds that never agreed, squeezed out of a cracked ball.
    static float[] Horn()
    {
        float[] sound = Empty(0.85f);
        Filter bell = new Filter(), high = new Filter();
        float one = 0f, two = 0f, tone = R(205f, 222f);
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, push = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((0.72f - t) / 0.14f), bend = 1f - 0.13f * Mathf.Exp(-t * 34f) - 0.1f * Mathf.Clamp01((t - 0.55f) / 0.2f);
            one = (one + tone * bend / Rate) % 1f;
            two = (two + tone * 1.257f * bend / Rate) % 1f;
            float buzz = (one < 0.32f ? 1f : -0.47f) + (two < 0.3f ? 0.8f : -0.34f) + R(-0.12f, 0.12f);
            bell.Pass(buzz * push, 760f, 1.5f);
            high.Pass(buzz * push, 1900f, 2.4f);
            sound[i] = (float)System.Math.Tanh(bell.Band * 1.4f + high.Band * 0.9f);
        }
        return sound;
    }

    static float[] Swish()
    {
        float[] sound = Empty(0.6f);
        float tone = R(700f, 1000f);
        Hiss(sound, 0.08f, 0.32f, t => (Mathf.Lerp(tone * 0.6f, tone * 2.2f, Hump(t)), 1.2f, Hump(t) * Hump(t)));
        return sound;
    }

    static float[] Snap(bool isThin)
    {
        float[] sound = Empty(1f);
        float at = 0f;
        for (int i = 0; i < (isThin ? 3 : 5); i++)
        {
            foreach ((float tone, float ring, float size) in Plank) Ring(sound, at, tone * (isThin ? 1.7f : 0.8f) * R(0.9f, 1.1f), ring * 4f, size * (i == 0 ? 1f : 0.5f));
            Burst(sound, at, isThin ? 2400f : 1300f, 0.9f, 60f, i == 0 ? 1.4f : 0.6f);
            at += R(0.02f, 0.09f);
        }
        if (!isThin) Thud(sound, 0f, 95f, 22f, 0.8f);
        return sound;
    }

    static System.Func<float, float, float> Hum(int ear)
    {
        var breath = new Filter();
        return (t, noise) =>
        {
            breath.Pass(noise, 420f + 160f * Mathf.Sin(t * 2.1f + ear), 5f);
            float low = 0f;
            // Whole turns in 6 s, otherwise the loop ticks.
            for (int k = 1; k <= 4; k++) low += Mathf.Sin(Circle * (55f * k + 0.5f * k * ear) * t) / k;
            return low * 0.4f * (0.8f + 0.2f * Mathf.Sin(Circle * 6f * t)) + breath.Band * 0.8f;
        };
    }

    // Everything that was held in goes out at once.
    static float[] Unseal()
    {
        float[] sound = Empty(2.2f);
        Hiss(sound, 0f, 1.6f, t => (Mathf.Lerp(2600f, 240f, t), 1.2f, Mathf.Exp(-t * 3f)));
        Glide(sound, 0f, 190f, 42f, 0.8f, 2.4f, 1f);
        Thud(sound, 0.05f, 58f, 7f, 1f);
        return sound;
    }

    static System.Func<float, float, float> Arc()
    {
        Filter spit = new Filter(), body = new Filter();
        float now = 0f;
        return (t, noise) =>
        {
            if (R(0f, 1f) < 0.004f) now = R(0.4f, 1.6f);
            now = Mathf.Lerp(now, 0.35f, 0.003f);
            spit.Pass(noise * now, 4300f, 0.7f);
            body.Pass(noise * now, 1100f, 1f);
            return spit.Band + body.Band * 0.6f + Mathf.Sin(Circle * 100f * t) * 0.12f;
        };
    }

    static float[] Plates()
    {
        float[] sound = Empty(2f);
        float at = 0f;
        for (int i = 0; i < 6; i++)
        {
            Iron(sound, at, R(190f, 420f), 5f + i * 2f, 1f / (1f + i * 0.35f));
            Thud(sound, at, 90f, 20f, 0.6f / (1f + i));
            at += R(0.09f, 0.26f);
        }
        return sound;
    }

    static float[] Boards()
    {
        float[] sound = Empty(2.2f);
        float at = 0f;
        for (int i = 0; i < 9; i++)
        {
            foreach ((float tone, float ring, float size) in Plank) Ring(sound, at, tone * R(0.55f, 0.95f), ring * 2.4f, size * 0.7f / (1f + i * 0.15f));
            Thud(sound, at, R(70f, 110f), 18f, 0.8f);
            at += R(0.06f, 0.22f);
        }
        return sound;
    }

    static System.Func<float, float, float> Fuse()
    {
        Filter high = new Filter(), low = new Filter();
        float now = 0.5f;
        return (t, noise) =>
        {
            now = Mathf.Lerp(now, R(0f, 1f), 0.006f);
            if (R(0f, 1f) < 0.0012f) now = 1.7f;
            high.Pass(noise * now, 5200f, 0.8f);
            low.Pass(noise * now, 1800f, 1f);
            return high.Band + low.Band * 0.4f;
        };
    }

    // First the air, then the wood and the iron, for a long time.
    static float[] Bang()
    {
        float[] sound = Empty(5f);
        Filter low = new Filter(), body = new Filter();
        for (int i = 0; i < sound.Length; i++)
        {
            float t = i / (float)Rate, noise = R(-1f, 1f);
            low.Pass(noise, 90f * Mathf.Exp(-t * 0.6f) + 30f, 0.8f);
            body.Pass(noise, 900f * Mathf.Exp(-t * 5f) + 120f, 0.7f);
            sound[i] = (float)System.Math.Tanh((noise * Mathf.Exp(-t * 26f) * 1.6f + body.Band * Mathf.Exp(-t * 3.4f) * 2.4f + low.Band * Mathf.Exp(-t * 1.1f) * 4f + Mathf.Sin(Circle * (30f * t + 9f * (1f - Mathf.Exp(-t * 7f)))) * Mathf.Exp(-t * 2.2f) * 1.6f) * 1.5f);
        }
        for (int k = 0; k < 16; k++)
        {
            float at = 0.5f + Mathf.Pow(R(0f, 1f), 1.5f) * 2.8f;
            if (k % 2 == 0) Iron(sound, at, R(260f, 900f), 8f, 0.22f / (1f + at));
            else Thud(sound, at, R(80f, 150f), 22f, 0.35f / (1f + at));
        }
        return sound;
    }
}
