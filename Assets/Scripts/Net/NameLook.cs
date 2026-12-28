using Unity.Netcode;
using UnityEngine;

public enum NamePart { Colour, Style, Title }

// How somebody wants his name to be written: three numbers, the same on every computer. Everything at 0 is a plain white name.
public struct NameLook : INetworkSerializeByMemcpy
{
    public byte Colour, Style, Title;

    // Chosen in the lobby, kept on this computer. In all three lists: only add at the end.
    static readonly string[] keys = { "Name colour", "Name style", "Name title" };
    // The order is that of NameInk.shader.
    static readonly string[] styles = { "Plain", "Gold", "Dripping blood", "Ghost", "Fire", "Poison", "Glitch" };
    // Every one can be read behind a name.
    static readonly string[] titles =
    {
        "None", "the Coward", "the Bait", "the Late", "the Loud", "the Broke", "the Unburied", "the Twice Dead", "the Door Slammer", "the Soup Thief", "the Bed Hider",
        "the Vase Dropper", "the Light Sleeper", "the Almost Brave", "the First to Run", "the Slowest Runner", "the Wrong Turner", "the Candle Eater", "the Unpaid Guest", "the Next Victim", "the Demon's Snack"
    };

    public static string[] Choices(NamePart part) => part switch { NamePart.Colour => NameColour.Names, NamePart.Style => styles, _ => titles };

    public int this[NamePart part] => part switch { NamePart.Colour => Colour, NamePart.Style => Style, _ => Title };

    public string TitleWords => Title == 0 ? "" : titles[Title];

    public static NameLook Mine => new NameLook { Colour = Kept(NamePart.Colour), Style = Kept(NamePart.Style), Title = Kept(NamePart.Title) };

    static byte Kept(NamePart part) => (byte)Mathf.Clamp(PlayerPrefs.GetInt(keys[(int)part], 0), 0, Choices(part).Length - 1);

    public static NameLook Turn(NamePart part, int way)
    {
        int count = Choices(part).Length;
        PlayerPrefs.SetInt(keys[(int)part], (Kept(part) + way + count) % count);
        return Mine;
    }
}
