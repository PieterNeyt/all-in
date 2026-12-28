using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static Stonework;

// What everything on the walls of the witch room is made of: wax with its flames, bones, signs and roots.
public static class WitchParts
{
    public const string FlamesName = "Flames";

    public static readonly Paint Tallow = Paint.Of("#8a7c62", 0.42f), Fire = Paint.Of("#ff8420", 0.4f, 0f, 3f), Warm = Paint.Of("#c8772e", 0.35f, 0f, 1.1f), Raw = Paint.Of("#5a211d", 0.75f), Gutted = Paint.Of("#6b4a40", 0.7f), Clotted = Paint.Of("#2a0807", 0.5f), Slime = Paint.Of("#171a0f", 0.95f),
        Twine = Paint.Of("#4b3f2b", 0.04f), Bark = Paint.Of("#2b2018", 0.08f).With(Pattern.Wood, "#0d0907", 2f), Rooted = Paint.Of("#5d4c37", 0.12f).With(Pattern.Wood, "#2a2017", 2f), OldBone = Paint.Of("#8b8067", 0.25f).With(Pattern.Stone, "#4a3f2c", 3f), Scratched = Paint.Of("#7a7468", 0.05f), Hair = Paint.Of("#15100c", 0.5f);

    // Wax and flame each have a mesh of their own: in the ritual all candles go out at once.
    public static void Stick(Sculpt wax, Sculpt fire, Vector3 foot, float high, float thick)
    {
        Paint tallow = Tallow.Times(0.8f + 0.35f * Own(foot, 341));
        wax.Lathe(tallow, foot, Vector3.up, 6, H(thick * 1.7f, 0f), H(thick * 1.05f, high * 0.15f), H(thick, high * 0.7f));
        wax.Lathe(tallow.Times(1.15f), foot, Vector3.up, 6, H(thick, high * 0.7f), H(thick * 0.92f, high), H(0f, high - 0.006f));
        fire.Lathe(Warm, foot, Vector3.up, 6, H(thick * 1.03f, high * 0.72f), H(thick * 0.95f, high + 0.001f), H(0f, high - 0.004f));
        fire.Lathe(Fire, foot + Vector3.up * high, Vector3.up, 5, H(0f, 0.002f), H(0.014f, 0.024f), H(0.01f, 0.054f), H(0f, 0.1f));
    }

    // Lies flat, shines or is too thin: no shadow.
    public static Transform Quiet(Transform part)
    {
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        return part;
    }

    public static void Flames(Model model, Sculpt fire) => Quiet(model.Part(FlamesName, null, Vector3.zero, fire));

    // Flames that lick, all with one mesh. RoomMaker finds them by their name.
    public static void Lick(Model model, params Vector3[] wicks)
    {
        var s = new Sculpt();
        s.Lathe(Fire, Vector3.zero, Vector3.up, 8, H(0f, -0.003f), H(0.015f, 0.012f), H(0.019f, 0.036f), H(0.012f, 0.075f), H(0.004f, 0.108f), H(0f, 0.13f));
        Transform first = Quiet(model.Part("Candle", null, wicks[0], s));
        foreach (Vector3 wick in wicks.Skip(1)) model.Copy(first, wick);
    }

    // A thicker candle for a flame of its own; gives the place of the flame.
    public static Vector3 Stub(Sculpt wax, Vector3 foot, float high, float thick)
    {
        wax.Lathe(Tallow, foot, Vector3.up, 9, H(thick * 1.9f, 0f), H(thick * 1.2f, high * 0.08f), H(thick * 1.02f, high * 0.3f), H(thick, high), H(thick * 0.8f, high + 0.004f), H(0f, high - 0.008f));
        return foot + Vector3.up * (high - 0.004f);
    }

    // Wax that ran over an edge and stopped on its way down.
    public static void Run(Sculpt s, Vector3 from, Vector3 outward, float along)
    {
        outward = outward.normalized;
        Lean.Cord(s, Tallow.Times(R(0.7f, 1.05f)), new[] { from - outward * 0.03f, from + outward * 0.012f, from + outward * 0.016f + Vector3.down * along * 0.5f, from + outward * 0.012f + Vector3.down * along }, t => t > 0.9f ? 0.016f : 0.011f, 5);
    }

