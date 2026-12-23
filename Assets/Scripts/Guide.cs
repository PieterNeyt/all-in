using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Tells the two what the castle wants from them, on each computer from the state both have: the paper of the host, the candles in the corner,
// ribbons on finished doors, one line about the door you look at, and one when something changed or when nothing did.
// After the hands and the eyes of this frame.
[DefaultExecutionOrder(30)]
public class Guide : MonoBehaviour
{
    const float FirstLook = 2.5f, FirstRead = 25f, Reach = 2.6f, SignAt = 66f, NewsAt = 270f, NewsLasts = 6f;
    static float RemindAfter = 120f;

    GuidePaper paper;
    GameObject page;
    RectTransform corner;
    Sketch candles;
    Text dinner, signWords, newsWords;
    Image sign, news;

    NetStage stage;
    Moving castle;
    readonly Queue<string> waiting = new Queue<string>();
    GameObject[] ribbons;
    // What was shown last.
    int games, solved, visited, hour, room, hung, burning, happened;
    float untilPaper, open, newsLeft, idle;
    bool isBegun, hasMoved;

    CastleState Now => castle.State;
    bool IsOpen => open > 0f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Guide").AddComponent<Guide>().gameObject);

    void Awake()
    {
        Tune.Slider("Castle/Reminder when nothing happens after (s)", () => RemindAfter, v => RemindAfter = v, 5f, 600f);
        paper = new GuidePaper(transform);
        page = Paper.Screen("Guide", Hud.Order).gameObject;
        page.transform.SetParent(transform, false);

        // Below the watch, where the slots are in the scenes that have things to carry.
        corner = Paper.Block("Candles", page.transform, Vector2.zero, new Vector2(HudRules.Wide, HudRules.Slot), Paper.Sheet).rectTransform;
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, 0f);
        dinner = Paper.Write(corner, "", 14, new Vector2(38f, 0f), new Vector2(84f, HudRules.Slot - 6f), TextAnchor.MiddleCenter, Paper.Ink);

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
        Remind();
        ShowPaper();
        ShowCorner();
        ShowNews();
        Write(sign, signWords, IsOpen ? "" : SignOfDoor());
        HangRibbons();
    }

    // Everything as it is now, without news about how it came to be.
    void Meet()
    {
        (isBegun, hasMoved, games) = (true, Now.Hour > Ring.Evening, 0);
        for (int i = 1; i < castle.Rooms.Length; i++)
            if (castle.Rooms[i] != null && castle.Rooms[i].GetComponentInChildren<IRoomPuzzle>(true) != null) games |= 1 << i;
        (solved, visited, hour, room) = (Now.Solved, Now.Visited, Now.Hour, Now.Room);
        ribbons = Array.ConvertAll(castle.Doors, d => DoorRibbon.Hang(d.Door));
        (hung, burning, untilPaper, newsLeft, idle) = (-1, -1, FirstLook, 0f, 0f);
        waiting.Clear();
    }

    void Follow()
    {
        if (Now.Solved != solved)
        {
            bool wasSet = CastleRules.Count(solved) >= Now.Needed;
            for (int i = 1; i < castle.Rooms.Length; i++) if ((Now.Solved & ~solved & 1 << i) != 0) waiting.Enqueue(GuideRules.Solved(Now, i, wasSet));
            solved = Now.Solved;
        }
        if (Now.Hour != hour)
        {
            waiting.Enqueue(GuideRules.Struck(Now.Hour, !hasMoved, Keys.Cap(Do.Note)));
            (hour, hasMoved) = (Now.Hour, true);
        }
        if (Now.Room == room) return;
        if ((visited & 1 << Now.Room) == 0 && Now.Room != Ring.Dining) waiting.Enqueue(GuideRules.Entered(games, Now.Room));
        (room, visited) = (Now.Room, Now.Visited);
    }

    // A step in the game of the room is something that happens too: then its hint is another one.
    void Remind()
    {
        var game = castle.Here.GetComponentInChildren<IHinted>();
        int seen = HashCode.Combine(Now.Room, Now.Port, Now.Solved, Now.Rugs, game == null ? "" : game.HintNow, IsOpen);
        idle = seen != happened || castle.IsAtTable ? 0f : idle + Time.deltaTime;
        happened = seen;
        if (idle < RemindAfter) return;
        idle = 0f;
        waiting.Enqueue(GuideRules.Reminder(Now, games, Keys.Cap(Do.Focus), Keys.Cap(Do.Note)));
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
        paper.Show(Now, games, IsOpen, Time.deltaTime);
    }

    void ShowCorner()
    {
        corner.anchoredPosition = new Vector2(-HudRules.Margin, HudRules.Lift(Screen.width / (float)Screen.height, Settings.SubtitleFont));
        dinner.text = $"dinner at 12\n{Keys.Cap(Do.Note)}  plan";
        dinner.color = Now.Hour >= Ring.Midnight - 1 ? Paper.Red : Paper.Ink;
        int lit = CastleRules.Lit(Now);
        if (lit == burning) return;
        burning = lit;
        if (candles != null) Destroy(candles.gameObject);
        candles = Sketch.Add(corner, new Vector2(-44f, -1f), GuideInk.Candles(lit, Now.Needed));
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
        return which < 0 ? "" : GuideRules.SignOf(Now, games, castle.Doors[which].Room, castle.Doors[which].Port, AreApart());
    }

    // On different sides of the door that is open.
    bool AreApart()
    {
        if (Now.Port < 0) return false;
        Transform port = castle.PortOf(Now.Room, Now.Port);
        bool isBeyond(Player body) => port.InverseTransformPoint(body.transform.position).z > 0f;
        return isBeyond(stage.Me) != isBeyond(stage.Other);
    }

    void HangRibbons()
    {
        int wanted = HashCode.Combine(Now.Solved, Now.Hour);
        if (wanted == hung) return;
        hung = wanted;
        for (int i = 0; i < ribbons.Length; i++) ribbons[i].SetActive(GuideRules.HasRibbon(Now, castle.Doors[i].Room, castle.Doors[i].Port));
    }
}
