using System.Text;

// The English name of a key that is not a letter, from how the Input System calls it. No scene, so it can be tried without Unity.
public static class KeyNames
{
    // Of a gamepad that is not here now.
    public static string Button(string name) => name switch
    {
        "buttonSouth" => "A", "buttonEast" => "B", "buttonWest" => "X", "buttonNorth" => "Y",
        "leftShoulder" => "LB", "rightShoulder" => "RB", "leftTrigger" => "LT", "rightTrigger" => "RT",
        "leftStickPress" => "Left stick in", "rightStickPress" => "Right stick in",
        "dpad/up" => "D-pad up", "dpad/down" => "D-pad down", "dpad/left" => "D-pad left", "dpad/right" => "D-pad right",
        "select" => "View", _ => name,
    };

    // "leftShift" is Shift, because that is the one everybody means; "rightShift" and "leftArrow" keep their side.
    public static string Of(string name)
    {
        if (name.StartsWith("left") && name != "leftArrow") name = name.Substring(4);
        var words = new StringBuilder();
        foreach (char letter in name)
        {
            if (words.Length > 0 && (char.IsUpper(letter) || char.IsDigit(letter) && words.Length > 2)) words.Append(' ');
            words.Append(words.Length == 0 ? char.ToUpperInvariant(letter) : letter);
        }
        return words.ToString();
    }
}
