using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The only words of the night on the screen: what somebody says, the money while the door is shut, which night begins and how it ends.
public class NightWords : MonoBehaviour
{
    // As in Stage: on a screen that is 720 high the words stay in the lowest strip.
    const float Widest = 860f, Lowest = -346f, Around = 12f;
    // How long the number of the night is there, and how long it takes to come and go.
    const float NumberTime = 5f, Fading = 0.8f;
    // The band behind it: how high, how much wider than the words, and how dark.
    const float BandHigh = 190f, BandWider = 1.4f, BandDark = 0.75f;
    static readonly Color Bone = new Color32(236, 226, 203, 255);
    // After a catch, another one every night.
    static readonly string[] Lessons =
    {
        "He hears you run from ten metres. Crouched, from one.",
        "He stands still when he first sees you. Go then, and shut the door behind you.",
        "A cupboard only helps when he did not see you go in.",
        "He hears your voice too. Whisper.",
    };

    public static NightWords Now { get; private set; }

    Text words, money, number, below;
    Image box, band;
    Line line;
    float since, sinceNumber = NumberTime, untilFirst = 1.5f;
    int toldNow, moneyNow = -1;

    void Awake()
    {
        Now = this;
        Transform page = Paper.Screen("Words of the night", 5).transform;
        box = Paper.Block("Box", page, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
        words = Paper.Write(page, "", 24, Vector2.zero, new Vector2(Widest, 100f), TextAnchor.MiddleCenter, Bone);
        words.supportRichText = true;
        money = Paper.Write(page, "", 26, new Vector2(500f, 320f), new Vector2(220f, 40f), TextAnchor.MiddleRight, Bone);
        band = Paper.Block("Band", page, new Vector2(0f, 203f), Vector2.zero, Color.clear);
        band.sprite = Soft();
        number = Paper.Write(page, "", 44, new Vector2(0f, 236f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, Bone);
        number.font = Fonts.Title;
        below = Paper.Write(page, "", 22, new Vector2(0f, 174f), new Vector2(Widest, 60f), TextAnchor.MiddleCenter, Bone);
    }

    // Even in the middle, and without an edge.
    static Sprite Soft()
    {
        const int Size = 64;
        var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float Edge(int at) => Mathf.SmoothStep(0f, 1f, Mathf.Min(at + 0.5f, Size - at - 0.5f) / (Size * 0.2f));
        var pixels = new Color32[Size * Size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, (byte)(255f * Edge(i % Size) * Edge(i / Size)));
        picture.SetPixels32(pixels);
        picture.Apply(false, true);
        return Sprite.Create(picture, new Rect(0f, 0f, Size, Size), Vector2.one / 2f);
    }

    void OnDestroy() => Now = null;

    void Start() => Night.Now.Turned += Turn;

    void Turn(NightPhase phase)
    {
        if (phase == NightPhase.Demon && GreatDoor.IsBlown) (number.text, below.text) = ("Midnight", "The front door is open.");
        else if (phase == NightPhase.Demon) (number.text, below.text) = ("Midnight", "Your room is still safe, while the door is shut.");
        else if (phase == NightPhase.Out) (number.text, below.text) = ($"Night {Night.Now.State.Number}", $"{NightEvents.InShort}\nBe back in your room by midnight, with the door shut.");
        else if (phase != NightPhase.Home) return;
        sinceNumber = 0f;
    }

    static (string title, string words) Over(NightState state)
    {
        int worth = Bags.Now.WorthIn(Night.Now.Bedroom);
        string loot = worth == 0 ? "No loot in your room." : $"Loot in your room: {worth} coins.";
        int[] caught = Crew.Now.Playing.Where(body => NightRules.Has(state.Caught, body)).ToArray();
        if (caught.Length == 0) return ("The night is over", $"{loot} {(worth == 0 ? "Gerald has nothing to buy." : "Gerald buys it.")}\nThe next night begins when you open the door.");
        string lesson = Lessons[state.Number % Lessons.Length];
        if (caught.Length == Crew.Now.Playing.Count) return (caught.Length == 1 ? "He got you" : "He got everybody", $"{loot}\n{lesson}");
        string names = string.Join(" and ", caught.Select(body => body == Crew.Now.Me ? "you" : Plan.Names[body]));
        return ("The night is over", $"He got {names}. {loot}\n{lesson}");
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
        words.text = Told(toldNow = line.Text.Length);
        words.rectTransform.sizeDelta = new Vector2(Widest, 100f);
        var size = new Vector2(Mathf.Min(Widest, words.preferredWidth), words.preferredHeight);
        words.rectTransform.sizeDelta = new Vector2(Widest, size.y);
        box.rectTransform.sizeDelta = size + new Vector2(4f, 1f) * Around;
        words.rectTransform.anchoredPosition = box.rectTransform.anchoredPosition = new Vector2(0f, Lowest + (size.y + Around) / 2f);
    }

    // In the middle of a word.
    public void Cut(Speaker who)
    {
        if (line.Who == who) line = default;
    }

    // The rest of the sentence is already there, unseen, so nothing jumps.
    string Told(int letters) => $"<size=18><color={Plan.Colors[(int)line.Who]}>{Plan.Names[(int)line.Who]}</color></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";

    // Whoever is home does not know why the night goes on: the door is open, or somebody is not there.
    void Advise(NightState state)
    {
        Crew crew = Crew.Now;
        if (!crew.IsIn || state.Phase != NightPhase.Out && state.Phase != NightPhase.Demon || crew.At(crew.Me).Room != Night.Now.Bedroom || Night.Now.IsTied(crew.Me)) return;
        int away = -1;
        foreach (int body in crew.Playing) if (!Night.Now.IsTied(body) && crew.At(body).Room != Night.Now.Bedroom) away = body;
        bool isOpen = House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut);
        if (isOpen && away < 0 && state.WentOut) crew.Mine.Tell("Shut the door, and the night is over.");
        else if (!isOpen && away >= 0) crew.Mine.Tell($"{Plan.Names[away]} is still out there. The night goes on.");
    }

    void Update()
    {
        bool isRead = Settings.Subtitles.IsOn && line.Text != null && since < line.Shown;
        words.enabled = box.enabled = isRead;
        since += Time.deltaTime;
        if (isRead)
        {
            Reading.May(Claim.Speech);
            int letters = Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length);
            if (letters != toldNow) words.text = Told(toldNow = letters);
        }
        NightState state = Night.Now.State;
        if (state.Phase == NightPhase.Locked && untilFirst > 0f && !Passage.IsShut && Crew.Now.Playing.Count > 0 && Voice.Of((Speaker)Crew.Now.Playing[0]) != null && (untilFirst -= Time.deltaTime) <= 0f) SayFirst();
        Advise(state);
        money.enabled = Shop.Now.IsTrading && House.Now.Here == Night.Now.Bedroom;
        if (moneyNow != state.Money)
        {
            moneyNow = state.Money;
            money.text = moneyNow == 1 ? "1 coin" : $"{moneyNow} coins";
        }
        if (state.Phase == NightPhase.Home && sinceNumber < Fading) (number.text, below.text) = Over(state);
        // It waits for the film of his change, for the scare, and as long as he leans over you.
        bool isFree = !Passage.IsShut && !state.IsDue && !Night.Now.IsTurning && !Hunter.Now.Look.IsScaring && !NightEyes.HasHim;
        if (isFree) sinceNumber += Time.deltaTime;
        number.enabled = below.enabled = band.enabled = isFree && sinceNumber < NumberTime;
        if (!number.enabled) return;
        float seen = Mathf.Clamp01(Mathf.Min(sinceNumber, NumberTime - sinceNumber) / Fading);
        number.color = below.color = new Color(Bone.r, Bone.g, Bone.b, seen);
        band.color = new Color(0f, 0f, 0f, BandDark * seen);
        band.rectTransform.sizeDelta = new Vector2(BandWider * Mathf.Max(number.preferredWidth, Mathf.Min(Widest, below.preferredWidth)), BandHigh);
    }
}
