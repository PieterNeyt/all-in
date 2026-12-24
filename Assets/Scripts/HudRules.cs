using System;
using UnityEngine;

// Where everything in the corner of the screen goes. No scene, so it can be tried without Unity. The screen is always 720 high.
public static class HudRules
{
    public const float High = 720f, Slot = 50f, Gap = 6f, Margin = 12f;
    // How wide the widest subtitle is with its dark box around it, and how much of the bottom three lines of it take. As in Stage.
    public const float SubtitleWide = 908f, SubtitleLines = 3f;

    public static float Wide => 3f * Slot + 2f * Gap;
    public static float Tall => 2f * Slot + Gap;

    // How far the slots stand from the bottom. Beside the subtitles when there is room, otherwise above them.
    public static float Lift(float aspect, int subtitleFont) => High * aspect / 2f - SubtitleWide / 2f >= Wide + Margin ? Margin : SubtitleLines * subtitleFont * 1.2f + 56f;

    // How far from the bottom the lines about the hands begin: above the slots, and above the highest subtitle.
    public static float RowsFrom(float lift, int subtitleFont) => Math.Max(lift + Tall, SubtitleLines * subtitleFont * 1.2f + 56f) + Gap;

    const float BelowThing = 46f, BelowDot = 44f;

    // Where the line about a thing goes, from the middle of the screen: just below it, always below the dot, above the highest subtitle and beside the slots.
    public static Vector2 PromptAt(Vector2 thing, float wide, float high, float aspect, int subtitleFont)
    {
        float side = Math.Max(0f, High * aspect / 2f - Wide - 2f * Margin - wide / 2f), lowest = -High / 2f + SubtitleLines * subtitleFont * 1.2f + 56f + Gap + high / 2f;
        return new Vector2(Math.Clamp(thing.x, -side, side), Math.Clamp(thing.y - BelowThing, lowest, -BelowDot));
    }

}
