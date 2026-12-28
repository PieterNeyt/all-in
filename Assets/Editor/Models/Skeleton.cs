using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Stonework;

// The bones of somebody who sits, for whoever is looked at from close by. Every bone has the shape it really has: ends that are wider than the middle, vertebrae with a spine, ribs that go down to the front.
// Rusted wire holds them together: somebody put them back in their chairs.
public static class Skeleton
{
    public static readonly Paint Bone = Paint.Of("#83735a", 0.22f).With(Pattern.Metal, "#4a3d28", 3f), Wire = Paint.Of("#43281b", 0.2f, 0.4f).With(Pattern.Metal, "#1f110c", 4f), Skin = Paint.Of("#33261c", 0.3f).With(Pattern.Leather, "#160f0a", 3f);
    static readonly Color Dirt = new Color(0.03f, 0.022f, 0.014f);

    // Brown in the hollows and below, and stains that ran down. What: another number for another body.
    public static void Old(Sculpt s, int from, int what) => s.Shade(from, (at, way, color) =>
    {
        float stain = Mathf.SmoothStep(0f, 1f, (Field(at, 0.07f, what) - 0.42f) / 0.25f), run = Field(V(at.x * 7f, at.y, at.z * 7f), 0.33f, what + 1), below = Mathf.Clamp01(-way.y);
        return Color.Lerp(color, Dirt, Mathf.Clamp01(0.5f * stain + 0.35f * below + 0.3f * Mathf.Clamp01(run * 2f - 1f))) * Mathf.Lerp(0.8f, 1.15f, Field(at, 0.21f, what + 2));
    });

    // A block between two places, its first half size along aside.
    public static void Wedge(Sculpt s, Paint paint, Vector3 from, Vector2 half, Vector3 to, Vector2 toHalf, Vector3 aside)
    {
        Vector3 way = (to - from).normalized;
        s.Prism(paint, from, half, from + Vector3.up * (to - from).magnitude, toHalf, Quaternion.LookRotation(Vector3.Cross(aside, way), way));
    }

    // From one joint to the other. The first end is a ball aside or a flat one, the last has two knuckles.
    public static void Long(Sculpt s, Vector3 from, Vector3 to, float thick, Vector3 aside)
    {
        Vector3 way = (to - from).normalized;
        aside = Vector3.ProjectOnPlane(aside, way).normalized;
        float far = (to - from).magnitude;
        // The shaft is bowed a little and three-sided, as a shin is.
        Lean.Cord(s, Bone, new[] { 0f, 0.05f, 0.14f, 0.35f, 0.65f, 0.86f, 0.95f, 1f }.Select(t => from + way * far * t + Vector3.Cross(way, aside) * (0.02f * far * Mathf.Sin(t * Mathf.PI))).ToArray(),
            t => thick * (0.72f + 0.85f * Mathf.Pow(Mathf.Abs(2f * t - 1f), 3f)), 6);
        foreach (float side in Sides)
        {
            DrugParts.Egg(s, Bone, to + aside * side * thick * 0.95f - way * thick * 0.3f, Vector3.one * thick * 1.15f, null, 4, 6);
            DrugParts.Egg(s, Bone, from + aside * side * thick * 0.8f + way * thick * 0.3f, Vector3.one * thick * (side > 0f ? 1.25f : 0.9f), null, 4, 6);
        }
    }

    // The two bones below an elbow or a knee: how thick the one and the other is.
    public static void Pair(Sculpt s, Vector3 from, Vector3 to, float one, float other, Vector3 aside)
    {
        aside = Vector3.ProjectOnPlane(aside, to - from).normalized;
        Long(s, from + aside * other * 0.6f, to + aside * other * 0.6f, one, aside);
        Long(s, from - aside * one * 1.7f + (to - from) * 0.04f, to - aside * one * 1.3f, other, aside);
    }

    // Four turns around a joint, and an end that sticks out.
    public static void Wired(Sculpt s, Vector3 at, Vector3 way, float size)
    {
        way.Normalize();
        Vector3 x = Vector3.Cross(way, Mathf.Abs(way.y) > 0.9f ? Vector3.right : Vector3.up).normalized, y = Vector3.Cross(way, x);
        Vector3 On(int i) => at + (x * Mathf.Cos(i * 1.2f) + y * Mathf.Sin(i * 1.2f)) * size + way * (i - 7) * 0.0016f;
        Lean.Cord(s, Wire, Enumerable.Range(0, 15).Select(On).Append(On(15) + x * size * 0.9f + way * 0.012f).ToArray(), _ => 0.0014f, 3);
    }

