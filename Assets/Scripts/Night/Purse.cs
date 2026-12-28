using UnityEngine;

// Top right, under the clock: the money of the team.
public class Purse : MonoBehaviour
{
    static readonly Vector2 Place = new Vector2(-116f, -66f), Size = new Vector2(200f, 26f);

    Canvas page;
    NameInk words;
    int shown = -1;

    void Awake()
    {
        page = Paper.Screen("Money", Hud.Order);
        words = Bare.Write(page.transform, "", 18, Place, Size, TextAnchor.MiddleRight, Bare.Gold);
        RectTransform at = words.Words.rectTransform;
        (at.anchorMin, at.anchorMax, at.anchoredPosition) = (Vector2.one, Vector2.one, Place);
    }

    public static string Coins(int count) => count == 1 ? "1 coin" : $"{count} coins";

    void Update()
    {
        page.enabled = !Passage.IsShut && !GreatDoor.IsEnd && !Night.Now.IsTurning && !ShopPage.IsOpen && !SkipVote.IsWatching;
        int money = Night.Now.State.Money;
        if (money == shown) return;
        shown = money;
        words.Words.text = Coins(money);
    }
}
