using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// What you have to know while you play, and nothing more: the hour and what he asks, two pairs of eyes, five keys, the clues of your friend.
// HuntGame calls Show at the end of every frame.
public class HuntScreen : MonoBehaviour
{
    const string BestKey = "Hunt best";
    const int BestCount = 5;
    static readonly Color White = new Color(0.96f, 0.92f, 0.82f), Dim = new Color(0.96f, 0.92f, 0.82f, 0.6f), Gold = new Color32(214, 172, 84, 255), Unfound = new Color(0f, 0f, 0f, 0.45f), Dark = new Color(0f, 0f, 0f, 0.55f), Alarm = new Color32(210, 62, 52, 255);
    static readonly string[] Hours = { "SIX", "SEVEN", "EIGHT", "NINE", "TEN", "ELEVEN" };
    // In the order of HouseRule.
    static readonly string[] Rules =
    {
        "He asks nothing this hour.", "Please do not run.", "Please do not look at me while I am eating.", "Please do not jump.", "Please do not stand still.", "Please do not pull the chain.",
        "Please ring a bell before the hour is over.", "Please do not crouch.", "Please put out your candle.",
    };

    public HuntGame Game;

    Transform root;
    RectTransform above, under;
    Text hour, rule, clues, item, prompt, hanging, words, count;
    Image box, promptBar, itemBar, rulePaper;
    readonly Image[] lids = new Image[2], whites = new Image[2];
    readonly Text[] names = new Text[2];
    Image[][] keys;
    GameObject card;
    HuntPhase shownPhase = HuntPhase.Playing;
    Line line;
    float since, flash;
    int shownRound = -1, brokenBefore;
    HouseRule ruleBefore;

    void Awake()
    {
        root = Paper.Screen("Hunt", 5).transform;
        (above, under) = (Lid("Upper lid", 1f), Lid("Lower lid", 0f));

        rulePaper = Paper.Block("Rule", root, new Vector2(0f, 312f), new Vector2(470f, 62f), Paper.Sheet);
        hour = Paper.Write(rulePaper.transform, "", 14, new Vector2(0f, 17f), new Vector2(450f, 20f), TextAnchor.MiddleCenter, Paper.Red);
        hour.fontStyle = FontStyle.Bold;
        rule = Paper.Write(rulePaper.transform, "", 21, new Vector2(0f, -8f), new Vector2(450f, 32f), TextAnchor.MiddleCenter, Paper.Ink);

        for (int i = 0; i < 2; i++)
        {
            float x = i == 0 ? -62f : 62f;
            whites[i] = Paper.Block("Eye", root, new Vector2(x, -322f), new Vector2(92f, 26f), White);
            Paper.Block("Iris", whites[i].transform, Vector2.zero, new Vector2(22f, 22f), new Color32(92, 64, 34, 255));
            Paper.Block("Pupil", whites[i].transform, Vector2.zero, new Vector2(10f, 10f), Color.black);
            lids[i] = Paper.Block("Lid", whites[i].transform, Vector2.zero, new Vector2(94f, 0f), new Color32(60, 30, 30, 255));
            Pin(lids[i].rectTransform, 1f);
            names[i] = Paper.Write(root, i == 0 ? "YOU" : "FRIEND", 13, new Vector2(x, -345f), new Vector2(110f, 18f), TextAnchor.MiddleCenter, Dim);
        }

        keys = Enumerable.Range(0, HuntRules.KeyCount).Select(k =>
        {
            Vector2 place = new Vector2(500f + k * 27f, 322f);
            return new[] { Paper.Block("Bow", root, place, new Vector2(16f, 14f), Unfound), Paper.Block("Shaft", root, place + new Vector2(0f, -17f), new Vector2(4f, 20f), Unfound), Paper.Block("Beard", root, place + new Vector2(5f, -23f), new Vector2(7f, 6f), Unfound) };
        }).ToArray();

        clues = Shaded("", 17, new Vector2(-470f, 268f), new Vector2(310f, 160f), TextAnchor.UpperLeft, White);
        item = Shaded("", 17, new Vector2(500f, -312f), new Vector2(260f, 50f), TextAnchor.LowerRight, White);
        itemBar = Paper.Block("Left", root, new Vector2(630f, -345f), new Vector2(0f, 4f), Gold);
        itemBar.rectTransform.pivot = new Vector2(1f, 0.5f);
        prompt = Shaded("", 20, new Vector2(0f, -64f), new Vector2(700f, 30f), TextAnchor.MiddleCenter, White);
        promptBar = Paper.Block("Busy", root, new Vector2(0f, -86f), new Vector2(0f, 5f), Gold);
        hanging = Shaded("", 19, new Vector2(0f, 236f), new Vector2(900f, 60f), TextAnchor.MiddleCenter, White);
        count = Shaded("", 40, new Vector2(0f, 178f), new Vector2(200f, 50f), TextAnchor.MiddleCenter, Alarm);

        box = Paper.Block("Box", root, new Vector2(0f, -250f), new Vector2(780f, 82f), Dark);
        words = Paper.Write(root, "", 27, new Vector2(0f, -250f), new Vector2(980f, 82f), TextAnchor.MiddleCenter, White);
        words.supportRichText = true;
    }

