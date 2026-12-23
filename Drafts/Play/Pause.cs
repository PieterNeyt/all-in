using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Escape in the game. Holds the keyboard of whoever plays here, stops the time and gives the mouse free.
public class Pause : MonoBehaviour
{
    static readonly Vector2 Line = new Vector2(320f, 50f);

    Player held;
    Canvas page;
    SettingsPage settings;

    void Start() => Stop(false);

    void Update()
    {
        if (page == null)
        {
            if (Press.Pause) Open();
        }
        else if (Press.Back)
        {
            if (settings != null) settings.Close();
            else Continue();
        }
    }

    void Open()
    {
        // Nobody during the first moments in the dark.
        held = FindObjectsByType<Player>().FirstOrDefault(p => p.HasControl);
        if (held != null) held.HasControl = false;
        Stop(true);
        Show();
    }

    void Show()
    {
        settings = null;
        page = Paper.Screen("Pause", 10);
        Paper.Block("Dark", page.transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(0.02f, 0.01f, 0.02f, 0.62f));
        RectTransform card = Paper.Card(page.transform, new Vector2(420f, 360f), "DO NOT DISTURB");
        Paper.Button(card, "CONTINUE", new Vector2(0f, 50f), Line, Continue).Select();
        Paper.Button(card, "SETTINGS", new Vector2(0f, -10f), Line, () =>
        {
            page.gameObject.SetActive(false);
            settings = SettingsPage.Open(() =>
            {
                Destroy(page.gameObject);
                Show();
            });
        });
        Paper.Button(card, "MAIN MENU", new Vector2(0f, -70f), Line, () => SceneManager.LoadScene("Menu"));
        Paper.Write(card, "Dinner is at midnight. It will wait.", 17, new Vector2(0f, -138f), new Vector2(380f, 30f), TextAnchor.MiddleCenter, Paper.Faded);
    }

    void Continue()
    {
        Destroy(page.gameObject);
        page = null;
        Stop(false);
        if (held != null) held.HasControl = true;
    }

    static void Stop(bool isStopped)
    {
        Time.timeScale = isStopped ? 0f : 1f;
        AudioListener.pause = isStopped;
        Cursor.lockState = isStopped ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = isStopped;
    }

    void OnDestroy()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }
}
