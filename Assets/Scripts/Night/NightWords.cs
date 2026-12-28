using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The only words of the night on the screen: what somebody says, which night begins and how it ends.
public class NightWords : MonoBehaviour
{
    // As in Stage: on a screen that is 720 high the words stay in the lowest strip.
    const float Widest = 860f, Lowest = -346f, Around = 12f;
    // How long the number of the night is there, and how long it takes to come and go.
    const float NumberTime = 5f, LongTime = 8f, Fading = 0.8f;
    // The band behind it: how high, how much wider than the words, and how dark.
    const float BandAt = 245f, BandHigh = 190f, BandWider = 1.4f, BandDark = 0.75f;
    static readonly Color Bone = new Color32(236, 226, 203, 255);
    // After a catch, another one every night.
    static readonly string[] Lessons =
    {
        "He hears you run from ten metres. Crouched, he does not hear your steps.",
        "He stands still when he first sees you. Go then, and shut the door behind you.",
        "A cupboard only helps when he did not see you go in.",
        "He hears your voice too. Whisper.",
        "Twice he hangs you up somewhere. The third time he kills you.",
        "From a hook you can work yourself loose, and a friend is faster. Call: friends hear you, he does not.",
    };

    public static NightWords Now { get; private set; }
    // Which night it is, large in the middle: the list waits for it.
    public bool HasTitle => number.enabled;

    Text words, number, below;
    Image box, band;
    Line line;
    string by, tint;
    float since, sinceNumber = NumberTime, stays = NumberTime, untilFirst = 1.5f;
    int toldNow, lives = NightRules.Lives;
    bool isCounting, wasOn;
    // A bit for every body that was dead in the last moment of the night, or hung and was brought away as well: when it is over the state does not know it any more.
    int killed;

    void Awake()
    {
        Now = this;
        Transform page = Paper.Screen("Words of the night", 5).transform;
        box = Paper.Block("Box", page, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.6f));
        words = Paper.Write(page, "", 24, Vector2.zero, new Vector2(Widest, 100f), TextAnchor.MiddleCenter, Bone);
        words.supportRichText = true;

