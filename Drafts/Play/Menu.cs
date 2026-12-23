using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The first thing you see: the signpost at the gate of the castle. The crow sits at what you choose, PLAY opens the gate.
public class Menu : MonoBehaviour
{
    public const string Title = "ALL IN";

    const float Between = 0.4f, TurnTime = 0.16f, GateAjar = 13f, GateOpen = 84f;

    public Camera Eye;
    public MenuPlank[] Planks;
    // The middle of the highest board.
    public Vector3 Highest;
    public MenuCrow Crow;
    // The light on the board you choose.
    public Transform Shine;
    public MenuWindows Windows;
    // Left, right.
    public Transform[] Gates;
    // Where the eye goes when you play, and what it looks at.
    public Vector3[] Way;
    public Vector3 Door;
    public AudioSource Air, Gate;
    public Image Black;

    readonly List<MenuPlank> shown = new List<MenuPlank>();
    SettingsPage settings;
    Vector3 home;
    Quaternion ahead;
    int page, chosen, closedAt;
    float open = 1f, black = 1f;
    bool isBusy;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        (home, ahead) = (Eye.transform.position, Eye.transform.rotation);
        Black.enabled = true;
        Turn(GateAjar);
        Fill(0);
        StartCoroutine(Fade(0f, 2.2f));
    }

    // The boards of a page, from the top down.
    void Fill(int next)
    {
        page = next;
        shown.Clear();
        shown.AddRange(Planks.Where(p => p.Page == next && p.IsShown));
        foreach (MenuPlank plank in Planks) plank.gameObject.SetActive(shown.Contains(plank));
        Choose(0);
    }

    void Choose(int which)
    {
        chosen = which;
        Crow.Sit(shown[which].Peg);
    }

    void Update()
    {
        if (!isBusy) Listen();
        for (int i = 0; i < shown.Count; i++) shown[i].Hang(Highest + Vector3.down * (i * Between), i == chosen, open, Time.deltaTime);
        Shine.localPosition = Vector3.Lerp(Shine.localPosition, Highest + new Vector3(-0.5f, 0.05f - chosen * Between, -0.75f), 1f - Mathf.Exp(-16f * Time.deltaTime));
        if (!isBusy && !Settings.CalmCamera.IsOn) Breathe();
        else if (!isBusy) Eye.transform.SetPositionAndRotation(home, ahead);
    }

    void Breathe()
    {
        float t = Time.time * 0.16f;
        Eye.transform.position = home + ahead * new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(t, 5f) - 0.5f, 0f) * 0.14f;
        Eye.transform.rotation = ahead * Quaternion.Euler((Mathf.PerlinNoise(t, 9f) - 0.5f) * 0.8f, (Mathf.PerlinNoise(t, 13f) - 0.5f) * 0.8f, 0f);
    }

    void Listen()
    {
        if (settings != null)
        {
            if (Press.Back) settings.Close();
            return;
        }
        // The key that closed the sheet does not choose something as well.
        if (closedAt == Time.frameCount) return;
        if (Press.Up) Choose((chosen + shown.Count - 1) % shown.Count);
        if (Press.Down) Choose((chosen + 1) % shown.Count);
        bool isUsed = Press.Confirm;
        Mouse mouse = Mouse.current;
        if (mouse != null)
        {
            bool isClicked = mouse.leftButton.wasPressedThisFrame;
            // A mouse that lies still does not take the choice away from the keyboard.
            if ((isClicked || mouse.delta.ReadValue() != Vector2.zero) && Physics.Raycast(Eye.ScreenPointToRay(mouse.position.ReadValue()), out RaycastHit hit, 20f))
            {
                int pointed = shown.IndexOf(hit.collider.GetComponent<MenuPlank>());
                if (pointed >= 0 && pointed != chosen) Choose(pointed);
                isUsed |= isClicked && pointed >= 0;
            }
        }
        if (isUsed) Use(shown[chosen]);
        else if (Press.Back && page != 0) StartCoroutine(To(0));
    }

    void Use(MenuPlank plank)
    {
        if (plank.IsLocked)
        {
            plank.Refuse();
            Crow.Caw();
            return;
        }
        switch (plank.What)
        {
            case Choice.Play: StartCoroutine(Play("Start")); break;
            case Choice.Chapter: StartCoroutine(Play(Chapters.All[plank.Chapter].scene)); break;
            case Choice.Chapters: StartCoroutine(To(1)); break;
            case Choice.Back: StartCoroutine(To(0)); break;
            case Choice.Settings: settings = SettingsPage.Open(() => (settings, closedAt) = (null, Time.frameCount)); break;
            case Choice.Quit: StartCoroutine(Quit()); break;
        }
    }

    // The boards turn over.
    IEnumerator To(int next)
    {
        isBusy = true;
        for (; open > 0f; open -= Time.deltaTime / TurnTime) yield return null;
        open = 0f;
        Fill(next);
        for (; open < 1f; open += Time.deltaTime / TurnTime) yield return null;
        open = 1f;
        isBusy = false;
    }

    // The gate was never locked.
    IEnumerator Play(string scene)
    {
        isBusy = true;
        Cursor.visible = false;
        StartCoroutine(Crow.Leave());
        Gate.Play();
        bool isCalm = Settings.CalmCamera.IsOn;
        float time = isCalm ? 2.4f : 4.4f;
        StartCoroutine(Fade(1f, 1.3f, time - 1.3f));
        Vector3 start = Eye.transform.position;
        Quaternion before = Eye.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            Turn(Mathf.Lerp(GateAjar, GateOpen, Mathf.SmoothStep(0f, 1f, t * 1.7f)));
            if (!isCalm)
            {
                float along = t * t * (3f - 2f * t) * 0.6f + t * t * 0.4f;
                Vector3 place = Vector3.Lerp(Vector3.Lerp(start, Way[0], along), Vector3.Lerp(Way[0], Way[1], along), along);
                Eye.transform.SetPositionAndRotation(place, Quaternion.Slerp(before, Quaternion.LookRotation(Door - place), Mathf.SmoothStep(0f, 1f, t * 1.4f)));
            }
            yield return null;
        }
        // The last frame of black is really black.
        black = 1f;
        Black.color = Color.black;
        yield return null;
        SceneManager.LoadScene(scene);
    }

    IEnumerator Quit()
    {
        isBusy = true;
        Crow.Caw();
        yield return Windows.AllOut();
        yield return Fade(1f, 0.5f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Turn(float degrees)
    {
        for (int i = 0; i < 2; i++) Gates[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * degrees, 0f);
    }

    // The sound goes with the picture.
    IEnumerator Fade(float to, float time, float wait = 0f)
    {
        yield return new WaitForSeconds(wait);
        for (float from = black, t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            black = Mathf.Lerp(from, to, t);
            Show();
            yield return null;
        }
        black = to;
        Show();

        void Show()
        {
            Black.color = new Color(0f, 0f, 0f, black);
            Black.enabled = black > 0f;
            Air.volume = 1f - black;
        }
    }
}
