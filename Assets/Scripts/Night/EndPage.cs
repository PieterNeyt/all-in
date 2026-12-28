using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Over the morning (WalkOut): a sheet that says who got out and what it cost, the last picture of the game. And after LordDinner, on black: what now.
public class EndPage : MonoBehaviour
{
    // Dim: how much darker the picture behind the sheet gets.
    const float Fades = 2.2f, Waits = 1.2f, Row = 42f, Dim = 0.35f;
    static readonly Vector2 Size = new Vector2(680f, 500f), LostSize = new Vector2(680f, 320f), Line = new Vector2(240f, 50f);

    Action write;
    Image black;
    PaperButton first;
    float since;
    bool isWritten;

    public static EndPage Open(GreatDoorState state)
    {
        EndPage page = Make(90, Color.clear);
        page.write = () => page.Write(state);
        return page;
    }

    // Under the pause, which is the way to the menu.
    public static EndPage OpenLost()
    {
        EndPage page = Make(9, Color.black);
        (page.write, page.since) = (page.WriteLost, Fades);
        return page;
    }

    static EndPage Make(int order, Color color)
    {
        EndPage page = Paper.Screen("The end", order).gameObject.AddComponent<EndPage>();
        page.black = Paper.Block("Black", page.transform, Vector2.zero, new Vector2(4000f, 2000f), color);
        // Nothing behind it can be clicked.
        page.black.raycastTarget = true;
        return page;
    }

    void Update()
    {
        // The pause and the scare each give the keyboard back when they are done.
        Crew.Now.Mine.HasControl = false;
        since += Time.deltaTime;
        if (black.color.a < 1f) black.color = new Color(0f, 0f, 0f, Dim * Mathf.Clamp01(since / Fades));
        else Mixer.Here.Hold(1f);
        if (since < Fades + Waits) return;
        if (!isWritten)
        {
            isWritten = true;
            write();
            Mixer.Here.Play("Paper rustles", Crew.Now.View.transform.position, 0.7f);
        }
        // The pause takes it along when it closes.
        if (first != null && EventSystem.current.currentSelectedGameObject == null) first.Select();
        if (!Passage.IsShut) (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
    }

    void Write(GreatDoorState state)
    {
        List<int> all = Enumerable.Range(0, Crew.Most).Where(i => NightRules.Has(state.There, i)).ToList();
        string title = state.Out != state.There ? "NOT EVERYBODY GOT OUT" : all.Count > 1 ? "YOU ALL GOT OUT" : "YOU GOT OUT";
        RectTransform card = Paper.Card(transform, Size, title);
        for (int i = 0; i < all.Count; i++)
        {
            float high = 118f - i * Row;
            bool isOut = NightRules.Has(state.Out, all[i]);
            Text name = Paper.Write(card, NetPlayer.NameOf(all[i]), 22, new Vector2(-190f, high), new Vector2(210f, 30f), TextAnchor.MiddleLeft, Paper.Ink);
            (name.resizeTextForBestFit, name.resizeTextMinSize, name.resizeTextMaxSize) = (true, 10, 22);
            Say(card, isOut ? "got out" : Night.Now.IsDead(all[i]) ? "dead" : "left behind", 45f, high, TextAnchor.MiddleLeft, isOut ? Paper.Ink : Paper.Red);
            Say(card, Times(state.Caught[all[i]]), 180f, high, TextAnchor.MiddleRight, Paper.Faded);
        }
        Paper.Write(card, $"{Count(Night.Now.State.Number, "night")}, {Count(state.Coins, "coin")} from Gerald", 24, new Vector2(0f, -62f), new Vector2(600f, 40f), TextAnchor.MiddleCenter, Paper.Ink);
        if (Session.Decides)
        {
            Paper.Button(card, "AGAIN", new Vector2(-130f, -140f), Line, GreatDoor.Now.Again).Select();
            Paper.Button(card, "MAIN MENU", new Vector2(130f, -140f), Line, GreatDoor.Now.Home);
        }
        else
        {
            Paper.Button(card, "MAIN MENU", new Vector2(0f, -140f), Line, GreatDoor.Now.Home).Select();
            Paper.Write(card, "Or wait: your host can begin again.", 17, new Vector2(0f, -190f), new Vector2(600f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
        }
    }

    void WriteLost()
    {
        RectTransform card = Paper.Card(transform, LostSize, Crew.Now.Playing.Count > 1 ? "NOBODY GOT OUT" : "YOU DID NOT GET OUT");
        if (!Session.Decides)
        {
            Paper.Write(card, "The host decides.", 24, Vector2.zero, new Vector2(600f, 40f), TextAnchor.MiddleCenter, Paper.Ink);
            return;
        }
        Text words = Paper.Write(card, "You begin again beside the bomb, with your coins and your things as they were when he came after you.", 20, new Vector2(0f, 22f), new Vector2(560f, 64f), TextAnchor.MiddleCenter, Paper.Ink);
        first = Paper.Button(card, "TRY AGAIN", new Vector2(-130f, -70f), Line, LastDay.Now.Again);
        first.Select();
        PaperButton other = Paper.Button(card, "NEW GAME", new Vector2(130f, -70f), Line, null);
        other.Used = () =>
        {
            (words.text, words.color, other.GetComponentInChildren<Text>().text) = ("Your castle is gone for good. Sure?", Paper.Red, "YES, NEW GAME");
            other.Used = () =>
            {
                NightSave.Drop();
                GreatDoor.Now.Again();
            };
        };
    }

    static void Say(Transform card, string words, float across, float high, TextAnchor side, Color color) => Paper.Write(card, words, 22, new Vector2(across, high), new Vector2(230f, Row), side, color);
    static string Count(int number, string what) => number == 1 ? $"1 {what}" : $"{number} {what}s";
    static string Times(int caught) => caught == 0 ? "never caught" : caught == 1 ? "caught once" : caught == 2 ? "caught twice" : $"caught {caught} times";
}
