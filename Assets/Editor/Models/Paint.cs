using System;
using UnityEngine;

public enum Pattern { Plain, Flowers, Leaf, Masonry, Tiles, Wood, Cloth, Leather, Metal, Stone, Plaster, Paper, Glazed, Skin, Painted, Eyeball, Weave, Meat, Enamel, Strands }

// How a surface looks. Travels with the vertices, so every model shares one material.
public readonly struct Paint
{
    public readonly Color Color, Second;
    public readonly float Gloss, Metal, Glow, Scale;
    public readonly Pattern Pattern;

    Paint(Color color, float gloss, float metal, float glow, Pattern pattern, Color second, float scale)
    {
        (Color, Gloss, Metal, Glow, Pattern, Second, Scale) = (color, gloss, metal, glow, pattern, second, scale);
    }

    public static Paint Of(string hex, float gloss = 0.25f, float metal = 0f, float glow = 0f) =>
        new Paint(Parse(hex), gloss, metal, glow, Pattern.Plain, Color.black, 1f);

    public Paint With(Pattern pattern, string second, float scale) => new Paint(Color, Gloss, Metal, Glow, pattern, Parse(second), scale);

    // The same colour, and darker where the pattern goes deep.
    public Paint Worn(Pattern pattern, float dark, float scale) => new Paint(Color, Gloss, Metal, Glow, pattern, Color * dark, scale);

    public Paint Times(float light) => new Paint(Color * light, Gloss, Metal, Glow, Pattern, Second * light, Scale);

    // Partly the colour of what has been running over it.
    public Paint Stained(string hex, float part) => new Paint(Color.Lerp(Color, Parse(hex), part), Gloss, Metal, Glow, Pattern, Color.Lerp(Second, Parse(hex), part), Scale);

    static Color Parse(string hex)
    {
        if (!ColorUtility.TryParseHtmlString(hex, out Color color)) throw new ArgumentException("Not a colour: " + hex);
        return color.linear;
    }
}
