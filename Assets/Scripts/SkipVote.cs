using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class SkipState
{
    // Goes up with every scene that begins, so that the end of the last one never skips the next.
    public int Round, Scene = -1;
    // A bit for every body that wants to go on.
    public int Pressed;
    public bool IsSkipped;
}

[Serializable]
public struct SkipAsk
{
    public int Scene;
}

// A scene is only skipped when everybody who plays pressed the key. Bottom right one sees who did.
// Every computer calls Begin when its scene begins and End when it is over, whatever ended it. Needs nothing in the scene.
public class SkipVote : Post<SkipState, SkipAsk>
{
    // The scenes. Another scene takes a number that is not here yet.
    public const int Drive = 1, FirstLook = 2, Midnight = 3, Spit = 43;

    const float AskAgain = 0.5f, Comes = 0.35f;
    // Over the bars of the films, under the pause. From the corner, on the canvas.
    const int Order = 46;
    const float Aside = 24f, Up = 26f, Row = 24f, Wide = 250f;
    static readonly Color Done = new Color(0.93f, 0.89f, 0.8f), Waits = new Color(0.93f, 0.89f, 0.8f, 0.42f);

    static SkipVote now;
    public static SkipVote Now => now != null ? now : now = new GameObject("Skip together").AddComponent<SkipVote>();

    int scene = -1, over;
    bool wants;
    float untilAsk;
    CanvasGroup page;
    KeyLine key;
    readonly Text[] names = new Text[Crew.Most];
    readonly Image[] dots = new Image[Crew.Most];

    protected override string Line => "skip";

    bool IsOn => scene >= 0;
    // One of the scenes that everybody sees at the same time is on here.
    public static bool IsWatching => now != null && now.IsOn;
    bool IsMine => State.Scene == scene && State.Round != over;
    public bool IsSkipped => IsOn && IsMine && State.IsSkipped;

    public void Begin(int scene)
    {
        if (IsOn) End();
        (this.scene, wants, untilAsk) = (scene, false, 0f);
        MakePage();
        if (Decides) Open(scene);
    }

    // Only where it is decided, also for a scene that is not seen here.
    public void Open(int scene)
    {
        State = new SkipState { Round = State.Round + 1, Scene = scene };
        Changed();
    }

    public bool HasAgreed(int scene) => State.Scene == scene && State.IsSkipped;

    public void End()
    {
        if (!IsOn) return;
        if (IsMine) over = State.Round;
        scene = -1;
        Destroy(page.gameObject);
    }

    // Everybody who has a body, also the dead: they watch too. Out of the woods only whoever was inside.
    IEnumerable<int> Playing => Crew.Now != null ? Crew.Now.Playing.Where(body => State.Scene != Spit || Woods.Holds(body)) : Session.IsTogether ? NetPlayer.Everybody.Select(p => (int)p.Who) : new[] { Me };

    protected override void Judge(SkipAsk ask, int body)
    {
        if (ask.Scene != State.Scene) return;
        State.Pressed |= 1 << body;
        Count();
        Changed();
    }

    void Count()
    {
        int all = Playing.Aggregate(0, (bits, body) => bits | 1 << body);
        if (State.IsSkipped || all == 0 || (all & ~State.Pressed) != 0) return;
        State.IsSkipped = true;
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        // Whoever leaves is not waited for.
        if (Decides) Count();
        if (!IsOn) return;
        wants |= Press.Skip && !Passage.IsShut && Time.timeScale > 0f;
        untilAsk -= Time.unscaledDeltaTime;
        // Again until it is heard: the scene of the host may begin a moment later.
        if (wants && untilAsk <= 0f && !(IsMine && NightRules.Has(State.Pressed, Me)))
        {
            untilAsk = AskAgain;
            Ask(new SkipAsk { Scene = scene });
        }
        Show();
    }

    bool HasPressed(int body) => body == Me && wants || IsMine && NightRules.Has(State.Pressed, body);

    // ---- What one sees of it

    void MakePage()
    {
        page = Paper.Screen("Skip", Order).gameObject.AddComponent<CanvasGroup>();
        page.transform.SetParent(transform, false);
        (page.alpha, page.blocksRaycasts) = (0f, false);
        RectTransform corner = new GameObject("Corner", typeof(RectTransform)).GetComponent<RectTransform>();
        corner.SetParent(page.transform, false);
        (corner.anchorMin, corner.anchorMax, corner.anchoredPosition) = (Vector2.right, Vector2.right, new Vector2(-Aside, Up));
        key = new KeyLine("Key", corner, Vector2.zero, 16, 1f);
        for (int i = 0; i < Crew.Most; i++)
        {
            names[i] = Paper.Write(corner, "", 17, Vector2.zero, new Vector2(Wide, Row), TextAnchor.MiddleRight, Waits);
            names[i].rectTransform.pivot = new Vector2(1f, 0.5f);
            names[i].gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.85f);
            dots[i] = Paper.Block("Dot", corner, Vector2.zero, new Vector2(7f, 7f), Done);
        }
    }

    void Show()
    {
        page.alpha = Mathf.MoveTowards(page.alpha, 1f, Time.unscaledDeltaTime / Comes);
        int[] all = Playing.OrderBy(body => body).ToArray();
        bool isAlone = all.Length < 2;
        key.Show(HasPressed(Me) && !isAlone ? "Waiting for the others" : $"{Prompts.SkipKey} {(isAlone ? "Skip" : "Skip together")}");
        for (int i = 0; i < Crew.Most; i++)
        {
            bool isShown = !isAlone && i < all.Length;
            names[i].enabled = isShown;
            dots[i].enabled = isShown && HasPressed(all[i]);
            if (!isShown) continue;
            float high = 30f + (all.Length - 1 - i) * Row;
            names[i].text = NetPlayer.NameOf(all[i]);
            names[i].color = HasPressed(all[i]) ? Done : Waits;
            names[i].rectTransform.anchoredPosition = new Vector2(-16f, high);
            dots[i].rectTransform.anchoredPosition = new Vector2(-3.5f, high);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (now == this) now = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => now = null;
}
