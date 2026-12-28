using System;
using UnityEngine;

// How the demon comes through: first evenly and hardly to be seen, at eleven his left side is nearly there while the right one is still the host, at midnight both.
// Danger is that of DemonLook; right and left are what the stages of DemonPart go by.
public static class DemonHalf
{
    // Up to here both sides are alike.
    public const float Faults = 0.25f;
    const float RightAtHalf = 0.28f, LeftAtHalf = 0.93f;
    // Half as wide as the seam, and how ragged it is.
    const float Seam = 0.013f, Ragged = 0.022f;

    public static float Right(float danger) => danger < Faults ? danger : danger < HourRules.Half ? Between(Faults, HourRules.Half, danger, Faults, RightAtHalf) : Between(HourRules.BeforeMidnight, 1f, danger, RightAtHalf, 1f);
    public static float Left(float danger) => danger < Faults ? danger : danger < HourRules.Half ? Between(Faults, HourRules.Half, danger, Faults, LeftAtHalf) : Between(HourRules.Half, 1f, danger, LeftAtHalf, 1f);
    static float Between(float from, float to, float danger, float a, float b) => Mathf.Lerp(a, b, Mathf.InverseLerp(from, to, danger));

    // How much a part or a joint goes with the left side. He stands on both legs, so those are in between, and so is what sits in the middle.
    public static float Share(string name) => IsLeg(name) ? 0.5f : name.Contains(" L") ? 1f : name.Contains(" R") ? 0f : 0.5f;
    static bool IsLeg(string name) => name.Contains("leg ") || Array.IndexOf(new[] { "Thigh", "Calf", "Shoe", "Foot" }, name.Split(' ')[0]) >= 0;
    // Has a left and a right half of its own.
    public static bool IsSplit(string name) => name is "Face" or "Mouth" or "Scare flesh" or "Horns" or "Chest skin" or "Throat";
    // Of one point of those. His left is at -x. It tears, it is not cut.
    public static float ShareAt(Vector3 point) => Mathf.SmoothStep(0f, 1f, (Seam - point.x + Ragged * (Mathf.PerlinNoise(point.y * 31f + 7f, point.z * 17f + 3f) - 0.5f)) / (2f * Seam));
}
