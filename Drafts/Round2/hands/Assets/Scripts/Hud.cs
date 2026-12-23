using UnityEngine;
using UnityEngine.UI;

// Bottom right: the three slots and what is in them, the suitcase of whoever has it, and the watch. At the top: what the two have to know
// about sitting on each other. In every scene where somebody walks; the slots only where there are things to carry.
public class Hud : MonoBehaviour
{
    // Everything else on the screen goes over it.
    public const int Order = -2;
    const float TogetherAt = 270f, Raised = 5f;

    // One frame on the paper, with a drawing that is only made again when it changes.
    class Frame
    {
        public readonly RectTransform Place;
        readonly Image rim, sheet;
        Sketch sketch;
        string shown = "";

        public Frame(Transform parent, Vector2 at, string cap)
        {
            rim = Paper.Block("Slot", parent, at, Vector2.one * HudRules.Slot, Paper.Edge);
            Place = rim.rectTransform;
            sheet = Paper.Block("Inside", Place, Vector2.zero, Vector2.one * (HudRules.Slot - 4f), Paper.Sheet);
            Paper.Write(Place, cap, 12, new Vector2(-HudRules.Slot / 2f + 10f, HudRules.Slot / 2f - 10f), new Vector2(20f, 16f), TextAnchor.MiddleCenter, Paper.Faded);
        }

        // Faint: nothing in it.
        public void Show(string what, System.Func<Ink[]> draw, bool isChosen, bool isFaint)
        {
            float strong = isFaint ? 0.55f : 0.95f;
            Color edge = isChosen ? Paper.Red : Paper.Edge;
            (rim.color, sheet.color) = (new Color(edge.r, edge.g, edge.b, isChosen ? 1f : strong), new Color(Paper.Sheet.r, Paper.Sheet.g, Paper.Sheet.b, strong));
            if (what == shown) return;
            shown = what;
            if (sketch != null) Destroy(sketch.gameObject);
            sketch = what == "" ? null : Sketch.Add(Place, Vector2.zero, draw());
        }
    }

    GameObject page;
    RectTransform corner;
    readonly Frame[] slots = new Frame[CarryRules.Slots];
    Frame inCase, watch;
    Text time, together;
    Image strip;
    NetStage stage;
    Carrying carrying;
    Moving castle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Hud").AddComponent<Hud>().gameObject);

    void Awake()
    {
        Canvas canvas = Paper.Screen("In the corner", Order);
        page = canvas.gameObject;
        page.transform.SetParent(transform, false);
        corner = new GameObject("Corner").AddComponent<RectTransform>();
        corner.SetParent(page.transform, false);
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
        corner.sizeDelta = new Vector2(HudRules.Wide, HudRules.Tall);

        for (int i = 0; i < slots.Length; i++) slots[i] = new Frame(corner, At(i, 0), (i + 1).ToString());
        inCase = new Frame(corner, At(0, 1), "");
        watch = new Frame(corner, At(2, 1), "");
        Image paper = Paper.Block("Time", corner, At(1, 1) + new Vector2(2f, 0f), new Vector2(HudRules.Slot, 26f), Paper.Sheet);
        time = Paper.Write(paper.transform, "", 18, Vector2.zero, new Vector2(HudRules.Slot, 26f), TextAnchor.MiddleCenter, Paper.Ink);

        strip = Paper.Block("Together", page.transform, new Vector2(0f, TogetherAt), Vector2.zero, Paper.Sheet);
        together = Paper.Write(strip.transform, "", 19, Vector2.zero, new Vector2(900f, 30f), TextAnchor.MiddleCenter, Paper.Ink);
        page.SetActive(false);
    }

    // From the middle of the corner.
    static Vector2 At(int column, int row) => new Vector2((column - 1) * (HudRules.Slot + HudRules.Gap), (row - 0.5f) * (HudRules.Slot + HudRules.Gap));

    // After the story and the hands of this frame.
    void LateUpdate()
    {
        if (stage != NetStage.Now)
        {
            stage = NetStage.Now;
            (carrying, castle) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Moving>());
        }
        float hour = stage == null ? -1f : Hour();
        bool isShown = stage != null && stage.Me.HasControl && (carrying != null || hour >= 0f);
        if (page.activeSelf != isShown) page.SetActive(isShown);
        if (!isShown) return;
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));
        ShowTime(hour);
        ShowThings();
    }

    // Both computers know the step of the story and the clock of the castle, so both watches say the same.
    float Hour()
    {
        if (castle != null) return castle.State.Clock - 12f;
        if (stage.Story == null) return -1f;
        StoryState now = stage.Story.State;
        return HudRules.Hour(stage.gameObject.scene.name, stage.Story is Story ? (int)now.Chapter / (float)Chapter.End : now.Step);
    }

    void ShowTime(float hour)
    {
        bool isKnown = hour >= 0f;
        watch.Place.gameObject.SetActive(isKnown);
        time.transform.parent.gameObject.SetActive(isKnown);
        if (!isKnown) return;
        int minutes = HudRules.Minutes(hour);
        string words = HudRules.Words(minutes);
        watch.Show(words, () => HudThings.Watch(minutes), false, false);
        time.text = words;
    }

    void ShowThings()
    {
        bool hasThings = carrying != null, hasCase = hasThings && carrying.HasCase;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].Place.gameObject.SetActive(hasThings);
            if (!hasThings) continue;
            string name = carrying.NameIn(i);
            bool isHeld = carrying.InHand == i;
            slots[i].Show(name, () => HudThings.Draw(name), isHeld, name == "");
            slots[i].Place.anchoredPosition = At(i, 0) + Vector2.up * (isHeld ? Raised : 0f);
        }
        inCase.Place.gameObject.SetActive(hasCase);
        if (hasCase)
        {
            string name = carrying.NameInCase;
            inCase.Show(name == "" ? "suitcase" : name, () => name == "" ? HudThings.Suitcase() : HudThings.Draw(name), false, name == "");
        }
        string words = hasThings ? carrying.Together : "";
        strip.gameObject.SetActive(words != "");
        if (words == "" || words == together.text) return;
        together.text = words;
        strip.rectTransform.sizeDelta = new Vector2(together.preferredWidth + 36f, 34f);
    }
}