    // To the upper (1) or the lower (0) edge of what it sits on.
    static void Pin(RectTransform part, float edge) => (part.pivot, part.anchorMin, part.anchorMax, part.anchoredPosition) = (new Vector2(0.5f, edge), new Vector2(0.5f, edge), new Vector2(0.5f, edge), Vector2.zero);

    RectTransform Lid(string name, float edge)
    {
        RectTransform lid = Paper.Block(name, root, Vector2.zero, new Vector2(4000f, 0f), Color.black).rectTransform;
        Pin(lid, edge);
        return lid;
    }

    Text Shaded(string text, int size, Vector2 place, Vector2 room, TextAnchor side, Color color)
    {
        Text made = Paper.Write(root, text, size, place, room, side, color);
        made.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
        return made;
    }

    public void Read(Line said) => (line, since) = (said, 0f);

    public void Show()
    {
        HuntState now = Game.State;
        HuntPlayer me = HuntRules.Of(ref now, Game.Me), friend = HuntRules.Of(ref now, 1 - Game.Me);
        bool isOn = now.Phase is HuntPhase.Playing or HuntPhase.Caught, isHanging = isOn && now.Hung == Game.Me;

        // Half of the picture for each lid, and a bit more so that no line stays open.
        above.sizeDelta = under.sizeDelta = new Vector2(4000f, Game.Shut * 364f);
        ShowRule(now, isOn);
        ShowEyes(now, me, friend, isOn);
        for (int k = 0; k < keys.Length; k++)
            foreach (Image part in keys[k]) (part.enabled, part.color) = (isOn, (now.Found & 1 << k) != 0 ? Gold : Unfound);
        clues.text = isOn && !isHanging ? Clues(now) : "";
        ShowItem(now, me, isOn && !isHanging);

        prompt.text = isOn && Game.Shut < 0.5f ? Game.Prompt : "";
        promptBar.rectTransform.sizeDelta = new Vector2(isOn ? Mathf.Clamp01(me.Progress) * 220f : 0f, 5f);
        string rattle = now.RattleIn > 0f ? $"F  rattle (in {Mathf.CeilToInt(now.RattleIn)})" : "F  rattle the frame";
        hanging.text = !isOn || now.Hung < 0 ? "" : isHanging
            ? $"You hang in the cloakroom, but the paintings see for you.\nA / D  another painting     Hold E  let its eyes shine     {rattle}"
            : "Your friend hangs in the cloakroom, behind the stairs,\nand watches through the paintings. Look for the light.";
        count.text = isOn && now.Hung >= 0 ? Mathf.CeilToInt(now.HungLeft).ToString() : "";
        Write();
        ShowCard(now);
    }

