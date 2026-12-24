// How words for the screen say which key they mean, and that something cannot be done. A key is one sign in the text, so a hint
// from the other computer is shown with the keys of whoever reads it. KeyLine draws them.
public static class Prompts
{
    const char FirstKey = '\uE000', WheelSign = '\uE0F0', NoSign = '\uE0F1', OtherSign = '\uE0F2';

    public static readonly string Wheel = WheelSign.ToString();

    public static string Key(Do what) => ((char)(FirstKey + (int)what)).ToString();

    // There is nothing to press.
    public static string No(string why) => NoSign + why;

    // Only the other body can do it.
    public static string Other(string why) => OtherSign + why;

    public static bool IsRefusal(string prompt) => prompt != "" && (prompt[0] == NoSign || prompt[0] == OtherSign);

    // Without the sign in front.
    public static string Words(string prompt) => IsRefusal(prompt) ? prompt.Substring(1) : prompt;

    // What is shown below the dot. Whoever plays alone can become the other body.
    public static string Line(string prompt, bool isHeld, bool canChange)
    {
        if (prompt == "") return "";
        if (IsRefusal(prompt)) return Words(prompt) + (canChange && prompt[0] == OtherSign ? $"      {Key(Do.Body)} Be the other one" : "");
        return $"{Key(Do.Use)}{(isHeld ? " hold: " : " ")}{prompt}";
    }

    // While there is something more important to read. A line without a key is nothing then.
    public static string OnlyKeys(string line)
    {
        string keys = "";
        foreach (char sign in line) if (IsKey(sign)) keys += sign;
        return keys;
    }

    public static bool IsKey(char sign) => sign == WheelSign || sign >= FirstKey && sign < FirstKey + Keys.Count;

    public static string CapOf(char sign) => sign == WheelSign ? "Mouse wheel" : Keys.Cap((Do)(sign - FirstKey));
}
