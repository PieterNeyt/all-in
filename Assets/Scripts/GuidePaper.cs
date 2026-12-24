using System;
using UnityEngine;
using UnityEngine.UI;

// The paper of the host: a plan that moves along with the castle, and two lines. Small, in the corner at the top, beside whatever happens.
public class GuidePaper
{
    const float Beyond = 40f, Appears = 0.35f;

    readonly CanvasGroup page;
    readonly RectTransform card;
    readonly Text words;
    readonly KeyLine key;
    RectTransform plan;
    float shownFor;
    int drawn;

    public GuidePaper(Transform parent)
    {
        Canvas canvas = Paper.Screen("Paper of the host", Hud.Order + 1);
        canvas.transform.SetParent(parent, false);
        page = canvas.gameObject.AddComponent<CanvasGroup>();
        (page.interactable, page.blocksRaycasts) = (false, false);
        card = Paper.Block("Card", canvas.transform, Vector2.zero, GuideRules.Card, Paper.Edge).rectTransform;
        card.anchorMin = card.anchorMax = card.pivot = Vector2.one;
        Paper.Block("Inside", card, Vector2.zero, GuideRules.Card - Vector2.one * 4f, Paper.Sheet);
        words = Paper.Write(card, "", GuideRules.Letters, new Vector2(0f, GuideRules.WordsAt), new Vector2(GuideRules.Card.x - 16f, 44f), TextAnchor.MiddleCenter, Paper.Ink);
        key = new KeyLine("Key", card, GuideRules.KeyAt, 13);
        canvas.gameObject.SetActive(false);
    }

    public void Show(CastleState state, bool isOpen, float delta)
    {
        shownFor = Mathf.MoveTowards(shownFor, isOpen ? 1f : 0f, delta / Appears);
        if (page.gameObject.activeSelf != shownFor > 0f) page.gameObject.SetActive(shownFor > 0f);
        if (shownFor <= 0f) return;
        card.anchoredPosition = new Vector2((1f - Mathf.SmoothStep(0f, 1f, shownFor)) * (GuideRules.Card.x + Beyond) - HudRules.Margin, -HudRules.Margin);
        words.text = Reading.May(Claim.Plan) ? CastleRules.IsServed(state) ? GuideRules.Served : GuideRules.Letter : "";
        key.Show(Prompts.Key(Do.Note));
        int now = HashCode.Combine(state.Room, state.Hour, state.Visited);
        if (plan != null && now == drawn) return;
        drawn = now;
        if (plan != null) UnityEngine.Object.Destroy(plan.gameObject);
        plan = new GameObject("Plan").AddComponent<RectTransform>();
        plan.SetParent(card, false);
        (plan.anchoredPosition, plan.localScale) = (GuideRules.PlanAt, Vector3.one * GuideRules.PlanSize);
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state));
    }

    // At once, for a pause or the end.
    public void Hide()
    {
        shownFor = 0f;
        if (page.gameObject.activeSelf) page.gameObject.SetActive(false);
    }

}
