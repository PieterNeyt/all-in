using UnityEngine;
using UnityEngine.UI;

// A strip of paper at the top for what happens between the two computers. Below everything black, so it is never in an ending.
public class NetNotice : MonoBehaviour
{
    const float Lasts = 9f, Fades = 0.6f, High = 310f;

    static NetNotice here;

    CanvasGroup page;
    float left = Lasts;

    public static bool IsShown => here != null;

    public static void Show(string words)
    {
        if (here != null) Destroy(here.gameObject);
        Canvas canvas = Paper.Screen("Notice", Hud.Order + 1);
        Image strip = Paper.Block("Strip", canvas.transform, new Vector2(0f, High), Vector2.zero, Paper.Sheet);
        Text text = Paper.Write(strip.transform, words, 20, Vector2.zero, new Vector2(1100f, 30f), TextAnchor.MiddleCenter, Paper.Ink);
        strip.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 40f, 38f);
        here = canvas.gameObject.AddComponent<NetNotice>();
        here.page = canvas.gameObject.AddComponent<CanvasGroup>();
        (here.page.alpha, here.page.blocksRaycasts) = (0f, false);
    }

    // Also when whoever is left alone pauses the game.
    void Update()
    {
        bool isRead = Reading.May(Claim.News);
        page.gameObject.GetComponent<Canvas>().enabled = isRead;
        if (!isRead) return;
        left -= Time.unscaledDeltaTime;
        page.alpha = Mathf.Clamp01(Mathf.Min(Lasts - left, left) / Fades);
        if (left <= 0f) Destroy(gameObject);
    }
}
