using System;
using UnityEngine;

// Everything of the giant below his head: a throat, a collar that is too tight, a bow tie, and the neat uniform with gold on it.
public static class GiantBody
{
    const float Size = 0.8f, Torso = 0.66f;
    static readonly Vector3 chest = V(0f, -0.524f, -0.055f);
    static readonly Quaternion lean = Quaternion.Euler(5f, 0f, 0f);

    public static readonly Paint Uniform = Paint.Of("#5a171d", 0.16f).With(Pattern.Weave, "#1d070a", 0.62f), Gold = Paint.Of("#8a6a30", 0.55f, 0.85f), Thread = Paint.Of("#c29a4c", 0.3f).With(Pattern.Weave, "#5a3f16", 1.2f), Linen = Paint.Of("#b8b09a", 0.12f).With(Pattern.Weave, "#5b5038", 1.25f),
        Bow = Paint.Of("#5c141b", 0.55f).With(Pattern.Weave, "#1a0508", 2.2f), Neck = Paint.Of("#5b5145", 0.28f).With(Pattern.Meat, "#2f1a20", 1f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Where an arm turns, from his neck.
    public static Vector3 Shoulder(float side) => chest + lean * V(side * 0.2f, Torso - 0.095f, 0f) * Size;

    static float Bell(float far, float wide) => Mathf.Exp(-far * far / (wide * wide));

    // Cord of two strands.
    public static void Braid(Sculpt sculpt, int steps, float thick, Func<float, Vector3> path)
    {
        for (int strand = 0; strand < 2; strand++)
        {
            var own = new Vector3[steps];
            for (int i = 0; i < steps; i++)
            {
                float t = i / (steps - 1f), turn = i * Mathf.PI * 0.5f + strand * Mathf.PI;
                Vector3 along = (path(Mathf.Min(1f, t + 0.01f)) - path(Mathf.Max(0f, t - 0.01f))).normalized, x = Vector3.Cross(along, V(0.21f, 0.13f, 0.97f)).normalized, y = Vector3.Cross(along, x);
                own[i] = path(t) + (x * Mathf.Cos(turn) + y * Mathf.Sin(turn)) * thick * 0.55f;
            }
            sculpt.Tube(Thread, own, _ => thick * 0.72f, 4);
        }
    }

    public static GiantCast Build()
    {
        var cast = new GiantCast();
        // A collar that stands up, with two corners that were folded down with a ruler.
        var linen = new Sculpt();
        linen.Away(V(0f, 0.02f, 0f), Linen, 9, 49, (r, c) =>
        {
            float angle = Mathf.Lerp(8f, 352f, c) * Mathf.Deg2Rad, high = Mathf.Lerp(0f, 0.043f, Mathf.Clamp01(r * 1.5f)), over = Mathf.Clamp01((r - 0.667f) * 3f);
            float wide = 0.0545f + (r < 0.667f ? 0.0016f * Mathf.Clamp01(r * 6f) : 0f) + 0.0045f * over;
            return V(Mathf.Sin(angle) * wide, 0.006f + high - 0.016f * over * (0.35f + 0.65f * Bell(Mathf.Min(angle, 2f * Mathf.PI - angle) - 0.35f, 0.45f)), 0.001f + Mathf.Cos(angle) * wide);
        }, (p, n, r, c) => Linen.Color * (1f - 0.45f * Bell(r - 0.667f, 0.08f) * (0.5f + Flesh.Noise(p, 80f))));
        cast.Add(linen, int.MaxValue, p => 0.25f + 0.6f * Mathf.Clamp01((p.y - 0.038f) / 0.012f));

        // The bow, exactly straight.
        var bow = new Volume();
        foreach (float side in GiantHead.Sides)
            bow.Ball(V(side * 0.027f, 0.022f, 0.066f), V(0.026f, 0.0165f, 0.008f), 0.006f).Ball(V(side * 0.045f, 0.022f, 0.0655f), V(0.0125f, 0.0215f, 0.0068f), 0.012f).Ball(V(side * 0.041f, 0.018f, 0.0585f), V(0.019f, 0.017f, 0.0045f), 0.001f);
        bow.Block(V(0f, 0.022f, 0.069f), V(0.0088f, 0.0098f, 0.0072f), 0.005f, 0.002f);
        bow.Fold(p => 0.0021f * Mathf.Sin(Mathf.Atan2(p.y - 0.022f, Mathf.Abs(p.x) - 0.002f) * 13f) * Bell(Mathf.Abs(p.x) - 0.018f, 0.016f)).Fold(p => 0.0012f * Bell(Mathf.Abs(p.x) - 0.0095f, 0.0016f));
        var silk = new Sculpt();
        bow.Fine(silk, Bow, 0.0019f);
        silk.Shade(0, (p, n, c) => c * (0.6f + 0.55f * Mathf.Clamp01(Mathf.Abs(p.x) / 0.03f)));
        cast.Add(silk, 2200);

        Jacket(cast);
        return cast;
    }

    // Strings and a throat. From the collar up it goes along with the head, or it comes out under his chin when he looks up.
    public static GiantCast Throat()
    {
        var throat = new Volume().Limb(V(0f, -0.04f, 0f), V(0f, 0.14f, -0.014f), 0.047f, 0.038f).Ball(V(0f, 0.05f, 0.036f), V(0.0105f, 0.015f, 0.01f), 0.01f);
        foreach (float side in GiantHead.Sides) throat.Limb(V(side * 0.014f, -0.04f, 0.036f), V(side * 0.034f, 0.13f, -0.008f), 0.0095f, 0.009f, 0.008f);
        throat.Fold(p => 0.0011f * Mathf.Sin(p.y * 620f + 2f * Mathf.Sin(p.x * 60f)) * Bell(p.y - 0.09f, 0.04f));
        var skin = new Sculpt();
        throat.Fine(skin, Neck, 0.0032f);
        return new GiantCast().Add(skin, 2000, null, p => p.y < 0.03f ? GiantCast.Between(0, 1, Mathf.SmoothStep(0f, 1f, (p.y + 0.015f) / 0.045f)) : GiantCast.Between(1, 2, Mathf.SmoothStep(0f, 1f, (p.y - 0.03f) / 0.045f)));
    }

    static void Jacket(GiantCast cast)
    {
        var jacket = new Volume()
            .Ball(V(0f, 0.12f, 0f), V(0.128f, 0.2f, 0.09f))
            .Ball(V(0f, Torso * 0.68f, 0f), V(0.178f, 0.2f, 0.112f), 0.1f)
            .Limb(V(-0.19f, Torso - 0.085f, -0.01f), V(0.19f, Torso - 0.085f, -0.01f), 0.068f, 0.068f, 0.06f)
            .Ring(V(0f, -0.045f, 0f), 0.135f, 0.095f, 0.022f, 0.06f, 1.8f)
            .Limb(V(0f, Torso - 0.05f, 0f), V(0f, Torso + 0.01f, 0.01f), 0.075f, 0.062f, 0.03f);
        jacket.Cut(V(0f, -0.075f, 0f), Vector3.down, 0.01f);
        // Tight at the buttons, loose under the arms.
        jacket.Rumple(0.03f, 0.05f, 0.007f, 0.045f, 1f);
        foreach (float side in GiantHead.Sides)
        {
            foreach (float y in new[] { 0.2f, 0.32f, 0.43f }) jacket.Crease(0.012f, 0.007f, V(side * 0.05f, y, 0.11f), V(side * 0.15f, y + 0.055f, 0.06f));
            // Where the sleeve was set in, and the folds that start there.
            jacket.Crease(0.0045f, 0.006f, V(side * 0.2f, Torso - 0.02f, 0.05f), V(side * 0.183f, Torso - 0.09f, 0.075f), V(side * 0.178f, Torso - 0.17f, 0.06f));
            for (int i = 0; i < 4; i++) jacket.Crease(0.009f, 0.006f, V(side * 0.19f, 0.49f - i * 0.06f, 0.06f), V(side * (0.25f + i * 0.008f), 0.455f - i * 0.075f, 0.066f));
        }
        // Down the middle it closes, one side over the other.
        jacket.Fold(p => p.z > 0.02f ? -0.0035f * Mathf.SmoothStep(0f, 1f, (p.x + 0.004f) / 0.004f) * Mathf.SmoothStep(0f, 1f, (0.09f - p.x) / 0.05f) : 0f);
        jacket.Fold(p => 0.0035f * (Flesh.Noise(p, 13f) - 0.5f));

        var cloth = new Sculpt();
        jacket.Fine(cloth, Uniform, 0.0075f);
        // It has been brushed every evening, but not everything comes out.
        cloth.Stain(0, "#1b0a0b", 0.65f, V(-0.09f, 0.42f, 0.1f), V(0.05f, 0.08f, 0.06f));
        cloth.Stain(0, "#1b0a0b", 0.55f, V(0.06f, 0.56f, 0.1f), V(0.035f, 0.03f, 0.05f));
        cloth.Shade(0, (p, n, c) => c * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(jacket.At(p + n * 0.02f) / 0.018f)));
        cloth.Move(0, chest, lean, Size);
        cast.Add(cloth, 5000, p => 0.3f + 0.5f * Flesh.Noise(p, 15f));

        var gold = new Sculpt();
        foreach (float side in GiantHead.Sides)
        {
            for (int i = 0; i < 5; i++)
            {
                float y = 0.06f + i * 0.095f, x = 0.04f + i * 0.0135f;
                Vector3 at = jacket.Touch(V(side * x, y, 0.6f), Vector3.back), normal = jacket.Normal(at);
                // One of them hangs by its thread.
                if (side > 0f && i == 3)
                {
                    normal = (normal + V(0.3f, -0.9f, 0f)).normalized;
                    gold.Tube(Uniform, 0.0009f, 4, at, at + V(0.002f, -0.006f, 0.008f), at + V(0.004f, -0.018f, 0.01f));
                    at += V(0.004f, -0.018f, 0.01f);
                }
                gold.Lathe(Gold, at - normal * 0.002f, normal, 18, new Vector2(0.0145f, 0f), new Vector2(0.0162f, 0.0022f), new Vector2(0.0158f, 0.005f), new Vector2(0.0128f, 0.0066f), new Vector2(0.0122f, 0.0056f), new Vector2(0.008f, 0.0094f), new Vector2(0f, 0.0108f));
                if (side > 0f) continue;
                var cord = new Vector3[25];
                for (int k = 0; k < cord.Length; k++) cord[k] = jacket.Touch(V(Mathf.Lerp(-x, x, k / 24f), y - Mathf.Sin(k / 24f * Mathf.PI) * 0.008f, 0.6f), Vector3.back) + V(0f, 0f, 0.002f);
                Braid(gold, 27, 0.0034f, t => Flesh.On(cord, t));
            }
        }
        // The edge of the collar of the jacket.
        Braid(gold, 66, 0.0042f, t => V(Mathf.Sin(t * 2f * Mathf.PI) * 0.0765f, Torso + 0.02f, 0.01f + Mathf.Cos(t * 2f * Mathf.PI) * 0.0765f));
        gold.Move(0, chest, lean, Size);
        cast.Add(gold);
    }

