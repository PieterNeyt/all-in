using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The first thing you see: the signpost at the gate of the castle. The crow sits at what you choose, NEW NIGHT opens the gate.
public class Menu : MonoBehaviour
{
    public const string Title = "ALL IN";

    const float Between = 0.335f, GateAjar = 13f, GateOpen = 84f;

    public Camera Eye;
    public MenuPlank[] Planks;
    // The middle of the highest board.
    public Vector3 Highest;
    public MenuCrow Crow;
    // The light on the board you choose.
    public Transform Shine;
    public MenuWindows Windows;
    // Before the front door, where everybody stands who came to the lobby.
    public LobbyStage Stage;
    // Left, right.
    public Transform[] Gates;
    // Where the eye goes when you play, and what it looks at.
    public Vector3[] Way;
    public Vector3 Door;
    public AudioSource Air, Gate;
    public Image Black;

    readonly List<MenuPlank> shown = new List<MenuPlank>();
    Sheet sheet;
    Lobby lobby;
    Vector3 home;
    Quaternion ahead;
    int chosen, closedAt;
    // Of the eye before the signpost.
    Pose sign;
    float zoom, black = 1f;
    bool isBusy, isCutting;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        (home, ahead) = (Eye.transform.position, Eye.transform.rotation);
        (sign, zoom) = (new Pose(home, ahead), Eye.fieldOfView);
        Black.enabled = true;
        Turn(GateAjar);
        Fill();
        // Whoever comes out of the castle has the lids of Passage already.
        if (Passage.IsShut) black = 0f;
        StartCoroutine(Fade(0f, 0.7f));
        if (!BrightnessPage.WasSeen) Show(BrightnessPage.Open);
        // Thrown out: at the gate it says why, and one button knocks again.
        else if (Session.Now != null && (Session.Now.Problem != "" || Session.IsTogether)) Meet();
    }

    // From the top down.
    void Fill()
    {
        shown.AddRange(Planks.Where(p => p.IsShown));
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
        if (!isBusy && !isCutting && black == 0f && Stage.IsOpen != (lobby != null && Lobby.IsInside)) StartCoroutine(Cut());
        for (int i = 0; i < shown.Count; i++) shown[i].Hang(Highest + Vector3.down * (i * Between), i == chosen, Time.deltaTime);
        Shine.localPosition = Vector3.Lerp(Shine.localPosition, Highest + new Vector3(-0.5f, 0.05f - chosen * Between, -0.75f), 1f - Mathf.Exp(-16f * Time.deltaTime));
        if (!isBusy && !Settings.CalmCamera.IsOn) Breathe();
        else if (!isBusy) Eye.transform.SetPositionAndRotation(home, ahead);
    }

    // Between the signpost and the front door, in the dark.
    IEnumerator Cut()
    {
        bool isInside = !Stage.IsOpen;
        isCutting = true;
        yield return Fade(1f, 0.25f);
        Stage.Show(isInside);
        (home, ahead) = isInside ? (Stage.View.position, Stage.View.rotation) : (sign.position, sign.rotation);
        Eye.fieldOfView = isInside ? LobbyStage.Zoom : zoom;
        Eye.transform.SetPositionAndRotation(home, ahead);
        yield return Fade(0f, 0.6f);
        isCutting = false;
    }

    void Breathe()
    {
        float t = Time.time * 0.16f;
        Eye.transform.position = home + ahead * new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(t, 5f) - 0.5f, 0f) * 0.14f;
        Eye.transform.rotation = ahead * Quaternion.Euler((Mathf.PerlinNoise(t, 9f) - 0.5f) * 0.8f, (Mathf.PerlinNoise(t, 13f) - 0.5f) * 0.8f, 0f);
    }

    void Listen()
    {
        if (sheet != null)
        {
            if (Press.Back) sheet.Back();
            return;
        }
        if (lobby != null)
        {
            if (Press.Back) lobby.Back();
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
            case Choice.Play: Begin(); break;
            case Choice.Friend: Meet(); break;
            case Choice.Continue:
                NightSave.Choose(true);
                StartCoroutine(Play());
                break;
            case Choice.HowTo: Show(HowPage.Open); break;
            case Choice.Settings: Show(SettingsPage.Open); break;
            case Choice.Quit: StartCoroutine(Quit()); break;
        }
    }

    void Meet() => lobby = Lobby.Open(Stage, () => (lobby, closedAt) = (null, Time.frameCount), () => StartCoroutine(Play()));

    void Show(Func<Action, Sheet> open) => sheet = open(() => (sheet, closedAt) = (null, Time.frameCount));

    void Begin()
    {
        NightSave.Choose(false);
        StartCoroutine(Play());
    }

    // The gate was never locked. Who begins sees how they got here, who goes on wakes up in the castle.
    IEnumerator Play()
    {
        string scene = NightSave.IsGoingOn ? NightSave.Scene : Intro.Scene;
        bool isTogether = Session.IsTogether;
        isBusy = true;
        while (isCutting) yield return null;
        // While the gate opens.
        Session.Prepare(scene);
        Cursor.visible = false;
        StartCoroutine(Crow.Leave());
        Gate.Play();
        bool isCalm = Settings.CalmCamera.IsOn;
        float time = isCalm ? 2.4f : 4.4f;
        StartCoroutine(Quieten(time));
        if (Stage.IsOpen) yield return Stage.GoIn(Eye.transform, time, isCalm);
        else yield return ThroughGate(time, isCalm);
        // A guest is taken along from here, but the host can still go away.
        while (!Session.Decides) yield return null;
        Session.Go(isTogether && !Session.IsTogether ? Session.Menu : scene);
    }

    IEnumerator ThroughGate(float time, bool isCalm)
    {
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
        if (!isCalm) StartCoroutine(WalkOn());
    }

    // Slower and slower, until Passage has the picture: however long the night takes to load, nothing stands still.
    IEnumerator WalkOn()
    {
        const float far = 5f, slows = 7f;
        Vector3 from = Eye.transform.position, ahead = Vector3.ProjectOnPlane(Door - from, Vector3.up).normalized;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            Vector3 place = from + ahead * (far * (1f - Mathf.Exp(-t / slows))) + Vector3.up * (0.03f * Mathf.Sin(t * 2.6f));
            Eye.transform.SetPositionAndRotation(place, Quaternion.LookRotation(Door - place));
            yield return null;
        }
    }

    IEnumerator Quieten(float time)
    {
        for (float from = Air.volume, t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            Air.volume = from * (1f - t * t);
            yield return null;
        }
        Air.volume = 0f;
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
