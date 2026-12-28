// How words for the screen say which key they mean, and that something cannot be done. A key is one sign in the text, so a hint
// from the other computer is shown with the keys of whoever reads it. KeyLine draws them.
public static class Prompts
{
    const char FirstKey = '\uE000', WheelSign = '\uE0F0', NoSign = '\uE0F1', LastSign = '\uE0F3', NextSign = '\uE0F4', SkipSign = '\uE0F5';

    // The key of SkipVote, that nobody can choose.
    public static readonly string Wheel = WheelSign.ToString(), SkipKey = SkipSign.ToString();
    // To the side with an arrow or a shoulder button, see Press.Side.
    public static readonly string Last = LastSign.ToString(), Next = NextSign.ToString();

    public static string Key(Do what) => ((char)(FirstKey + (int)what)).ToString();

    // There is nothing to press.
    public static string No(string why) => NoSign + why;

    public static bool IsRefusal(string prompt) => prompt != "" && prompt[0] == NoSign;

    // Without the sign in front.
    public static string Words(string prompt) => IsRefusal(prompt) ? prompt.Substring(1) : prompt;

    // What is shown below the dot.
    public static string Line(string prompt, bool isHeld)
    {
        if (prompt == "") return "";
        if (IsRefusal(prompt)) return Words(prompt);
        return $"{Key(Do.Use)}{(isHeld ? " hold: " : " ")}{prompt}";
    }

    public static bool IsKey(char sign) => sign is WheelSign or LastSign or NextSign or SkipSign || sign >= FirstKey && sign < FirstKey + Keys.Count;

    public static string CapOf(char sign) => sign == WheelSign ? "Mouse wheel" : sign == SkipSign ? Keys.IsPad ? "A" : "Space" : sign == LastSign ? Press.SideCap(-1) : sign == NextSign ? Press.SideCap(1) : Keys.Cap((Do)(sign - FirstKey));
}
