using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Time is up: on every screen at the same moment the film of DemonTurn. As long as Night says so nobody can move, also whoever skipped it or came in halfway.
// Made by Hunter. After DemonLook, because it moves him and the view last.
[DefaultExecutionOrder(46)]
public class NightTurn : MonoBehaviour
{
    // Under everything, where no room ever stands.
    static readonly Vector3 Place = new Vector3(0f, -300f, 0f);
    // Seconds that the key has to stay down, and how much of the beginning somebody may have missed.
    const float Holds = 0.6f, Late = 1f;
    // Whatever the host says or does not say: after this everybody plays on.
    const float Longest = 12f;
    // Over the words of the night, under the black of Passage.
    const int Order = 45;
    // So near that no cut of the camera makes it softer.
    const float Carries = 30f, Loud = 0.8f, ScreamLoud = 0.6f;

    public DemonLook Look;

    readonly List<(AudioSource source, AudioClip clip)> sounds = new List<(AudioSource, AudioClip)>();
    DemonTurn film;
    GameObject page;
    Canvas[] others;
    Image black, bar;
    float seconds, held, since;
    int nextSound;
    bool isOn, isShort, wasTurning, hadControl;
    Camera view;
    float zoom, mist;
    CameraClearFlags clear;
    Color back;

    // He and the view belong to the film now.
    public bool IsOn => isOn;
    static Player Mine => Crew.Now.Mine;
    static string NameOf(string sound) => sound == "Turn scream" && !Settings.JumpScares.IsOn ? "Demon growls" : sound;

    void Start() => Mixer.Here.Prepare(DemonTurn.Sounds.Select(s => s.name).Distinct().ToArray());

    void LateUpdate()
    {
        // Only somebody alone can stop the time, with the menu.
        since = Night.Now.IsTurning ? since + (Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f) : 0f;
        bool isTurning = Night.Now.IsTurning && since < Longest, isNew = isTurning && !wasTurning, isOver = !isTurning && wasTurning;
        wasTurning = isTurning;
        if (isNew) hadControl = false;
        // Whatever gives the control back halfway, such as a menu that shuts, gets it after the film.
        if (isTurning && Mine.HasControl) (hadControl, Mine.HasControl) = (true, false);
        if (isOver && hadControl) Mine.HasControl = true;
        if (isOver && Night.Now.IsTurning && Session.Decides) Night.Now.EndTurning();
        // A film that breaks may cost the film and never the night.
        try
        {
            if (isNew) Begin();
            if (isOn && isOver) Stop();
            if (isOn) Play();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (isOn) Stop();
        }
    }

    // To the menu in the middle of it: some of these papers go along.
    void OnDestroy()
    {
        if (isOn) ShowOthers();
    }

    void ShowOthers()
    {
        foreach (Canvas other in others) if (other != null) other.enabled = true;
    }

    void Begin()
    {
        isShort = Night.Now.State.HasTurned;
        // Whoever comes in later only waits, and so does whoever is still in the scare.
        if (!Crew.Now.IsIn || Look.IsScaring || Night.Now.State.Turning < DemonTurn.Lasts(isShort) - Late) return;
        (seconds, held, nextSound) = (0f, 0f, 0);
        view = Crew.Now.View;
        (zoom, clear, back) = (view.fieldOfView, view.clearFlags, view.backgroundColor);
        others = FindObjectsByType<Canvas>().Where(c => c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < Order).ToArray();
        isOn = true;
        // So far below the floor it would hide everything.
        (mist, House.Now.Air.Density) = (House.Now.Air.Density, 0f);
        House.Now.Air.Set();
        foreach (Canvas other in others) other.enabled = false;
        (view.clearFlags, view.backgroundColor) = (CameraClearFlags.SolidColor, Color.black);
        Look.enabled = false;
        Look.gameObject.SetActive(true);
        Look.transform.SetPositionAndRotation(Place, Quaternion.identity);
        film = new DemonTurn(Look, Settings.Gore.IsOn, !Settings.JumpScares.IsOn, Settings.CalmCamera.IsOn);
        Mixer.Here.Hold(DemonTurn.Lasts(isShort));
        MakePage();
    }

    void MakePage()
    {
        page = Paper.Screen("Turn", Order).gameObject;
        black = Paper.Block("Black", page.transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
        foreach (float side in new[] { -1f, 1f }) Paper.Block("Edge", page.transform, new Vector2(0f, side * 340f), new Vector2(4000f, 90f), Color.black);
        Paper.Write(page.transform, "HOLD SPACE TO SKIP", 18, new Vector2(0f, -334f), new Vector2(400f, 30f), TextAnchor.MiddleCenter, new Color(0.9f, 0.86f, 0.78f, 0.55f));
        bar = Paper.Block("Bar", page.transform, new Vector2(0f, -352f), Vector2.zero, new Color(0.9f, 0.86f, 0.78f, 0.8f));
    }

    void Play()
    {
        seconds += Time.deltaTime;
        held = Press.IsSkipHeld ? held + Time.deltaTime : 0f;
        if (held >= Holds)
        {
            Stop();
            // Alone there is nobody to wait for.
            if (Session.Decides && Crew.Now.Playing.Count == 1) Night.Now.EndTurning();
            return;
        }
        if (seconds >= DemonTurn.Lasts(isShort))
        {
            Stop();
            return;
        }
        float at = DemonTurn.Film(seconds, isShort);
        film.Show(at);
        view.transform.SetPositionAndRotation(film.Eye, film.Turn);
        view.fieldOfView = film.View;
        black.color = film.IsBlack ? Color.black : Color.clear;
        bar.rectTransform.sizeDelta = new Vector2(170f * held / Holds, 3f);
        Hear(at);
    }

    // The short one starts in the middle: what is over by then is not heard.
    void Hear(float at)
    {
        while (nextSound < DemonTurn.Sounds.Length && DemonTurn.Sounds[nextSound].at <= at)
        {
            (float begins, string name) = DemonTurn.Sounds[nextSound++];
            if (at - begins > 0.25f) continue;
            AudioSource source = Mixer.Here.Play(NameOf(name), film.Eye, begins == DemonTurn.Scream ? ScreamLoud : Loud);
            source.minDistance = Carries;
            sounds.Add((source, source.clip));
        }
        // The growl of "Fewer" goes on in the black.
        if (film.IsBlack && Settings.JumpScares.IsOn) Quiet();
    }

    void Quiet()
    {
        // The Mixer may have given a source to something else since then.
        foreach ((AudioSource source, AudioClip clip) in sounds) if (source != null && source.clip == clip) source.Stop();
        sounds.Clear();
    }

    // Everybody back where he was; only the view and the hunter were away. The film itself last: that is all that can break here.
    void Stop()
    {
        isOn = false;
        House.Now.Air.Density = mist;
        House.Now.Air.Set();
        Quiet();
        Destroy(page);
        ShowOthers();
        view.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        (view.fieldOfView, view.clearFlags, view.backgroundColor) = (zoom, clear, back);
        Look.enabled = true;
        Look.Forget();
        Look.gameObject.SetActive(false);
        film?.Leave();
        film = null;
    }
}
