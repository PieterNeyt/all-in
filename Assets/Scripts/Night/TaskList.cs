using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// The tasks of the night at the left above: all of them as long as focus is held, and otherwise only what is left, for a moment, when the night begins or something changes.
// Whoever does nothing useful for a while sees it again. The words are those of the board, see ChoreWords.
public class TaskList : MonoBehaviour
{
    const float AtBegin = 6f, OnChange = 4f, StuckAfter = 60f, Comes = 0.2f, Goes = 0.6f, Often = 0.5f;
    const float Left = 24f, Top = 22f, Indent = 30f, RowHigh = 30f, BarHigh = 12f, BarWide = 150f, Room = 600f, Apart = 12f, DoneSeen = 0.55f;
    // Of the hint: it swells twice.
    const float Swells = 0.05f, Swell = 1.2f;

    enum Page : byte { None, Left, Begin, All }

    CanvasGroup page;
    RectTransform list;
    (int task, RectTransform fill)[] bars = System.Array.Empty<(int, RectTransform)>();
    Page shown;
    string written = "", news = "", useful = "";
    float left, still, untilLook, hint = 99f;
    int night;
    NightPhase phase;
    float y;

    void Start()
    {
        Canvas canvas = Paper.Screen("Tasks", Hud.Order);
        canvas.transform.SetParent(transform, false);
        page = canvas.gameObject.AddComponent<CanvasGroup>();
        (page.alpha, page.blocksRaycasts) = (0f, false);
        list = new GameObject("List").AddComponent<RectTransform>();
        list.SetParent(canvas.transform, false);
        (list.anchorMin, list.anchorMax, list.pivot, list.sizeDelta) = (Vector2.up, Vector2.up, Vector2.up, Vector2.zero);
        list.anchoredPosition = new Vector2(Left, -Top);
    }

    void LateUpdate()
    {
        bool isThere = Chores.Now.State.Night > 0 && Crew.Now.IsIn && Crew.Now.Mine.HasControl && !Passage.IsShut && !LastDay.Now.IsUnderway && !Woods.Now.IsMine;
        if (isThere) Listen();
        isThere &= !NightWords.Now.HasTitle;
        bool isAll = isThere && LootGlow.IsHeld;
        // Not over what his hands are at.
        isThere &= isAll || !(Crew.Now.Mine.Aimed is Handle { Owner: IShowsMove });
        if (isAll) Show(Page.All);
        else if (isThere && left > 0f)
        {
            Show(shown == Page.Begin ? Page.Begin : Page.Left);
            left -= Time.unscaledDeltaTime;
        }
        bool isSeen = isAll || isThere && left > 0f;
        page.alpha = Mathf.MoveTowards(page.alpha, isSeen ? 1f : 0f, Time.unscaledDeltaTime / (isSeen ? Comes : Goes));
        if (page.alpha == 0f) shown = Page.None;
        foreach ((int task, RectTransform fill) in bars) fill.sizeDelta = new Vector2(BarWide * Mathf.Clamp01(Chores.Now.Progress(task)), fill.sizeDelta.y);
        hint += Time.unscaledDeltaTime;
        list.localScale = Vector3.one * (1f + (hint < Swell * 2f && !Settings.CalmCamera.IsOn ? Swells * Mathf.Abs(Mathf.Sin(hint / Swell * Mathf.PI)) : 0f));
    }

    // What makes it come by itself.
    void Listen()
    {
        still += Time.deltaTime;
        if ((untilLook -= Time.unscaledDeltaTime) > 0f) return;
        untilLook = Often;
        NightState now = Night.Now.State;
        bool isBegin = phase != NightPhase.Out && now.Phase == NightPhase.Out || night == 0;
        (phase, night) = (now.Phase, Chores.Now.State.Night);
        string told = News();
        if (isBegin) Come(Page.Begin, AtBegin);
        else if (told != news) Come(Page.Left, OnChange);
        news = told;
        string does = $"{Chores.Now.State.Tonight.Sum(d => d.Done)} {now.Money} {now.Opened.Count(o => o)} {Chores.Now.State.Parts} {Bags.Now.State.Things.Count(t => t.Body == Crew.Now.Me)} {Shop.Now.State.Parts}";
        if (does != useful || now.Phase != NightPhase.Out) (useful, still) = (does, 0f);
        if (still < StuckAfter) return;
        (still, hint) = (0f, 0f);
        Come(Page.Begin, AtBegin);
    }

    void Come(Page what, float seconds)
    {
        if (shown != Page.All) shown = what;
        left = seconds;
    }

