using UnityEngine;
using UnityEngine.UI;

// The colours one can choose for his name, in the order of the line in the lobby. White is 0, so that nobody has to choose.
public static class NameColour
{
    public static readonly string[] Names = { "White", "Red", "Green", "Blue", "Yellow", "Pink", "Purple", "Rainbow" };
    const int Rainbow = 7;

    // Light enough to read in the dark.
    static readonly Color[] colours = { new Color32(244, 240, 230, 255), new Color32(255, 84, 74, 255), new Color32(108, 222, 98, 255), new Color32(94, 160, 255, 255), new Color32(255, 222, 74, 255), new Color32(255, 140, 200, 255), new Color32(184, 118, 255, 255), Color.white };

    // The name needs a NameRainbow, added before its edge or shadow.
    public static void Show(Text name, int colour)
    {
        if (name.color != colours[colour]) name.color = colours[colour];
        NameRainbow rainbow = name.GetComponent<NameRainbow>();
        if (rainbow.enabled != (colour == Rainbow)) rainbow.enabled = colour == Rainbow;
    }
}
