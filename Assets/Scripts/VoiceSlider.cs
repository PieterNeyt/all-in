using UnityEngine;

// A row on paper: how loud you hear one friend. In the pause and in the lobby. For everybody but yourself.
public class VoiceSlider : SettingRow
{
    public const float High = 38f;

    public static VoiceSlider Add(Transform parent, Vector2 place, float wide, NetPlayer who)
    {
        var row = Paper.Line<VoiceSlider>(parent, place, new Vector2(wide, High));
        row.Fill(FriendVolumes.Of(who), who.Called, wide - 30f, wide * 0.3f);
        return row;
    }
}
