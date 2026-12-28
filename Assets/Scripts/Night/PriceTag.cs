using UnityEngine;

// Above a piece of loot, how much life force there is in it: for each of them Gerald gives a coin.
public class PriceTag : MonoBehaviour
{
    const float Above = 10f, High = 44f, Glides = 18f, Edge = 24f;

    RectTransform card;
    CanvasGroup page;
    Canvas canvas;
    NameInk words;
    int shown = -1;
    Vector2 at;

    public static PriceTag Make(Transform parent)
    {
        Canvas canvas = Paper.Screen("Price tag", Hud.Order - 1);
        canvas.transform.SetParent(parent, false);
        var tag = canvas.gameObject.AddComponent<PriceTag>();
        tag.canvas = canvas;
        tag.page = canvas.gameObject.AddComponent<CanvasGroup>();
        tag.page.blocksRaycasts = false;
        tag.card = new GameObject("Price").AddComponent<RectTransform>();
        tag.card.SetParent(canvas.transform, false);
        tag.words = Bare.Write(tag.card, "", 26, new Vector2(0f, Above + 24f), new Vector2(90f, 36f), TextAnchor.MiddleCenter, Bare.Gold);
        Bare.Write(tag.card, "life force", 14, new Vector2(0f, Above + 4f), new Vector2(120f, 20f), TextAnchor.MiddleCenter, Bare.White);
        canvas.enabled = false;
        return tag;
    }

    public void Hide()
    {
        if (canvas.enabled) canvas.enabled = false;
    }

    public void Show(int coins, Bounds box, Camera view, float strength)
    {
        Vector3 seen = view.WorldToViewportPoint(StrangeHall.Seen(new Vector3(box.center.x, box.max.y, box.center.z)));
        if (seen.z <= 0f)
        {
            Hide();
            return;
        }
        float wide = HudRules.High * view.aspect / 2f - Edge * 2f;
        var goes = new Vector2(Mathf.Clamp((seen.x - 0.5f) * HudRules.High * view.aspect, -wide, wide), Mathf.Min((seen.y - 0.5f) * HudRules.High, HudRules.High / 2f - Edge - High - Above));
        at = canvas.enabled ? Vector2.Lerp(at, goes, 1f - Mathf.Exp(-Glides * Time.unscaledDeltaTime)) : goes;
        card.anchoredPosition = at;
        page.alpha = strength;
        if (!canvas.enabled) canvas.enabled = true;
        if (coins == shown) return;
        shown = coins;
        words.Words.text = coins.ToString();
    }
}