    // Eight little ones and five fingers with their knuckles. Fingers along +y of the turn, they close towards its +z. Closed: 0 is straight. Thumb: on which side.
    public static void Hand(Sculpt s, Vector3 wrist, Quaternion turn, float closed, float thumb)
    {
        for (int i = 0; i < 6; i++) DrugParts.Egg(s, Bone, wrist + turn * V(-0.013f + 0.013f * (i % 3), 0.008f + 0.013f * (i / 3), 0f), V(0.0085f, 0.0085f, 0.007f), null, 3, 5);
        float[] lengths = { 0.8f, 0.97f, 1.05f, 0.95f };
        for (int i = 0; i < 4; i++) Finger(s, wrist + turn * V(-0.018f + 0.012f * i, 0.028f, 0f), turn * Quaternion.Euler(0f, 0f, 7f - 5f * i), lengths[i] * 0.078f, closed + 6f * i);
        Finger(s, wrist + turn * V(thumb * 0.018f, 0.014f, 0.004f), turn * Quaternion.Euler(18f, 0f, -thumb * 42f), 0.056f, closed * 0.5f);
    }

    static void Finger(Sculpt s, Vector3 from, Quaternion turn, float length, float closed)
    {
        // The bone in the palm, and three that bend. Wide at every joint.
        float[] parts = { 0.86f, 0.55f, 0.36f, 0.26f };
        var path = new List<Vector3>();
        var wide = new List<float>();
        for (int i = 0; i < parts.Length; i++)
        {
            Vector3 way = turn * Vector3.up * length * parts[i];
            foreach ((float t, float size) in new[] { (0f, 1.35f), (0.22f, 0.8f), (0.8f, 0.72f) })
            {
                path.Add(from + way * t);
                wide.Add(0.0052f * size * (1f - 0.13f * i));
            }
            from += way;
            turn *= Quaternion.Euler(closed, 0f, 0f);
        }
        path.Add(from);
        wide.Add(0.0015f);
        Lean.Cord(s, Bone, path, t => wide[Mathf.RoundToInt(t * (path.Count - 1))], 5);
    }

    // Twelve pairs would be one more than there is room for: ten, the last two float. From the neck to the hips along that line; forward is where the breastbone is.
    public static void Chest(Sculpt s, Vector3 neck, Vector3 hips, Vector3 forward)
    {
        Vector3 up = (neck - hips).normalized, right = Vector3.Cross(up, forward).normalized;
        forward = Vector3.Cross(right, up);
        float high = (neck - hips).magnitude;
        Vector3 Spine(float t) => Vector3.Lerp(neck, hips, t) - forward * (0.045f * Mathf.Sin(Mathf.Clamp01(t * 1.5f) * Mathf.PI) - 0.022f * Mathf.Sin(Mathf.Clamp01(t * 3f - 2f) * Mathf.PI));
        for (int i = 0; i < 17; i++)
        {
            float t = i / 16f, size = Mathf.Lerp(0.8f, 1.35f, t);
            Vector3 at = Spine(t);
            s.Lathe(Bone, at - up * high * 0.022f, up, 6, H(0.017f * size, 0f), H(0.0135f * size, high * 0.021f), H(0.017f * size, high * 0.042f));
            // Its spine, and an arm to both sides.
            Wedge(s, Bone, at - forward * 0.012f * size, H(0.005f, 0.008f), at - forward * 0.044f * size - up * 0.018f, H(0.003f, 0.006f), right);
            foreach (float side in Sides) Wedge(s, Bone, at - forward * 0.012f, H(0.006f, 0.005f), at - forward * 0.02f + right * side * 0.036f * size, H(0.004f, 0.004f), up);
        }
        float[] wide = { 0.062f, 0.088f, 0.106f, 0.119f, 0.127f, 0.129f, 0.127f, 0.12f, 0.108f, 0.09f };
        Vector3 Breast(float t) => Spine(0.06f + 0.36f * t) + forward * (0.13f + 0.03f * t) - up * 0.045f;
        for (int i = 0; i < wide.Length; i++)
        {
            Vector3 root = Spine(0.05f + i * 0.058f);
            foreach (float side in Sides)
            {
                // One of them is broken off, on his left.
                bool isBroken = i == 5 && side < 0f;
                float end = isBroken ? 0.42f : i < 7 ? 0.97f : 0.92f - 0.2f * (i - 6);
                Vector3[] path = Enumerable.Range(0, 9).Select(k =>
                {
                    float a = k / 8f * end * Mathf.PI;
                    return root + right * side * Mathf.Sin(a) * wide[i] + forward * ((1f - Mathf.Cos(a)) * 0.5f * (0.105f + wide[i] * 0.5f)) - up * (0.055f * (1f - Mathf.Cos(a)) - 0.016f * Mathf.Sin(a));
                }).ToArray();
                Lean.Cord(s, Bone, path, t => 0.0072f - 0.0018f * t, 4);
            }
        }
        Wedge(s, Bone, Breast(1.05f), H(0.012f, 0.004f), Breast(0.35f), H(0.017f, 0.0055f), right);
        Wedge(s, Bone, Breast(0.33f), H(0.016f, 0.0055f), Breast(0f), H(0.026f, 0.0065f), right);
    }