        band = Paper.Block("Band", page, new Vector2(0f, BandAt), Vector2.zero, Color.clear);
        band.sprite = Soft();
        number = Paper.Write(page, "", 44, new Vector2(0f, 278f), new Vector2(600f, 80f), TextAnchor.MiddleCenter, Bone);
        number.font = Fonts.Title;
        below = Paper.Write(page, "", 22, new Vector2(0f, 196f), new Vector2(Widest, 96f), TextAnchor.UpperCenter, Bone);
        below.supportRichText = true;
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
        if (phase == NightPhase.Demon && (GreatDoor.IsBlown || GreatDoor.Now.State.Left >= 0f)) Show("Midnight", "The front door is open. Get out.");
        else if (phase == NightPhase.Demon && Woods.Holds(Crew.Now.Me)) Show("Midnight", "He is whole, but he does not find you in here.", LongTime);
        else if (phase == NightPhase.Demon)
        {
            Show("Midnight", ToOne(), LongTime);
            isCounting = true;
        }
        else if (phase == NightPhase.Out && LastDay.Now.State.HasChase) Show("The last day", "The bomb is where you left it. Bring it to the front door.", LongTime);
        else if (phase == NightPhase.Out && LastDay.Now.IsOn) Show("The last day", "His true soul is somewhere deep in this house.\nThere is no way back. Stay together.", LongTime);
        else if (phase == NightPhase.Out) Show($"Night {Night.Now.State.Number}", $"{Tonight}{NightEvents.InShort}\nBe back in your room by midnight, with the door shut.\n<color=#e0b04a>{SkillRules.Yours(Crew.Now.Me, Keys.Cap(Do.Skill))}</color>{Visitors.Tonight}", LongTime);
        else if (phase == NightPhase.Home) Show("", "");
    }

    static string Tonight => NightEvents.Name == "" ? "Nothing strange tonight.\n" : $"<size=30><color=#e2583c>TONIGHT: {NightEvents.Name.ToUpperInvariant()}</color></size>\n";

    void Show(string title, string words, float seconds = NumberTime)
    {
        (number.text, below.text, stays, sinceNumber, isCounting) = (title, words, seconds, 0f, false);
    }

    static string ToOne() => $"He is whole. Be in your room by one o'clock, or you die.\n{HourClock.Seconds} seconds";

    // After every time that he takes whoever plays here, and when a friend has brought him back.
    void ShowLives(NightState state)
    {
        int now = state.Lives[Crew.Now.Me], before = lives;
        lives = now;
        bool isDead = Spectate.Now.IsOn && Night.Now.IsDead(Crew.Now.Me), wasDead = wasOn;
        wasOn = isDead;
        if (state.Phase is not (NightPhase.Out or NightPhase.Demon)) return;
        if (isDead && !wasDead) Show("You are dead", $"{Spectate.Where(Crew.Now.Me)}\n{Spectate.How(Crew.Now.Me)}", LongTime);
        else if (!isDead && wasDead && LastDay.Now.IsWayBack) Show("Once more", "You are back beside the bomb. Bring it to the front door.", LongTime);
        else if (!isDead && wasDead) Show("You live again", $"{now} lives left tonight.");
        else if (now > 0 && now < before) Show("You lost a life", now == 1 ? "1 life left tonight. The next time he kills you." : $"{now} lives left tonight.");
    }

    (string title, string words) Over(NightState state)
    {
        if (LastDay.Now.IsOn && !Crew.Now.Playing.All(body => NightRules.Has(killed, body))) return ("The last day", LastDay.Now.State.HasChase ? "It goes on when you open the door." : "It begins when you open the door.");
        if (LastDay.Now.IsOn) return (Crew.Now.Playing.Count == 1 ? "You were dead" : "Everybody was dead", "You wake up. Your coins are back.\nThe last day begins again when you open the door.");
        int worth = Bags.Now.WorthIn(Night.Now.Bedroom);
        string loot = worth == 0 ? "No loot in your room." : $"Loot in your room: {worth} coins.";
        string lesson = Lessons[state.Number % Lessons.Length];
        int[] dead = Crew.Now.Playing.Where(Night.Now.IsDead).ToArray();
        string where = string.Join(" ", dead.Select(Spectate.Where));
        if (Crew.Now.Playing.All(body => NightRules.Has(killed, body)))
        {
            string cost = state.Lost == 0 ? "There were no coins to take." : state.Lost == 1 ? "1 coin is gone." : $"{state.Lost} coins are gone.";
            return (Crew.Now.Playing.Count == 1 ? "You were dead" : "Everybody was dead", $"{(Crew.Now.Playing.Count == 1 ? "You wake up in your bed." : "You all wake up in your beds.")} {cost} {loot}\n{lesson}");
        }
        if (dead.Length > 0) return ("The night is over", $"{where} {loot}\n{Spectate.How(dead[0])}");
        int[] caught = Crew.Now.Playing.Where(body => NightRules.Has(state.Caught, body)).ToArray();
        if (caught.Length == 0) return ("The night is over", $"{loot} {(state.IsGeraldAway ? "Gerald is away today." : worth == 0 ? "Gerald has nothing to buy." : "Gerald buys it.")}\nThe next night begins when you open the door.");
        string names = string.Join(" and ", caught.Select(body => body == Crew.Now.Me ? "you" : NetPlayer.NameOf(body)));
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
        Line said = entry.Say(variant);
        Read(said, Plan.Names[(int)said.Who], Plan.Colors[(int)said.Who], IsOfUse(entry.Group));
    }

    static bool IsOfUse(string group) => group is "gerald.hint" or "gerald.firsttask" or "gerald.firstback" or "gerald.firstsell" or "gerald.firstpart" or "gerald.last";

    // Under another name than whoever has the voice.
    public void Read(Line said, string name, string colour, bool isPinned = false)
    {
        Logbook.Now.Add(name, colour, said.Text, isPinned);
        (line, since, by, tint) = (said, 0f, name, colour);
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
    string Told(int letters) => $"<size=18><color={tint}>{by}</color></size>\n{line.Text.Substring(0, letters)}<color=#00000000>{line.Text.Substring(letters)}</color>";

    // Whoever is home does not know why the night goes on: the door is open, or somebody is not there.
    void Advise(NightState state)
    {
        Crew crew = Crew.Now;
        if (LastDay.Now.IsUnderway || !crew.IsIn || state.Phase != NightPhase.Out && state.Phase != NightPhase.Demon || crew.At(crew.Me).Room != Night.Now.Bedroom || !Night.Now.IsLoose(crew.Me)) return;
        int away = -1, hung = -1, dead = -1;
        foreach (int body in crew.Playing)
        {
            if (Night.Now.IsDead(body)) dead = body;
            else if (Night.Now.IsTied(body)) hung = body;
            else if (crew.At(body).Room != Night.Now.Bedroom) away = body;
        }
        bool isOpen = House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut);
        string left = dead < 0 ? "" : " " + Spectate.Where(dead);
        if (hung >= 0) crew.Mine.Tell($"{NetPlayer.NameOf(hung)} hangs somewhere. Follow the groans, and get them loose.{(state.Phase == NightPhase.Demon ? " Hurry." : "")}");
        else if (isOpen && away < 0 && state.WentOut) crew.Mine.Tell($"Shut the door, and the night is over.{left}");
        else if (!isOpen && away >= 0) crew.Mine.Tell($"{NetPlayer.NameOf(away)} is still {(Woods.Holds(away) ? "in the Glutton" : "out there")}. The night goes on.{left}");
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
        ShowLives(state);

        if (state.Phase == NightPhase.Home && sinceNumber < Fading) (number.text, below.text) = Over(state);
        if (isCounting && HourClock.IsLate) below.text = ToOne();
        // It waits for the film of his change, for the scare, and as long as he leans over you.
        bool isFree = !Passage.IsShut && !state.IsDue && !Night.Now.IsTurning && !Hunter.Now.Look.IsScaring && !NightEyes.HasHim && House.Now.Film < 0;
        if (isFree) sinceNumber += Time.deltaTime;
        number.enabled = below.enabled = band.enabled = isFree && sinceNumber < stays;
        if (!number.enabled) return;
        float seen = Mathf.Clamp01(Mathf.Min(sinceNumber, stays - sinceNumber) / Fading);
        number.color = below.color = new Color(Bone.r, Bone.g, Bone.b, seen);
        band.color = new Color(0f, 0f, 0f, BandDark * seen);
        // Lower for every line that there is more.
        float more = Mathf.Max(0f, below.preferredHeight - 84f);
        band.rectTransform.sizeDelta = new Vector2(BandWider * Mathf.Max(number.preferredWidth, Mathf.Min(Widest, below.preferredWidth)), BandHigh + more);
        band.rectTransform.anchoredPosition = new Vector2(0f, BandAt - more / 2f);
    }

    // After whoever ends somebody in this frame, and Night itself comes before.
    void LateUpdate()
    {
        NightState state = Night.Now.State;
        if (state.Phase == NightPhase.Home) return;
        killed = state.Dead;
        for (int body = 0; body < Crew.Most; body++) if (LastBlow.Now.Has(body)) killed |= 1 << body;
    }
}