    // ---- Bones

    static readonly float[] BoneAt = { 0f, 0.03f, 0.11f, 0.5f, 0.89f, 0.97f, 1f }, BoneThick = { 0f, 1.5f, 1.6f, 0.85f, 1.45f, 1.7f, 0f };

    public static void Bit(Sculpt s, Paint paint, Vector3 from, Vector3 to, float thick, int sides = 5) =>
        Lean.Cord(s, paint, BoneAt.Select(t => Vector3.Lerp(from, to, t)).ToArray(), t => thick * BoneThick[Mathf.RoundToInt(t * 6f)], sides);

    // A backbone along a path, one vertebra at every point. Back: the side where the spines stick out.
    public static void Spine(Sculpt s, Paint paint, IReadOnlyList<Vector3> path, Vector3 back, float size)
    {
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 along = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized, at = path[i], out_ = Vector3.ProjectOnPlane(back, along).normalized, aside = Vector3.Cross(along, out_);
            Paint own = paint.Times(0.8f + 0.35f * Own(at, 342));
            s.Beam(own, at - along * size * 0.36f, at + along * size * 0.36f, size * 0.48f, size * 0.44f);
            s.Beam(own.Times(1.1f), at + out_ * size * 0.3f, at + out_ * size * 1.15f - along * size * 0.3f, size * 0.09f, size * 0.17f);
            foreach (float side in Sides) s.Beam(own, at + aside * side * size * 0.3f, at + aside * side * size * 0.95f + out_ * size * 0.2f, size * 0.09f, size * 0.12f);
        }
    }

    // ---- Lines on a surface

    public static void Sign(Sculpt s, Paint paint, WallFace f, float u, float v, float d, float size, int which, float wide)
    {
        foreach (Vector2[] line in ShopTools.Signs[which % ShopTools.Signs.Length])
            for (int k = 1; k < line.Length; k++) Lean.Stroke(s, paint, f.At(u + line[k - 1].x * size, v + line[k - 1].y * size, d), f.At(u + line[k].x * size, v + line[k].y * size, d), f.Out, wide);
    }

    // The room as it is seen from above: six walls, the circle, and a line from every corner to the middle.
    public static IEnumerable<(Vector2 from, Vector2 to)> Map(float size)
    {
        Vector2 On(float degrees, float far) => H(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * (far * size);
        for (int i = 0; i < 6; i++)
        {
            yield return (On(i * 60f + 30f, 1f), On(i * 60f + 90f, 1f));
            yield return (On(i * 60f + 30f, 0.97f), On(i * 60f + 30f, 0.36f));
        }
        for (int i = 0; i < 16; i++) yield return (On(i * 22.5f, 0.32f), On(i * 22.5f + 22.5f, 0.32f));
    }

    // Thick where it begins, with whiskers that look for water.
    public static void Rootlet(Sculpt s, Paint paint, Vector3 top, float along, float thick, int seed)
    {
        float C(int what) => Own(V(seed, what, 0f), 343) - 0.5f;
        Vector3[] path = Ironwork.Curve(6, t => top + Vector3.down * (along * t) + V(C(0) * t + Mathf.Sin(t * 8f + seed) * 0.12f, 0f, C(1) * t + Mathf.Cos(t * 7f + seed) * 0.12f) * (along * 0.4f));
        Lean.Cord(s, paint, path, t => thick * Mathf.Lerp(1f, 0.1f, Mathf.Pow(t, 0.8f)), 6);
        for (int i = 1; i < 6; i++) Lean.Cord(s, paint.Times(0.8f), new[] { path[i], path[i] + V(C(i + 2), -0.25f, C(i + 9)) * (along * 0.22f), path[i] + V(C(i + 2) * 1.6f, -0.9f, C(i + 9) * 1.6f) * (along * 0.26f) }, t => Mathf.Lerp(thick * 0.35f, 0.001f, t), 3);
    }
}
