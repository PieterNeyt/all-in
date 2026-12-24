using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tells the two what the castle wants from them, on each computer from the state both have: the paper of the host, when dinner is,
// one line about the door you look at, and one when something changed.
// After the hands and the eyes of this frame.
[DefaultExecutionOrder(30)]
public class Guide : MonoBehaviour
{
    const float FirstLook = 2.5f, FirstRead = 9f, Reach = 2.6f, SignAt = 66f, NewsAt = 270f, NewsLasts = 6f;

    GuidePaper paper;
    GameObject page;
    RectTransform corner;

    Text dinner, signWords, newsWords;
    Image sign, news;

    NetStage stage;
    Moving castle;
    readonly Queue<string> waiting = new Queue<string>();

    // What was shown last.
    int visited, hour, room;
    float untilPaper, open, newsLeft;
    bool isBegun, hasMoved;

    CastleState Now => castle.State;
    bool IsOpen => open > 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Guide").AddComponent<Guide>().gameObject);

    void Awake()
    {

        paper = new GuidePaper(transform);
        page = Paper.Screen("Guide", Hud.Order).gameObject;
        page.transform.SetParent(transform, false);

        // Below the watch, where the slots are in the scenes that have things to carry.
        corner = Paper.Block("Dinner", page.transform, Vector2.zero, new Vector2(HudRules.Wide, HudRules.Slot), Paper.Sheet).rectTransform;
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
        dinner = Paper.Write(corner, "", 14, Vector2.zero, new Vector2(HudRules.Wide - 12f, HudRules.Slot - 6f), TextAnchor.MiddleCenter, Paper.Ink);

        (sign, signWords) = Strip("Sign", SignAt, 17);
        (news, newsWords) = Strip("News", NewsAt, 19);
        page.SetActive(false);
    }

    (Image, Text) Strip(string name, float at, int size)
    {
        Image strip = Paper.Block(name, page.transform, new Vector2(0f, at), Vector2.zero, Paper.Sheet);
        strip.gameObject.SetActive(false);
        return (strip, Paper.Write(strip.transform, "", size, Vector2.zero, new Vector2(1000f, 30f), TextAnchor.MiddleCenter, Paper.Ink));
    }

    static void Write(Image strip, Text text, string words)
    {
        if (strip.gameObject.activeSelf != (words != "")) strip.gameObject.SetActive(words != "");
        if (words == "" || words == text.text) return;
        text.text = words;
        strip.rectTransform.sizeDelta = new Vector2(text.preferredWidth + 32f, text.fontSize + 15f);
    }

    void LateUpdate()
    {
        if (stage != NetStage.Now)
        {
            stage = NetStage.Now;
            (castle, isBegun, open) = (stage == null ? null : FindAnyObjectByType<Moving>(), false, 0f);
        }
        // A guest hears a moment later that the evening has begun.
        bool isShown = stage != null && castle != null && Now.IsBegun && !Now.IsOver && stage.Me.HasControl;
        if (page.activeSelf != isShown) page.SetActive(isShown);
        if (!isShown)
        {
            paper.Hide();
            return;
        }
        if (!isBegun) Meet();
        Follow();

        ShowPaper();
        ShowCorner();
        ShowNews();
        Write(sign, signWords, IsOpen ? "" : SignOfDoor());

    }

    // Everything as it is now, without news about how it came to be.
    void Meet()
    {
        (isBegun, hasMoved) = (true, Now.Hour > Ring.Evening);
        (visited, hour, room) = (Now.Visited, Now.Hour, Now.Room);
        (untilPaper, newsLeft) = (FirstLook, 0f);
        waiting.Clear();
    }

    void Follow()
    {

        if (Now.Hour != hour)
        {
            string news = GuideRules.Struck(Now.Hour, !hasMoved, Keys.Cap(Do.Note));
            if (news != "") waiting.Enqueue(news);
            (hour, hasMoved) = (Now.Hour, true);
        }
        if (Now.Room == room) return;
        if (Now.Room == Ring.Hall && (visited & 1 << Ring.Hall) == 0 && !CastleRules.IsServed(Now)) waiting.Enqueue(GuideRules.EnteredHall);
        (room, visited) = (Now.Room, Now.Visited);
    }


    // By itself once, when the eyes are open; after that only on the key.
    void ShowPaper()
    {
        bool wasOpen = IsOpen;
        open -= Time.deltaTime;
        if (untilPaper > 0f && (untilPaper -= Time.deltaTime) <= 0f) open = FirstRead;
        if (Keys.Down(Do.Note)) (open, untilPaper) = (wasOpen ? 0f : float.PositiveInfinity, 0f);
        Transform eye = stage.Me.Eye;
        if (IsOpen && !wasOpen) Mixer.Here.Play("Rug lifted", eye.position - eye.forward * 0.4f, 0.45f).pitch = 1.9f;
        paper.Show(Now, IsOpen, Time.deltaTime);
    }

    void ShowCorner()
    {
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));
        dinner.text = $"dinner at 12\n{Keys.Cap(Do.Note)}  plan";
        dinner.color = Now.Hour >= Ring.Midnight - 1 ? Paper.Red : Paper.Ink;

    }

    // One after the other, and never over the paper.
    void ShowNews()
    {
        if (!IsOpen) newsLeft -= Time.deltaTime;
        if (!IsOpen && newsLeft <= 0f && waiting.Count > 0)
        {
            Write(news, newsWords, waiting.Dequeue());
            newsLeft = NewsLasts;
        }
        news.gameObject.SetActive(!IsOpen && newsLeft > 0f);
    }

    string SignOfDoor()
    {
        Transform eye = stage.Me.Eye;
        if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return "";
        var door = hit.collider.GetComponentInParent<Door>();
        int which = door == null ? -1 : Array.FindIndex(castle.Doors, d => d.Door == door);
        return which < 0 ? "" : GuideRules.SignOf(Now, castle.Doors[which].Room, castle.Doors[which].Port, AreApart());
    }

    // On different sides of the door that is open.
    bool AreApart()
    {
        if (Now.Port < 0) return false;
        Transform port = castle.PortOf(Now.Room, Now.Port);
        bool isBeyond(Player body) => port.InverseTransformPoint(body.transform.position).z > 0f;
        return isBeyond(stage.Me) != isBeyond(stage.Other);
    }

}
