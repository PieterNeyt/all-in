using UnityEngine;
using UnityEngine.UI;

// A little card on a string above a piece of loot, with how much life force there is in it: for each of them Gerald gives a coin.
public class PriceTag : MonoBehaviour
{
    const float String = 16f, High = 38f, Glides = 18f, Edge = 24f;

    RectTransform card;
    CanvasGroup page;
    Canvas canvas;
    Text words;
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
        // It stands on its string, so that it never covers the thing.
        tag.card = Paper.Block("String", canvas.transform, Vector2.zero, new Vector2(1.5f, String), Paper.Edge).rectTransform;
        tag.card.pivot = new Vector2(0.5f, 0f);
        RectTransform rim = Paper.Block("Rim", tag.card, new Vector2(0f, String / 2f + High / 2f), new Vector2(66f, High), Paper.Edge).rectTransform;
        rim.localRotation = Quaternion.Euler(0f, 0f, 3f);
        Paper.Block("Inside", rim, Vector2.zero, new Vector2(63f, High - 3f), Paper.Sheet);
        tag.words = Paper.Write(rim, "", 19, new Vector2(0f, 6f), new Vector2(60f, 24f), TextAnchor.MiddleCenter, Paper.Red);
        Paper.Write(rim, "life force", 12, new Vector2(0f, -10f), new Vector2(62f, 16f), TextAnchor.MiddleCenter, Paper.Ink);
        canvas.enabled = false;
        return tag;
    }

    public void Hide()
    {
        if (canvas.enabled) canvas.enabled = false;
    }

    public void Show(int coins, Bounds box, Camera view, float strength)
    {
        Vector3 seen = view.WorldToViewportPoint(new Vector3(box.center.x, box.max.y, box.center.z));
        if (seen.z <= 0f)
        {
            Hide();
            return;
        }
        float wide = HudRules.High * view.aspect / 2f - Edge * 2f;
        var goes = new Vector2(Mathf.Clamp((seen.x - 0.5f) * HudRules.High * view.aspect, -wide, wide), Mathf.Min((seen.y - 0.5f) * HudRules.High, HudRules.High / 2f - Edge - High - String));
        at = canvas.enabled ? Vector2.Lerp(at, goes, 1f - Mathf.Exp(-Glides * Time.unscaledDeltaTime)) : goes;
        card.anchoredPosition = at;
        page.alpha = strength;
        if (!canvas.enabled) canvas.enabled = true;
        if (coins == shown) return;
        shown = coins;
        words.text = coins.ToString();
    }
}
