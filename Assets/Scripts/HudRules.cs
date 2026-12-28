// Where everything at the bottom of the screen goes. No scene, so it can be tried without Unity. The screen is always 720 high.
public static class HudRules
{
    public const float High = 720f, Slot = 50f, Gap = 6f, Margin = 12f;
    // How much the slot in the hand stands higher, and the room on both sides between the slots and what is no slot.
    public const float Raised = 5f, Beside = 24f, Apart = 7f;
    // How much of the bottom the subtitles take. As in Stage.
    const float SubtitleLines = 3f, SubtitleLow = 56f;

    static float AboveSubtitles(int subtitleFont) => SubtitleLines * subtitleFont * 1.2f + SubtitleLow + Gap;

    // From the middle of the bottom to the middle of a slot. Between the tools and the rest is some room.
    public static float SlotAt(int slot, int count) => (slot - (count - 1) / 2f) * (Slot + Gap) + (slot < BagRules.Tools ? -Apart : Apart);

    // The slots stand at the bottom, and above the subtitles while somebody speaks.
    public static float SlotsFrom(int subtitleFont, bool isSpeech) => isSpeech ? AboveSubtitles(subtitleFont) : Margin;

    // The line about what can be done: right above the slots, so always at the same place. From the middle of the screen.
    public static float PromptFrom(float slotsFrom) => -High / 2f + slotsFrom + Slot + Raised + Gap;

    // How far from the bottom the lines about the hands begin, at the right.
    public static float RowsFrom(int subtitleFont) => AboveSubtitles(subtitleFont);
}
