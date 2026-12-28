using UnityEngine;

// What stands with the people before the front door: their names above the heads with a tick when they are ready, the arrows beside your own body, and the way to invite somebody at an empty place.
public class LobbyNames : MonoBehaviour
{
    // Up: room for the title above the head. The others in metres, from the feet.
    const float Up = 16f, Aside = 0.62f, Hands = 1f, Empty = 1.05f, Waits = 0.6f;
    const int Size = 26;

    LobbyStage stage;
    Camera eye;
    RectTransform page;
    LobbyButton[] arrows, invites;
    readonly NameInk[] names = new NameInk[Crew.Most];
    readonly Sign[] ticks = new Sign[Crew.Most];

    public static void Add(Transform canvas, LobbyStage stage, LobbyButton[] arrows, LobbyButton[] invites)
    {
        var made = new GameObject("Names", typeof(RectTransform)).AddComponent<LobbyNames>();
        made.transform.SetParent(canvas, false);
        (made.stage, made.eye, made.page, made.arrows, made.invites) = (stage, Camera.main, (RectTransform)canvas, arrows, invites);
        for (int i = 0; i < Crew.Most; i++)
        {
            made.names[i] = NameInk.Write(made.transform, Size, Vector2.zero, new Vector2(260f, 38f), TextAnchor.MiddleCenter);
            made.ticks[i] = Sign.Add(made.names[i].transform, SignKind.Tick, Vector2.zero, 24f, Bare.Ready);
        }
        made.LateUpdate();
    }

    void LateUpdate()
    {
        int free = 0;
        for (int i = 0; i < names.Length; i++)
        {
            NetPlayer who = stage.At(i, out Vector3 at);
            names[i].gameObject.SetActive(who != null);
            if (who == null)
            {
                if (free < invites.Length) Put(invites[free++].transform, stage.Places[i].position + Vector3.up * Empty);
                continue;
            }
            names[i].Show(who.Called, who.Look);
            names[i].transform.localPosition = On(at) + Vector2.up * Up;
            float seen = who.IsReady ? 1f : Waits;
            names[i].Words.canvasRenderer.SetAlpha(seen);
            names[i].Title.canvasRenderer.SetAlpha(seen);
            ticks[i].enabled = who.IsReady;
            ticks[i].rectTransform.anchoredPosition = new Vector2(Bare.Wide(names[i]) / 2f + 20f, 0f);
        }
        Transform own = stage.Places[0];
        for (int i = 0; i < 2; i++) Put(arrows[i].transform, own.position + new Vector3((i == 0 ? -1f : 1f) * Aside, Hands, 0f));
    }

    void Put(Transform thing, Vector3 at) => thing.localPosition = On(at);

    Vector2 On(Vector3 at)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page, eye.WorldToScreenPoint(at), null, out Vector2 place);
        return place;
    }
}
