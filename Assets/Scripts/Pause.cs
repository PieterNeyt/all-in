using System;
using System.Linq;
using UnityEngine;

// Escape in the game. Holds the keyboard of whoever plays here, stops the time and gives the mouse free.
public class Pause : MonoBehaviour
{
    static readonly Vector2 Line = new Vector2(320f, 50f);

    Player held;
    Canvas page;
    Sheet sheet;

    void Start() => Stop(false);

    void Update()
    {
        if (page == null)
        {
            if (held != null && !IsHeldByStory && !Passage.IsShut)
            {
                held.HasControl = true;
                held = null;
            }
            if (Press.Pause && !Passage.IsShut && !GreatDoor.IsEnd) Open();
            return;
        }
        // With two the story goes on, and can give the keyboard back behind the paper.
        Hold();
        // It still falls and is still pulled by the chain.
        if (held != null && Session.IsTogether && !IsHeldByStory && !Passage.IsShut) held.Move(Vector2.zero, false, held.Crouched > 0.5f, Time.deltaTime);
        if (Press.Back)
        {
            if (sheet != null) sheet.Back();
            else Continue();
        }
    }

    void Open()
    {
        // Nobody during the first moments in the dark.
        Hold();
        Stop(true);
        Show();
    }

    static bool IsHeldByStory => NetStage.Now != null && NetStage.Now.Story != null && NetStage.Now.Story.State.IsHeld || Hunter.Now != null && Hunter.Now.HoldsMe;

    void Hold()
    {
        Player free = FindObjectsByType<Player>().FirstOrDefault(p => p.HasControl);
        if (free == null) return;
        held = free;
        held.HasControl = false;
    }

    void Show()
    {
        sheet = null;
        page = Paper.Screen("Pause", 10);
        Paper.Block("Dark", page.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(0.02f, 0.01f, 0.02f, 0.62f));
        RectTransform card = Paper.Card(page.transform, new Vector2(420f, 420f), "DO NOT DISTURB");
        Paper.Button(card, "CONTINUE", new Vector2(0f, 80f), Line, Continue).Select();
        Paper.Button(card, "HOW TO PLAY", new Vector2(0f, 20f), Line, () => Cover(HowPage.Open));
        Paper.Button(card, "SETTINGS", new Vector2(0f, -40f), Line, () => Cover(SettingsPage.Open));
        Paper.Button(card, "MAIN MENU", new Vector2(0f, -100f), Line, Session.Home);
        Paper.Write(card, Session.IsTogether ? "He does not pause." : "For now, even he stands still.", 17, new Vector2(0f, -168f), new Vector2(380f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    void Cover(Func<Action, Sheet> open)
    {
        page.gameObject.SetActive(false);
        sheet = open(() =>
        {
            Destroy(page.gameObject);
            Show();
        });
    }

    void Continue()
    {
        Destroy(page.gameObject);
        page = null;
        Stop(false);
    }

    static void Stop(bool isStopped)
    {
        // With two, the castle goes on without you.
        bool isFrozen = isStopped && !Session.IsTogether;
        Time.timeScale = isFrozen ? 0f : 1f;
        AudioListener.pause = isFrozen;
        Cursor.lockState = isStopped ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isStopped;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
