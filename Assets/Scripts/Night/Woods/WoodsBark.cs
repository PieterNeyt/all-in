using System.Collections.Generic;
using UnityEngine;

// Bark grows on the hands, the neck and the face of your friends, the deeper the worse. Nobody sees it on himself, until the man in the tree: then it is on his own hands too.
public class WoodsBark : WoodsPart
{
    // From where on it grows, and how much there is at once. The man in the tree does the rest, so many seconds long.
    const float From = 0.54f, To = 0.93f, First = 0.14f, OnTheWay = 0.72f, TreeTakes = 45f, OwnTakes = 30f, Grows = 0.05f;

    // By number of the Speaker.
    public GameObject[] Barks;

    readonly Dictionary<int, WoodsBarkSuit> suits = new Dictionary<int, WoodsBarkSuit>();
    float grown, own;

    // For a mirror: how far it would be on you, for whoever asks.
    public float Grown => grown;

    public override void Show(WoodsMoment now)
    {
        if (now.Stage < WoodsStage.Holes) return;
        if (suits.Count == 0) Dress();
        if (now.Stage >= WoodsStage.Rim)
        {
            float wanted = Mathf.Lerp(First, OnTheWay, Mathf.InverseLerp(From, To, now.Depth));
            if (now.IsFrom(WoodsStage.Tree)) wanted = 1f;
            // It never goes back while you are in here.
            grown = Mathf.MoveTowards(grown, Mathf.Max(grown, wanted), now.Delta * (now.Stage == WoodsStage.Tree ? (1f - OnTheWay) / TreeTakes : Grows));
        }
        if (now.IsFrom(WoodsStage.Tree)) own = Mathf.MoveTowards(own, 1f, now.Delta / OwnTakes);
        foreach ((int body, WoodsBarkSuit suit) in suits) suit.Show(body == Crew.Now.Me ? own : grown);
    }

    public override void Leave()
    {
        foreach (WoodsBarkSuit suit in suits.Values) suit.TakeOff();
        suits.Clear();
        (grown, own) = (0f, 0f);
    }

    void Dress()
    {
        foreach (int body in Crew.Now.Playing)
            if (NightRules.Has(Woods.Now.State.In, body)) suits[body] = new WoodsBarkSuit(Barks[body], Crew.Now.Bodies[body].GetComponentInChildren<OwnBody>(true).Gait.Walker.transform, body == Crew.Now.Me);
    }
}
