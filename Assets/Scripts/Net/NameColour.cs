using UnityEngine;

// The colours one can choose for his name. The number is kept on every computer: only add at the end. White is 0, so that nobody has to choose.
public static class NameColour
{
    public const int Rainbow = 7;

    public static readonly string[] Names = { "White", "Red", "Green", "Blue", "Yellow", "Pink", "Purple", "Rainbow", "Orange", "Turquoise", "Lime", "Silver", "Peach", "Lilac", "Sunset", "Ice", "Swamp", "Candy" };

    // Of the first and of the last letter, light enough to read in the dark.
    static readonly (Color32 first, Color32 last)[] colours =
    {
        One(244, 240, 230), One(255, 84, 74), One(108, 222, 98), One(94, 160, 255), One(255, 222, 74), One(255, 140, 200), One(184, 118, 255), One(255, 255, 255),
        One(255, 150, 54), One(64, 224, 208), One(196, 255, 70), One(176, 186, 200), One(255, 190, 150), One(208, 180, 255),
        (new Color32(255, 206, 84, 255), new Color32(255, 92, 134, 255)), (new Color32(240, 250, 255, 255), new Color32(92, 178, 255, 255)),
        (new Color32(206, 226, 84, 255), new Color32(52, 190, 150, 255)), (new Color32(255, 128, 196, 255), new Color32(120, 214, 255, 255)),
    };

    static (Color32, Color32) One(byte red, byte green, byte blue) => (new Color32(red, green, blue, 255), new Color32(red, green, blue, 255));

    public static Color32 At(int colour, float along) => Color32.Lerp(colours[colour].first, colours[colour].last, along);
}
