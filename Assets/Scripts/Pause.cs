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
            if (Press.Pause && !ShopPage.IsOpen && !LogPage.IsOpen && !Passage.IsShut && !GreatDoor.IsEnd) Open();
            return;
        }
        // With two the story goes on, and can give the keyboard back behind the paper.
        Hold();
        // It still falls and is still pulled by the chain. Only the dead have no body.
        if (held != null && Session.IsTogether && !IsHeldByStory && !Passage.IsShut && !(Spectate.Now != null && Spectate.Now.IsOn)) held.Move(Vector2.zero, false, held.Crouched > 0.5f, Time.deltaTime);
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

    static bool IsHeldByStory => Hunter.Now != null && (Hunter.Now.HoldsMe || Bride.Now.HoldsMe);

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
        NetPlayer[] friends = NetPlayer.Everybody.Where(p => !p.IsLocalPlayer).ToArray();
        float parts = Shop.Now != null ? 74f : 0f, more = parts + (friends.Length == 0 ? 0f : friends.Length * VoiceSlider.High + 40f), low = more / 2f, up = low - parts;
        RectTransform card = Paper.Card(page.transform, new Vector2(friends.Length == 0 ? 420f : 520f, 420f + more), "DO NOT DISTURB");
        if (Shop.Now != null) PartsTally.Add(card, new Vector2(0f, 98f + low), 58f, 22);
        Paper.Button(card, "CONTINUE", new Vector2(0f, 80f + up), Line, Continue).Select();
        Paper.Button(card, "HOW TO PLAY", new Vector2(0f, 20f + up), Line, () => Cover(HowPage.Open));
        Paper.Button(card, "SETTINGS", new Vector2(0f, -40f + up), Line, () => Cover(SettingsPage.Open));
        if (friends.Length > 0) Paper.Write(card, "How loud you hear them. Only for you.", 17, new Vector2(0f, -84f + up), new Vector2(460f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
        for (int i = 0; i < friends.Length; i++) VoiceSlider.Add(card, new Vector2(0f, -116f - i * VoiceSlider.High + up), 460f, friends[i]);
        Paper.Button(card, "MAIN MENU", new Vector2(0f, -100f - low), Line, Session.Home);
        Paper.Write(card, Session.IsTogether ? "He does not pause." : "For now, even he stands still.", 17, new Vector2(0f, -168f - low), new Vector2(380f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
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
        PlayerPrefs.Save();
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
