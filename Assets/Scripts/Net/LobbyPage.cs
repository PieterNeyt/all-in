using System;
using System.Linq;
using UnityEngine;

// Behind the gear of the lobby: how your name looks, how loud you hear every friend, and the way to all settings.
public class LobbyPage : Sheet
{
    const float Wide = 560f;

    int shown;

    public static LobbyPage Open(Action closed) => Open<LobbyPage>("Lobby page", closed);

    static NetPlayer[] Friends => NetPlayer.Everybody.Where(p => !p.IsLocalPlayer).ToArray();

    static int Look()
    {
        var look = new HashCode();
        foreach (NetPlayer friend in Friends) look.Add(friend.Called);
        foreach (NamePart part in Enum.GetValues(typeof(NamePart))) look.Add(NetPlayer.Mine.Look[part]);
        return look.ToHashCode();
    }

    void Update()
    {
        if (NetPlayer.Mine == null)
        {
            Close();
            return;
        }
        if (Look() == shown) return;
        int marked = Marked();
        foreach (Transform old in transform)
        {
            old.gameObject.SetActive(false);
            Destroy(old.gameObject);
        }
        Write();
        PaperLine[] lines = GetComponentsInChildren<PaperLine>();
        lines[Mathf.Clamp(marked, 0, lines.Length - 1)].Select();
    }

    int Marked() => Array.FindIndex(GetComponentsInChildren<PaperLine>(), l => l.gameObject == UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject);

    protected override void Write()
    {
        shown = Look();
        NetPlayer mine = NetPlayer.Mine;
        NetPlayer[] friends = Friends;
        float more = friends.Length == 0 ? 0f : friends.Length * VoiceSlider.High + 76f, top = (430f + more) / 2f;
        RectTransform card = Paper.Card(transform, new Vector2(Wide, top * 2f), "YOUR NAME");
        Paper.Block("Dark", card, new Vector2(0f, top - 130f), new Vector2(400f, 74f), NameInk.Dark);
        NameInk.Write(card, 30, new Vector2(0f, top - 120f), new Vector2(370f, 42f), TextAnchor.MiddleCenter).Show(mine.Called, mine.Look);
        foreach (NamePart part in Enum.GetValues(typeof(NamePart)))
        {
            var line = Paper.Line<LobbyTurner>(card, new Vector2(0f, top - 194f - (int)part * 38f), new Vector2(344f, 36f));
            line.Fill(NameLook.Choices(part)[mine.Look[part]], way => mine.TurnLook(part, way), part + ":");
            if (part == 0) line.Select();
        }
        for (int i = 0; i < friends.Length; i++) VoiceSlider.Add(card, new Vector2(0f, top - 328f - i * VoiceSlider.High), Wide - 60f, friends[i]);
        bool isWrong = Talk.Now.Problem != "";
        if (friends.Length > 0) Paper.Write(card, isWrong ? Talk.Now.Problem : Talk.Hint, 15, new Vector2(0f, 104f - top), new Vector2(Wide - 60f, 40f), TextAnchor.MiddleCenter, isWrong ? Paper.Red : Paper.Faded);
        Paper.Button(card, "ALL SETTINGS", new Vector2(-120f, 46f - top), new Vector2(220f, 44f), () => Cover(SettingsPage.Open));
        Paper.Button(card, "DONE", new Vector2(120f, 46f - top), new Vector2(220f, 44f), Close);
    }
}
