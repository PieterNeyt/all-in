using UnityEngine;

// With the Glutton: how much he had, and how much he still wants.
public class FeedMeter : MonoBehaviour
{
    const float Wide = 320f, Thick = 12f, FromTop = 74f, Comes = 0.3f;

    CanvasGroup page;
    RectTransform fill;
    NameInk had, left;
    int shown = -1, wanted;

    public static FeedMeter Make(Transform parent)
    {
        Canvas canvas = Paper.Screen("Feed meter", Hud.Order);
        canvas.transform.SetParent(parent, false);
        var meter = canvas.gameObject.AddComponent<FeedMeter>();
        meter.page = canvas.gameObject.AddComponent<CanvasGroup>();
        (meter.page.alpha, meter.page.blocksRaycasts) = (0f, false);
        float middle = HudRules.High / 2f - FromTop;
        meter.had = Bare.Write(canvas.transform, "", 24, new Vector2(0f, middle + 26f), new Vector2(600f, 34f), TextAnchor.MiddleCenter, Bare.Gold);
        Paper.Block("Bar", canvas.transform, new Vector2(0f, middle), new Vector2(Wide + 6f, Thick + 6f), new Color(0.05f, 0.03f, 0.04f, 0.8f));
        meter.fill = Paper.Block("Fed", canvas.transform, new Vector2(-Wide / 2f, middle), new Vector2(0f, Thick), Bare.Golden).rectTransform;
        meter.fill.pivot = new Vector2(0f, 0.5f);
        meter.left = Bare.Write(canvas.transform, "", 18, new Vector2(0f, middle - 24f), new Vector2(600f, 28f), TextAnchor.MiddleCenter, Bare.White);
        return meter;
    }

    // Share: from 0 to 1, and it grows when he has swallowed.
    public void Show(bool isSeen, float share, int need)
    {
        page.alpha = Mathf.MoveTowards(page.alpha, isSeen ? 1f : 0f, Time.unscaledDeltaTime / Comes);
        fill.sizeDelta = new Vector2(Wide * share, Thick);
        int now = Mathf.RoundToInt(share * need);
        if (now == shown && need == wanted) return;
        (shown, wanted) = (now, need);
        had.Words.text = $"Fed {now} of {need} life force";
        left.Words.text = now < need ? $"{need - now} to go. Any loot will do" : "He has had enough";
    }
}
