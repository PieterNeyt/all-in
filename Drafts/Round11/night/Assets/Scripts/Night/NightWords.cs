using UnityEngine;
using UnityEngine.UI;

// The only words of the night on the screen: what somebody says, the money while the door is shut, and which night begins.
public class NightWords : MonoBehaviour
{
    // As in Stage: on a screen that is 720 high the words stay in the lowest strip.
    const float Widest = 860f, Lowest = -346f, Around = 12f;
    // How long the number of the night is there, and how long it takes to come and go.
    const float NumberTime = 3.5f, Fading = 0.8f;
    static readonly Color Bone = new Color32(236, 226, 203, 255);

    public static NightWords Now { get; private set; }

    Text words, money, number;
    Image box;
    Line line;
    float since, sinceNumber = NumberTime, untilFirst = 1.5f;

    void Awake()
    {
        Now = this;
        Transform page = Paper.Screen("Words of the night", 5).transform;
        box = Paper.Block("Box", page, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
        words = Paper.Write(page, "", 24, Vector2.zero, new Vector2(Widest, 100f), TextAnchor.MiddleCenter, Bone);
        words.supportRichText = true;
        money = Paper.Write(page, "", 26, new Vector2(500f, 320f), new Vector2(220f, 40f), TextAnchor.MiddleRight, Bone);
        number = Paper.Write(page, "", 44, new Vector2(0f, 150f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, Bone);
        number.font = Fonts.Title;
    }

    void OnDestroy() => Now = null;

    void Start() => Night.Now.Turned += Turn;

    void Turn(NightPhase phase)
    {
        if (phase != NightPhase.Out) return;
        number.text = $"Night {Night.Now.State.Number}";
        sinceNumber = 0f;
    }

    // As soon as the eyes are open; the one with the lowest number says it.
    void SayFirst()
    {
        var who = (Speaker)Crew.Now.Playing[0];
        Lines.Entry entry = Lines.All[Lines.ByGroup("night.locked").Find(i => Lines.All[i].Who == who)];
        Voice.Of(who).Say(entry, 0, 1f);
        Read(entry, 0);
    }

    public void Read(Lines.Entry entry, int variant)
    {
        (line, since) = (entry.Say(variant), 0f);
        words.fontSize = Settings.SubtitleFont;
        words.text = Told(line.Text.Length);
        words.rectTransform.sizeDelta = new Vector2(Widest, 100f);
        var size = new Vector2(Mathf.Min(Widest, words.preferredWidth), words.preferredHeight);
        words.rectTransform.sizeDelta = new Vector2(Widest, size.y);
        box.rectTransform.sizeDelta = size + new Vector2(4f, 1f) * Around;
        words.rectTransform.anchoredPosition = box.rectTransform.anchoredPosition = new Vector2(0f, Lowest + (size.y + Around) / 2f);
    }

    // The rest of the sentence is already there, unseen, so nothing jumps.
    string Told(int letters) => $"<size=18><color={Plan.Colors[(int)line.Who]}>{Plan.Names[(int)line.Who]}</color></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";

    void Update()
    {
        bool isRead = Settings.Subtitles.IsOn && line.Text != null && since < line.Shown;
        words.enabled = box.enabled = isRead;
        since += Time.deltaTime;
        if (isRead)
        {
            Reading.May(Claim.Speech);
            words.text = Told(Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length));
        }
        NightState state = Night.Now.State;
        if (state.Phase == NightPhase.Locked && untilFirst > 0f && !Passage.IsShut && Crew.Now.Playing.Count > 0 && (untilFirst -= Time.deltaTime) <= 0f) SayFirst();
        money.enabled = state.Phase == NightPhase.Home;
        string coins = state.Money == 1 ? "1 coin" : $"{state.Money} coins";
        if (money.text != coins) money.text = coins;
        sinceNumber += Time.deltaTime;
        number.enabled = sinceNumber < NumberTime;
        number.color = new Color(Bone.r, Bone.g, Bone.b, Mathf.Clamp01(Mathf.Min(sinceNumber, NumberTime - sinceNumber) / Fading));
    }
}
