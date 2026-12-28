using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The front door stands open and he looks out, and then a sheet says who got out and what it cost. The last picture of the game.
public class EndPage : MonoBehaviour
{
    // Dim: how much darker the picture behind the sheet gets.
    const float Fades = 2.2f, Waits = 1.2f, Row = 38f, Dim = 0.35f;
    static readonly Vector2 Size = new Vector2(680f, 500f), Line = new Vector2(240f, 50f);

    GreatDoorState state;
    Image black;
    float since;
    bool isWritten;

    public static EndPage Open(GreatDoorState state)
    {
        EndPage page = Paper.Screen("The end", 90).gameObject.AddComponent<EndPage>();
        page.state = state;
        page.black = Paper.Block("Black", page.transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
        // Nothing behind it can be clicked.
        page.black.raycastTarget = true;
        NightEyes.Now.WatchTheDoor();
        return page;
    }

    void Update()
    {
        // The pause and the scare each give the keyboard back when they are done.
        Crew.Now.Mine.HasControl = false;
        since += Time.deltaTime;
        black.color = new Color(0f, 0f, 0f, Dim * Mathf.Clamp01(since / Fades));
        if (since < Fades + Waits) return;
        if (!isWritten) Write();
        if (!Passage.IsShut) (Cursor.lockState, Cursor.visible) = (CursorLockMode.None, true);
    }

    void Write()
    {
        isWritten = true;
        List<int> all = Enumerable.Range(0, Crew.Most).Where(i => NightRules.Has(state.There, i)).ToList();
        string title = state.Out != state.There ? "NOT EVERYBODY GOT OUT" : all.Count > 1 ? "YOU ALL GOT OUT" : "YOU GOT OUT";
        RectTransform card = Paper.Card(transform, Size, title);
        for (int i = 0; i < all.Count; i++)
        {
            float high = 118f - i * Row;
            bool isOut = NightRules.Has(state.Out, all[i]);
            Say(card, NetPlayer.NameOf(all[i]), -185f, high, TextAnchor.MiddleLeft, Paper.Ink);
            Say(card, isOut ? "got out" : "left behind", 25f, high, TextAnchor.MiddleLeft, isOut ? Paper.Ink : Paper.Red);
            Say(card, Times(state.Caught[all[i]]), 195f, high, TextAnchor.MiddleRight, Paper.Faded);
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
        Mixer.Here.Play("Paper rustles", Crew.Now.View.transform.position, 0.7f);
    }

    static void Say(Transform card, string words, float across, float high, TextAnchor side, Color color) => Paper.Write(card, words, 22, new Vector2(across, high), new Vector2(230f, Row), side, color);
    static string Count(int number, string what) => number == 1 ? $"1 {what}" : $"{number} {what}s";
    static string Times(int caught) => caught == 0 ? "never caught" : caught == 1 ? "caught once" : caught == 2 ? "caught twice" : $"caught {caught} times";
}