    static string News()
    {
        var all = new StringBuilder().Append(Chores.Now.State.Night).Append(ChoreWords.Bomb).Append(ChoreWords.Lost).Append(ChoreWords.Porter);
        foreach (ChoreDeal deal in Chores.Now.State.Tonight) all.Append('|').Append(deal.Task).Append(deal.IsDone);
        return all.ToString();
    }

    // ---- What stands there, only written again when it is something else

    void Show(Page what)
    {
        shown = what;
        ChoreDeal[] deals = ChoreWords.InOrder.Where(d => what == Page.All || !d.IsDone).ToArray();
        string now = $"{what} {News()} {string.Join(" ", deals.Select(d => d.Done > 0f))}";
        if (now == written) return;
        written = now;
        foreach (Transform old in list) Destroy(old.gameObject);
        y = 0f;
        if (what != Page.Left) Say(ChoreWords.Goal, 17, 0f, Bare.White, 26f);
        int done = Chores.Now.State.Tonight.Count(d => d.IsDone), all = Chores.Now.State.Tonight.Count;
        if (NightPorter.Now.State.HasTold && (what == Page.All || deals.Length == 0)) Say($"{done} / {all} done", 22, 0f, Bare.Gold, 34f);
        if (ChoreWords.Porter != "") Say(ChoreWords.Porter, 20, 0f, Bare.Gold, RowHigh);
        bars = deals.Select(d => (d.Task, Row(d))).Where(b => b.Item2 != null).ToArray();
        y -= 4f;
        Sign.Add(list, SignKind.Bomb, new Vector2(10f, y - 13f), 20f, Bare.Light);
        Say(ChoreWords.Bomb, 17, Indent, Bare.White, 26f);
        if (ChoreWords.Lost == "") return;
        // The sign that also hangs above it.
        Sign.Add(list, SignKind.Diamond, new Vector2(10f, y - 13f), 16f, QuestGlow.Sky);
        Say(ChoreWords.Lost, 17, Indent, Bare.White, 26f);
    }

    NameInk Say(string words, int size, float from, int colour, float high)
    {
        NameInk made = Bare.Write(list, words, size, new Vector2(from + Room / 2f, y - high / 2f), new Vector2(Room, high), TextAnchor.MiddleLeft, colour);
        y -= high;
        return made;
    }

    // Gives how far the bar has to be filled when somebody has begun, otherwise null.
    RectTransform Row(ChoreDeal deal)
    {
        float middle = y - RowHigh / 2f;
        if (deal.IsDone) Sign.Add(list, SignKind.Tick, new Vector2(10f, middle), 20f, Bare.Ready);
        else if (deal.IsBomb) Sign.Add(list, SignKind.Bomb, new Vector2(10f, middle), 22f, Bare.Light);
        NameInk what = Say(ChoreWords.What(deal), 20, Indent, Bare.White, RowHigh);
        float x = Indent + Bare.Wide(what);
        NameInk where = Bare.Write(list, ChoreWords.NameOf(deal.Room), 18, new Vector2(x + Apart + Room / 2f, middle), new Vector2(Room, RowHigh), TextAnchor.MiddleLeft, Bare.Gold);
        float after = x + Apart * 2f + Bare.Wide(where);
        for (int i = 0; i < deal.People; i++) Sign.Add(list, SignKind.Person, new Vector2(after + 6f + i * 16f, middle), 19f, deal.IsDone ? Fade(Bare.Light) : Bare.Light);
        if (deal.IsDone)
        {
            what.Words.canvasRenderer.SetAlpha(DoneSeen);
            where.Words.canvasRenderer.SetAlpha(DoneSeen);
            Paper.Block("Through", list, new Vector2((Indent + x) / 2f, middle - 1f), new Vector2(x - Indent + 6f, 2f), Bare.Light);
            return null;
        }
        if (deal.Done <= 0f) return null;
        Paper.Block("Bar", list, new Vector2(Indent + BarWide / 2f, y - 2f), new Vector2(BarWide + 4f, 8f), new Color(0.05f, 0.03f, 0.04f, 0.8f));
        Image fill = Paper.Block("Done", list, new Vector2(Indent, y - 2f), new Vector2(0f, 4f), Bare.Golden);
        fill.rectTransform.pivot = new Vector2(0f, 0.5f);
        y -= BarHigh;
        return fill.rectTransform;
    }

    static Color Fade(Color color) => new Color(color.r, color.g, color.b, DoneSeen);
}