    // A fringed shoulder piece, the fringe of twisted cord. It turns in the shoulder.
    public static GiantCast Pad(float side)
    {
        var cast = new GiantCast();
        Vector3 top = V(side * 0.212f, Torso - 0.014f, -0.004f), from = chest - Shoulder(side);
        var pad = new Volume().Ball(top, V(0.068f, 0.016f, 0.062f), 0.01f, Quaternion.Euler(0f, 0f, side * -16f));
        // Wound in rings, like a snail.
        pad.Fold(p => 0.0021f * Mathf.Sin(new Vector2((p.x - top.x) / 1.1f, p.z - top.z).magnitude * 620f) * Mathf.Clamp01((p.y - top.y + 0.012f) / 0.01f));
        var coil = new Sculpt();
        pad.Fine(coil, Thread, 0.0028f);
        coil.Shade(0, (p, n, c) => c * (0.6f + 0.4f * Mathf.Sin(new Vector2((p.x - top.x) / 1.1f, p.z - top.z).magnitude * 620f + Mathf.PI)));
        coil.Move(0, from, lean, Size);
        cast.Add(coil, 1300, p => 0.4f);
        var gold = new Sculpt();
        for (int i = 0; i < 14; i++)
        {
            float angle = Mathf.Lerp(-88f, 88f, i / 13f) * Mathf.Deg2Rad, length = (i == 9 ? 0.017f : 0.05f) + 0.004f * Mathf.Sin(i * 4f);
            Vector3 root = top + V(side * Mathf.Cos(angle) * 0.063f, -0.013f - 0.008f * Mathf.Cos(angle), Mathf.Sin(angle) * 0.059f);
            gold.Tube(Thread, new[] { root, root + V(side * 0.01f, -length * 0.4f, 0f), root + V(side * 0.012f, -length, 0.002f * Mathf.Sin(i * 3f)) }, t => 0.0052f + 0.0014f * Mathf.Sin(t * 9f), 4);
        }
        gold.Move(0, from, lean, Size);
        return cast.Add(gold);
    }