    // Of both shoulders: the blade behind and the collar bone in front.
    public static void Shoulder(Sculpt s, Vector3 neck, Vector3 shoulder, float side)
    {
        Lean.Cord(s, Bone, new[] { neck + V(side * 0.015f, -0.055f, 0.075f), Vector3.Lerp(neck, shoulder, 0.45f) + V(0f, 0f, 0.075f), Vector3.Lerp(neck, shoulder, 0.75f) + V(0f, 0.018f, 0.03f), shoulder + V(0f, 0.022f, 0f) }, t => 0.0085f - 0.003f * Mathf.Sin(t * Mathf.PI), 5);
        Vector3 a = shoulder + V(-side * 0.012f, 0.012f, -0.022f), b = shoulder + V(-side * 0.1f, 0.01f, -0.066f), c = shoulder + V(-side * 0.075f, -0.14f, -0.078f);
        foreach (float z in Sides) Flat(s, Bone, V(-side * 0.35f, 0f, z), a, b, c, Vector3.Lerp(a, c, 0.5f) + V(-side * 0.012f, 0f, 0f));
        Lean.Cord(s, Bone, new[] { a, b + V(0f, -0.03f, -0.012f) }, t => Mathf.Lerp(0.011f, 0.004f, t), 4);
    }

    public static void Pelvis(Sculpt s, Vector3 hips)
    {
        var v = new Volume();
        foreach (float side in Sides)
            v.Limb(hips + V(side * 0.03f, 0.03f, -0.045f), hips + V(side * 0.11f, 0.085f, -0.02f), 0.024f, 0.017f).Limb(hips + V(side * 0.115f, 0.08f, -0.02f), hips + V(side * 0.075f, 0.005f, 0.02f), 0.018f, 0.023f)
                .Limb(hips + V(side * 0.075f, 0.005f, 0.02f), hips + V(side * 0.012f, -0.012f, 0.06f), 0.02f, 0.013f).Limb(hips + V(side * 0.075f, 0f, 0.01f), hips + V(side * 0.05f, -0.05f, -0.01f), 0.019f, 0.017f);
        v.Limb(hips + V(0f, 0.045f, -0.055f), hips + V(0f, -0.04f, -0.075f), 0.026f, 0.01f).Skin(s, Bone, 0.018f);
    }

    // The skull on the neck, with its own jaw around the hinge. Open in degrees.
    public static void Skull(Sculpt s, float open, int what)
    {
        int from = s.Count;
        Skulls.SkullOf(s, Bone, Vector3.zero, Quaternion.identity, false, 0.0125f);
        int jaw = s.Count;
        Skulls.JawOf(s, Bone, 0.0135f);
        s.Move(jaw, Skulls.JawHinge, Quaternion.Euler(open, 0f, 0f), 1f);
        for (int i = 0; i < 4; i++) s.Lathe(Bone, V(0f, -0.045f + 0.02f * i, -0.026f + 0.004f * i), Vector3.up, 6, H(0.016f, 0f), H(0.0125f, 0.009f), H(0.016f, 0.018f));
        // A crack over the crown, and what is left of his hair.
        Vector3 At(float x, float turn) { float a = turn * Mathf.Deg2Rad; return V(x, 0.135f + 0.0775f * Mathf.Cos(a), -0.018f + 0.0945f * Mathf.Sin(a)); }
        float[] bends = { 0.012f, 0.022f, 0.016f, 0.03f, 0.024f, 0.036f };
        for (int i = 0; i < 5; i++) Lean.Stroke(s, Wire.Times(0.25f), At(bends[i], 42f - i * 14f), At(bends[i + 1], 28f - i * 14f), V(0.1f, 1f, 0f), 0.0011f);
        Old(s, from, what);
        // It is dark in there, and grime sits between the teeth.
        s.Shade(from, (at, way, color) =>
        {
            float deep = Mathf.Max(0f, 0.094f - at.z), dark = 0f;
            if (at.z > 0.02f)
                foreach (float side in Sides)
                {
                    float eye = H((at.x - side * 0.031f) / 0.021f, (at.y - 0.112f) / 0.0205f).magnitude, nose = H((at.x - side * 0.0065f) / 0.008f, (at.y - 0.081f) / 0.014f).magnitude;
                    dark = Mathf.Max(dark, Mathf.Max(Mathf.Clamp01((1.15f - eye) * 4f) * Mathf.Clamp01(deep / 0.022f), Mathf.Clamp01((1.1f - nose) * 4f) * Mathf.Clamp01(deep / 0.012f)));
                }
            bool isTooth = at.z > 0.04f && at.y > 0.015f && at.y < 0.052f && color.r > 0.3f;
            return Color.Lerp(isTooth ? color * 0.35f : color, new Color(0.004f, 0.003f, 0.003f), dark);
        });
        for (int i = 0; i < 14; i++)
        {
            float a = Mathf.Lerp(-1.25f, 1.25f, i / 13f), far = Mathf.Lerp(0.09f, 0.19f, Own(V(i, what, 0f), 751));
            Vector3 root = V(0.074f * Mathf.Sin(a), 0.125f, -0.018f - 0.09f * Mathf.Cos(a)), way = V(Mathf.Sin(a), 0f, -Mathf.Cos(a));
            Lean.Cord(s, Skin.Times(0.5f), new[] { root, root + way * 0.014f + Vector3.down * far * 0.45f, root + way * 0.004f + Vector3.down * far }, t => 0.0032f * (1f - t), 3);
        }
    }
}
