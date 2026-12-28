using System.Collections.Generic;
using UnityEngine;

// Whoever was too late in the woods is overgrown for good, wherever his body is brought. Stands outside the woods.
public class WoodsBarkDead : MonoBehaviour
{
    const float LooksAgain = 0.5f;

    // By number of the Speaker.
    public GameObject[] Barks;

    readonly Dictionary<BodyLook, WoodsBarkSuit> suits = new Dictionary<BodyLook, WoodsBarkSuit>();
    float untilLook;

    void LateUpdate()
    {
        if (Woods.Now.State.Lost == 0) return;
        if ((untilLook -= Time.deltaTime) < 0f) Look();
        foreach ((BodyLook body, WoodsBarkSuit suit) in suits) if (body != null) suit.Show(1f);
    }

    void Look()
    {
        untilLook = LooksAgain;
        foreach (BodyLook body in FindObjectsByType<BodyLook>())
            if (NightRules.Has(Woods.Now.State.Lost, body.Who) && !suits.ContainsKey(body)) suits[body] = new WoodsBarkSuit(Barks[body.Who], body.transform, false);
    }
}
