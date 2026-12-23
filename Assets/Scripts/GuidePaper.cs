using System;
using UnityEngine;
using UnityEngine.UI;

// The paper of the host: what he expects, and a plan that moves along with the castle.
public class GuidePaper
{
    const float Wide = 860f, High = 500f, Up = 52f, Below = 720f, Near = 1.22f, Appears = 0.35f, FootAt = -211f;
    static readonly Vector2 PlanAt = new Vector2(212f, -22f);

    readonly CanvasGroup page;
    readonly RectTransform sheet, card;
    readonly Text letter, foot;
    RectTransform plan;
    float shownFor;
    int drawn;

    public GuidePaper(Transform parent)
    {
        Canvas canvas = Paper.Screen("Paper of the host", Hud.Order + 1);
        canvas.transform.SetParent(parent, false);
        page = canvas.gameObject.AddComponent<CanvasGroup>();
        (page.interactable, page.blocksRaycasts) = (false, false);
        Paper.Block("Dark", canvas.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(0.02f, 0.01f, 0.02f, 0.6f));
        sheet = new GameObject("Sheet").AddComponent<RectTransform>();
        sheet.SetParent(canvas.transform, false);
        sheet.localScale = Vector3.one * Near;
        card = Paper.Card(sheet, new Vector2(Wide, High), "DINNER IS AT TWELVE");
        letter = Paper.Write(card, "", 20, new Vector2(-208f, -22f), new Vector2(370f, 330f), TextAnchor.UpperLeft, Paper.Ink);
        (letter.resizeTextForBestFit, letter.resizeTextMinSize, letter.resizeTextMaxSize) = (true, 14, 20);
        foot = Paper.Write(card, "", 17, new Vector2(-208f, FootAt), new Vector2(370f, 24f), TextAnchor.MiddleLeft, Paper.Red);
        Paper.Write(card, "flame: done     no flame: not yet     ?: not seen     red ring: you", 14, new Vector2(PlanAt.x, FootAt), new Vector2(420f, 24f), TextAnchor.MiddleCenter, Paper.Faded);
        canvas.gameObject.SetActive(false);
    }

    public void Show(CastleState state, int games, bool isOpen, float delta)
    {
        shownFor = Mathf.MoveTowards(shownFor, isOpen ? 1f : 0f, delta / Appears);
        if (page.gameObject.activeSelf != shownFor > 0f) page.gameObject.SetActive(shownFor > 0f);
        if (shownFor <= 0f) return;
        sheet.anchoredPosition = new Vector2(0f, Up - (1f - Mathf.SmoothStep(0f, 1f, shownFor)) * Below);
        page.alpha = Mathf.Clamp01(shownFor * 4f);
        letter.text = GuideRules.Letter(state.Needed);
        foot.text = $"{Keys.Cap(Do.Note)}  put away";
        int now = HashCode.Combine(state.Room, state.Hour, state.Solved, state.Visited, games);
        if (plan != null && now == drawn) return;
        drawn = now;
        Draw(state, games);
    }

    // At once, for a pause or the end.
    public void Hide()
    {
        shownFor = 0f;
        if (page.gameObject.activeSelf) page.gameObject.SetActive(false);
    }

    void Draw(CastleState state, int games)
    {
        if (plan != null) UnityEngine.Object.Destroy(plan.gameObject);
        plan = new GameObject("Plan").AddComponent<RectTransform>();
        plan.SetParent(card, false);
        plan.anchoredPosition = PlanAt;
        Sketch.Add(plan, Vector2.zero, GuideInk.Plan(state, games));
        for (int room = 1; room <= Ring.Rooms; room++)
        {
            RoomLook look = GuideRules.LookOf(state, games, room);
            Vector2 at = GuideInk.PlaceOf(room, state.Hour);
            // On the outside, where no way runs.
            at += (at.y > 20f ? Vector2.up : Vector2.down) * (GuideInk.Spot + 13f);
            // Beside the first room of the ring.
            if (look == RoomLook.Dining) at.x -= 10f;
            Paper.Write(plan, GuideRules.OnPlan(room, look), 13, at, new Vector2(90f, 18f), TextAnchor.MiddleCenter, look == RoomLook.Dining ? Paper.Red : Paper.Ink);
        }
    }
}