    void ShowRule(HuntState now, bool isOn)
    {
        rulePaper.gameObject.SetActive(isOn);
        if (!isOn) return;
        int broken = now.Nerd.Broken + now.Big.Broken;
        if (now.Rule != ruleBefore || broken > brokenBefore) flash = 1f;
        rulePaper.color = broken > brokenBefore ? Alarm : Color.Lerp(rulePaper.color, Paper.Sheet, Time.deltaTime * 2f);
        (ruleBefore, brokenBefore) = (now.Rule, broken);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime / 1.6f);
        rulePaper.rectTransform.localScale = Vector3.one * (1f + 0.22f * flash * flash);
        int left = Mathf.CeilToInt(now.Left);
        hour.text = $"{Hours[now.Hour]} O'CLOCK     {left / 60}:{left % 60:00} UNTIL MIDNIGHT";
        rule.text = now.Rule == HouseRule.Ringing && now.HasRung ? "Thank you for ringing." : now.IsEating ? "He is eating. Do not look." : Rules[(int)now.Rule];
        rule.color = now.IsEating ? Paper.Red : Paper.Ink;
    }

    void ShowEyes(HuntState now, HuntPlayer me, HuntPlayer friend, bool isOn)
    {
        for (int i = 0; i < 2; i++)
        {
            HuntPlayer who = i == 0 ? me : friend;
            bool isShown = isOn && now.Hung != (i == 0 ? Game.Me : 1 - Game.Me);
            whites[i].gameObject.SetActive(isShown);
            names[i].enabled = isShown;
            lids[i].rectTransform.sizeDelta = new Vector2(94f, 26f * (who.Shut > 0f ? 1f : who.Dry * 0.8f));
            // Red and shivering just before they shut.
            float sting = Mathf.InverseLerp(0.6f, 1f, who.Dry);
            whites[i].color = Color.Lerp(White, new Color(0.95f, 0.42f, 0.36f), sting);
            whites[i].rectTransform.anchoredPosition = new Vector2((i == 0 ? -62f : 62f) + Mathf.Sin(Time.time * 60f) * sting * 1.6f, -322f);
        }
        names[0].text = me.Dry > 0.6f ? "Q  BLINK" : "YOU";
    }

    // You read what your friend has to know. With the computer you read everything.
    string Clues(HuntState now)
    {
        var lines = new List<string>();
        for (int k = 0; k < Game.Keys.Length; k++)
        {
            HuntSpot spot = Game.Keys[k];
            bool isForMe = spot.Kind == (Game.Me == 0 ? HuntKind.High : HuntKind.Low);
            if ((now.Found & 1 << k) == 0 && (!isForMe || Game.IsAlone)) lines.Add(spot.Clue);
        }
        if (HuntRules.CountOf(now.Found) == HuntRules.KeyCount) return "THE FRONT DOOR. NOW.";
        if (lines.Count == 0) return "Ask your friend what he reads.";
        return (Game.IsAlone ? "WHERE THE KEYS ARE\n" : "TELL YOUR FRIEND\n") + string.Join("\n", lines);
    }

    void ShowItem(HuntState now, HuntPlayer me, bool isShown)
    {
        float left = !isShown ? 0f : me.Item switch { HuntItem.Candle => now.Burns / HuntRules.CandleTime, HuntItem.Camera => now.Shots / (float)HuntRules.AllShots, _ => 0f };
        item.text = !isShown ? "" : me.Item switch
        {
            HuntItem.Candle => now.Burns <= 0f ? "The candle is finished" : now.IsLit ? "F  blow out the candle" : "F  light the candle",
            HuntItem.Camera => now.Shots > 0 ? $"F  photograph him ({now.Shots})" : "The film is full",
            HuntItem.Bell => "F  put down the bell and walk away",
            _ => "",
        };
        itemBar.rectTransform.sizeDelta = new Vector2(left * 130f, 4f);
    }

    // As in the hall: the rest of the sentence is already there, unseen, so nothing jumps.
    void Write()
    {
        bool isShown = Settings.Subtitles.IsOn && line.Text != null && since < line.Length + 0.9f;
        words.enabled = box.enabled = isShown;
        since += Time.deltaTime;
        if (!isShown) return;
        int letters = Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length);
        words.fontSize = Settings.SubtitleFont;
        words.text = $"<size=17><b><color={Plan.Colors[(int)line.Who]}>{Plan.Names[(int)line.Who]}</color></b></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";
    }

    // ---- Before and after

    void ShowCard(HuntState now)
    {
        if (now.Phase == shownPhase && now.Round == shownRound) return;
        (shownPhase, shownRound) = (now.Phase, now.Round);
        if (card != null) Destroy(card);
        card = null;
        if (now.Phase == HuntPhase.Ready) Explain();
        if (now.Phase == HuntPhase.Over) Judge(now);
    }

    RectTransform NewCard(Vector2 size, string title)
    {
        card = new GameObject("Sheet", typeof(RectTransform));
        card.transform.SetParent(root, false);
        // The subtitle stays readable.
        card.transform.SetSiblingIndex(box.transform.GetSiblingIndex());
        return Paper.Card(card.transform, size, title);
    }

    static void Bold(Transform sheet, string text, int size, float high) => Paper.Write(sheet, text, size, new Vector2(0f, high), new Vector2(620f, size + 14f), TextAnchor.MiddleCenter, Paper.Red).fontStyle = FontStyle.Bold;

    void Explain()
    {
        RectTransform sheet = NewCard(new Vector2(760f, 520f), "DON'T LOOK AWAY");
        string[] lines =
        {
            "Find five keys and open the front door before midnight.",
            "He stands still as long as one of you looks at him.",
            "Your eyes sting. Q blinks early and short. Say when you do.",
            "High is for the thin one, low is for the big one.",
            "You read the clues of your friend. Tell him.",
            "Running, jumping and pulling the chain call him.",
            "Every hour he asks one thing. Be polite.",
        };
        for (int i = 0; i < lines.Length; i++) Paper.Write(sheet, lines[i], 21, new Vector2(0f, 142f - i * 36f), new Vector2(700f, 34f), TextAnchor.MiddleCenter, Paper.Ink);
        Paper.Write(sheet, "E  use and hold     F  candle, camera, bell     R  pull the chain", 17, new Vector2(0f, -142f), new Vector2(700f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
        Bold(sheet, "SPACE  CHECK IN", 26, -200f);
    }

    void Judge(HuntState now)
    {
        string title = now.End switch { HuntEnd.Free => "CHECKED OUT", HuntEnd.Midnight => "DINNER IS SERVED", HuntEnd.Twice => "A PERMANENT GUEST", _ => "LOST PROPERTY" };
        RectTransform sheet = NewCard(new Vector2(700f, 540f), title);
        for (int i = 0; i < 5; i++)
            Paper.Block("Star", sheet, new Vector2((i - 2) * 46f, 158f), new Vector2(24f, 24f), i < now.Stars ? Paper.Red : new Color(0f, 0f, 0f, 0.12f)).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Line review = Game.Review();
        Paper.Write(sheet, review.Text, 20, new Vector2(0f, 98f), new Vector2(620f, 76f), TextAnchor.MiddleCenter, Paper.Ink).fontStyle = FontStyle.Italic;
        Paper.Write(sheet, $"{Plan.Names[(int)review.Who]}, stayed one night", 15, new Vector2(0f, 50f), new Vector2(620f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
        Paper.Write(sheet, $"{HuntRules.CountOf(now.Found)} of {HuntRules.KeyCount} keys     {now.Points} points", 24, new Vector2(0f, 8f), new Vector2(620f, 34f), TextAnchor.MiddleCenter, Paper.Ink).fontStyle = FontStyle.Bold;
        string[] honours = { Honour("Blinked most", now, p => p.Blinks), Honour("Loudest", now, p => p.Noises), Honour("Rudest", now, p => p.Broken), Honour("Stared at him longest", now, p => p.Watched, " s") };
        for (int i = 0; i < honours.Length; i++) Paper.Write(sheet, honours[i], 17, new Vector2(i % 2 == 0 ? -165f : 165f, -38f - i / 2 * 30f), new Vector2(330f, 28f), TextAnchor.MiddleCenter, Paper.Ink);
        Paper.Write(sheet, Best(now.Points), 16, new Vector2(0f, -124f), new Vector2(620f, 28f), TextAnchor.MiddleCenter, Paper.Faded);
        Bold(sheet, "SPACE  AGAIN", 28, -190f);
        Paper.Write(sheet, "Next time something is different.", 15, new Vector2(0f, -224f), new Vector2(500f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    static string Honour(string what, HuntState now, Func<HuntPlayer, float> value, string unit = "")
    {
        float nerd = Mathf.Round(value(now.Nerd)), big = Mathf.Round(value(now.Big));
        if (nerd == 0f && big == 0f) return $"{what}: nobody";
        return nerd == big ? $"{what}: both ({nerd:0}{unit})" : $"{what}: {Plan.Names[(int)(nerd > big ? Speaker.Nerd : Speaker.Driver)]} ({Mathf.Max(nerd, big):0}{unit})";
    }

    // Kept on this computer, the best first.
    static string Best(int points)
    {
        List<int> all = PlayerPrefs.GetString(BestKey, "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList();
        bool isRecord = all.Count > 0 && points > all[0];
        all.Add(points);
        all = all.OrderByDescending(p => p).Take(BestCount).ToList();
        PlayerPrefs.SetString(BestKey, string.Join(",", all));
        PlayerPrefs.Save();
        return $"{(isRecord ? "A new record.     " : "")}Best stays: {string.Join("   ", all)}";
    }
}
