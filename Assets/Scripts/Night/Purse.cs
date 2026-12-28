using UnityEngine;
using UnityEngine.UI;

// Top right, always: the money of the team.
public class Purse : MonoBehaviour
{
    const float High = 34f, Margin = 12f, CoinWide = 34f;

    Canvas page;
    RectTransform rim, inside;
    Text words;
    int shown = -1;

    void Awake()
    {
        page = Paper.Screen("Money", Hud.Order);
        rim = Paper.Block("Rim", page.transform, new Vector2(-Margin, -Margin), Vector2.zero, Paper.Edge).rectTransform;
        rim.anchorMin = rim.anchorMax = rim.pivot = Vector2.one;
        inside = Paper.Block("Inside", rim, Vector2.zero, Vector2.zero, Paper.Sheet).rectTransform;
        RectTransform coin = Sketch.Add(rim, new Vector2(CoinWide / 2f + 2f, 0f), Coin()).rectTransform;
        coin.anchorMin = coin.anchorMax = new Vector2(0f, 0.5f);
        words = Paper.Write(rim, "", 22, new Vector2(CoinWide, 0f), new Vector2(200f, High), TextAnchor.MiddleLeft, Paper.Ink);
        words.rectTransform.anchorMin = words.rectTransform.anchorMax = words.rectTransform.pivot = new Vector2(0f, 0.5f);
    }

    static Ink[] Coin()
    {
        var pen = new Pen { Color = Paper.Red };
        var frames = new Ink[3];
        for (int f = 0; f < frames.Length; f++)
        {
            frames[f] = new Ink(70 + f);
            foreach (float wide in new[] { 9f, 5f })
            {
                var round = new Vector2[13];
                for (int i = 0; i < round.Length; i++) round[i] = new Vector2(Mathf.Cos(i * Mathf.PI / 6f), Mathf.Sin(i * Mathf.PI / 6f)) * wide;
                frames[f].Curve(pen, round, 1.8f, 0.4f);
            }
        }
        return frames;
    }

    public static string Coins(int count) => count == 1 ? "1 coin" : $"{count} coins";

    void Update()
    {
        page.enabled = !Passage.IsShut && !GreatDoor.IsEnd && !Night.Now.IsTurning;
        int money = Night.Now.State.Money;
        if (money == shown) return;
        shown = money;
        words.text = Coins(money);
        rim.sizeDelta = new Vector2(CoinWide + words.preferredWidth + 12f, High);
        inside.sizeDelta = rim.sizeDelta - Vector2.one * 4f;
    }
}