    // From the shoulder at the origin down to the elbow, round at both ends so that it can turn in them.
    public static GiantCast UpperArm(float side) => Tube(-Giant.UpperLong, 0.0585f, 0.0485f, side, 0.045f - Giant.UpperLong);

    // For an arm without a hand, from the elbow at the origin down.
    public static GiantCast Empty(float side) => Tube(-Giant.ForeLong, 0.0505f, 0.04f, side + 5f, -0.045f);

    static GiantCast Tube(float end, float wide, float narrow, float seed, float pushed)
    {
        var arm = new Volume().Limb(Vector3.zero, V(0f, end, 0f), wide, narrow).Rumple(pushed, 0.045f, 0.004f, 0.022f, seed);
        // The seam down the back.
        arm.Fold(p => 0.0014f * (Flesh.Noise(p, 26f) - 0.5f) + 0.0014f * Bell(Mathf.Atan2(p.x, -p.z), 0.06f));
        var cloth = new Sculpt();
        arm.Fine(cloth, Uniform, 0.0042f);
        cloth.Shade(0, (p, n, c) => c * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(arm.At(p + n * 0.014f) / 0.0125f)));
        return new GiantCast().Add(cloth, 2800, p => 0.3f + 0.5f * Flesh.Noise(p, 20f));
    }

    // Below the hips at the origin: a coat to the knees, trousers with a stripe, and shoes that shine.
    public static GiantCast Legs()
    {
        const float Knee = -0.5f, Ankle = -0.9f, Floor = -0.95f;
        var cast = new GiantCast();
        var coat = new Volume().Ball(Vector3.zero, V(0.13f, 0.1f, 0.102f)).Limb(V(-0.045f, -0.1f, -0.012f), V(-0.09f, Knee, -0.035f), 0.095f, 0.115f, 0.05f).Limb(V(0.045f, -0.1f, -0.012f), V(0.09f, Knee, -0.035f), 0.095f, 0.115f, 0.05f);
        coat.Cut(V(0f, Knee, 0f), Vector3.down, 0.006f).Drape(Knee, 0.3f, 0.016f, 11, 2f).Crease(0.008f, 0.02f, V(0f, -0.06f, 0.11f), V(0f, Knee, 0.1f)).Fold(p => 0.004f * (Flesh.Noise(p, 13f) - 0.5f));
        var cloth = new Sculpt();
        coat.Fine(cloth, Uniform, 0.008f);
        cloth.Shade(0, (p, n, c) => c * Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(coat.At(p + n * 0.02f) / 0.018f)) * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01((p.y - Knee) / 0.25f)));
        cast.Add(cloth, 4200, p => 0.3f + 0.5f * Flesh.Noise(p, 15f));

        var trousers = new Volume();
        var shoes = new Volume();
        foreach (float side in GiantHead.Sides)
        {
            trousers.Limb(V(side * 0.075f, Knee + 0.12f, -0.03f), V(side * 0.085f, Ankle, -0.03f), 0.068f, 0.048f, 0.001f);
            shoes.Limb(V(side * 0.087f, Floor + 0.034f, -0.03f), V(side * 0.105f, Floor + 0.03f, 0.1f), 0.044f, 0.036f, 0.001f);
        }
        trousers.Cut(V(0f, Ankle - 0.01f, 0f), Vector3.down).Rumple(Ankle + 0.05f, 0.07f, 0.008f, 0.04f, 1f);
        shoes.Cut(V(0f, Floor, 0f), Vector3.down);
        var legs = new Sculpt();
        trousers.Fine(legs, Uniform.Times(0.5f), 0.008f);
        cast.Add(legs, 1400, p => 0.4f);
        var leather = new Sculpt();
        shoes.Fine(leather, Paint.Of("#0f0b0a", 0.8f), 0.006f);
        cast.Add(leather, 900);

        var gold = new Sculpt();
        Vector3[] hem = coat.Around(V(0f, Knee + 0.02f, 0f), 64);
        Braid(gold, 90, 0.0042f, t => Flesh.On(hem, t));
        return cast.Add(gold);
    }
}
