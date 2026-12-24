using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// From one part to the next without a loading screen. Prepare loads the next scene while everybody still plays; Go changes when it is there on both
// computers, behind a Cover. It outlives the scenes; a voice from the other computer does too. The network only carries the names of the scenes (NetWorld.Trip).
public class Passage : MonoBehaviour
{
    const float StoneLoud = 0.5f, CalmFrame = 0.05f, LeastCalm = 3f, MostUncalm = 1f, Settling = 0.12f, MostWarming = 4f;

    public AudioClip Door, Stone;

    static Passage here;
    static Cover chosen;

    AudioSource door, stone;
    Transform canvas;
    Ringing ringing;
    AsyncOperation held;
    // The scene of held, and the one we are on our way to. Empty: none.
    string loading = "", going = "";
    Cover cover;
    bool isCovered;
    float stoneWanted;

    // From the first moment of the change until the next part may begin. A part begins its story after Through.
    public static bool IsShut { get; private set; }
    // A scene that only came because it was loaded already, on the way to another one. It counts for nothing.
    public static bool IsPassingBy { get; private set; }
    public static WaitUntil Through => new WaitUntil(() => !IsShut);
    // Also while the next scene still loads and everybody plays.
    public static bool IsUnderWay => here != null && here.going != "";
    // Of the last change, in seconds: the longest frame, and how long the picture was not a scene.
    public static (float longest, float covered) Last { get; private set; }

    static Passage Here => here != null ? here : here = Instantiate(Resources.Load<Passage>("Passage"));

    // From the start of a network, so that a guest hears where to go.
    public static void Watch() => _ = Here;

    // Loads slowly in the background. Unity cannot throw away a scene that is half loaded, so only when it is sure where everybody goes.
    public static void Prepare(string scene)
    {
        if (Session.IsTogether) NetWorld.Now.Prepare(scene);
        Here.Load(scene);
    }

    // The next change on this computer goes behind this one.
    public static void Behind(Cover next) => chosen = next;

    // Alone, or on the computer that decides, for both.
    public static void Go(string scene)
    {
        if (Here.going == scene) return;
        Here.StopAllCoroutines();
        Here.StartCoroutine(Here.Leave(scene, Session.IsTogether));
    }

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        canvas = Paper.Screen("Passage", 900).transform;
        canvas.SetParent(transform, false);
        ringing = gameObject.AddComponent<Ringing>();
        (door, stone) = (Source(), Source());
        (stone.clip, stone.loop, stone.volume) = (Stone, true, 0f);
    }

    AudioSource Source()
    {
        var source = gameObject.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.ignoreListenerPause, source.priority) = (false, 0f, true, 0);
        return source;
    }

    // The guest follows what the host says, also when it comes in later.
    void Update()
    {
        Rumble();
        if (!Session.IsTogether || NetWorld.Now == null || NetPlayer.Mine == null) return;
        NetPlayer.Mine.TellHas(held != null && held.progress >= 0.9f ? loading : "");
        if (Session.Decides || going != "") return;
        string now = SceneManager.GetActiveScene().name, to = NetWorld.Now.Going, next = NetWorld.Now.Coming;
        if (to == "" || to == now)
        {
            if (next != "" && next != now) Load(next);
        }
        else if (held == null) Load(to);
        // The scene is empty until the host is in it: until then the guest plays on.
        else if (loading != to || held.progress >= 0.9f && NetPlayer.IsHostIn(to))
        {
            // The last cover can still be opening, and would clear away the new one.
            StopAllCoroutines();
            StartCoroutine(Follow(to));
        }
    }

    void Load(string scene)
    {
        // Something else is on its way already: Ready sorts that out when it has to be.
        if (held != null) return;
        // So that the game does not stutter meanwhile.
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        held = SceneManager.LoadSceneAsync(scene) ?? throw new ArgumentException($"There is no scene {scene} in the build.");
        (held.allowSceneActivation, loading) = (false, scene);
    }

    IEnumerator Leave(string scene, bool isTogether)
    {
        (going, IsPassingBy) = (scene, false);
        if (isTogether) NetWorld.Now.Prepare(scene);
        // Whoever leaves the castle has stopped playing, and without a network nobody decides here any more.
        if (scene == Session.Menu) yield return Shut(scene);
        yield return Ready(scene);
        // Whoever is ready first plays on.
        while (isTogether && !NetPlayer.Everybody.TrueForAll(p => p.Has == scene)) yield return null;
        if (isTogether) NetWorld.Now.GoTo(scene);
        yield return Cross(scene, isTogether);
    }

    IEnumerator Follow(string scene)
    {
        going = scene;
        yield return Ready(scene);
        while (!NetPlayer.IsHostIn(scene)) yield return null;
        yield return Cross(scene, true);
    }

    // Until this scene is loaded, whatever was on its way before.
    IEnumerator Ready(string scene)
    {
        if (held != null && loading != scene)
        {
            yield return Shut(scene);
            IsPassingBy = true;
            held.allowSceneActivation = true;
            while (!held.isDone) yield return Still();
            (held, loading, IsPassingBy) = (null, "", false);
        }
        Load(scene);
        Application.backgroundLoadingPriority = ThreadPriority.Normal;
        while (held.progress < 0.9f) yield return isCovered ? Still() : null;
    }

    IEnumerator Shut(string scene)
    {
        IsShut = true;
        foreach (Player player in FindObjectsByType<Player>()) player.HasControl = false;
        // Whatever was chosen cannot be chosen a second time.
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (isCovered) yield break;
        cover?.Clear();
        cover = Choose(SceneManager.GetActiveScene().name, scene);
        yield return cover.Shut(canvas);
        isCovered = true;
    }

    static Cover Choose(string from, string to)
    {
        Cover own = chosen;
        chosen = null;
        bool isSameRoom = Threshold.Leave(from, to);
        if (own != null) return own;
        // In and out of the castle through the keyhole of what was seen last. A calm picture only melts.
        if (from == Session.Menu || from == NightSave.Scene) return Settings.CalmCamera.IsOn ? new PictureCover(false) : new KeyholeCover(to == Session.Menu ? KeyholeCover.Moon : KeyholeCover.Candle);
        // Through the front door of the film.
        if (to == "Hall") return new PictureCover(true);
        return isSameRoom ? new PictureCover(false) : new EyesCover();
    }

    IEnumerator Cross(string scene, bool isTogether)
    {
        yield return Shut(scene);
        float since = Time.realtimeSinceStartup, longest = 0f;
        if (cover is EyesCover or KeyholeCover)
        {
            door.PlayOneShot(Door);
            stoneWanted = StoneLoud;
            stone.Play();
        }
        if (Mixer.Here != null) ringing.Take(Mixer.Here);
        // One frame that shows the cover alone, because the next one can last long.
        yield return Still();
        held.allowSceneActivation = true;
        while (!held.isDone)
        {
            yield return Still();
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
        }
        (held, loading) = (null, "");
        for (IEnumerator warm = Warmup.Run(MostWarming); warm.MoveNext();) yield return Still();
        if (isTogether)
        {
            NetPlayer.Mine.TellStands(scene);
            if (Session.Decides)
            {
                while (!NetPlayer.Everybody.TrueForAll(p => p.Stands == scene)) yield return Still();
                NetWorld.Now.Open(scene);
                // Until the word is there as well.
                float travels = NetPlayer.Everybody.Count > 1 ? Session.Now.Travel : 0f;
                for (; travels > 0f; travels -= Time.unscaledDeltaTime) yield return Still();
            }
            else while (NetWorld.Now.Opened != scene) yield return Still();
        }
        // The first frames of a scene are slow.
        for (float t = 0f, calm = 0f; t < MostUncalm && calm < LeastCalm; t += Time.unscaledDeltaTime)
        {
            yield return Still();
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            calm = Time.unscaledDeltaTime < CalmFrame ? calm + 1f : 0f;
        }
        // The part puts its things right before anybody sees them.
        IsShut = false;
        for (float t = 0f; t < Settling; t += Mathf.Min(Time.unscaledDeltaTime, CalmFrame)) yield return Still();
        Last = (longest, Time.realtimeSinceStartup - since);
        (going, isCovered, stoneWanted) = ("", false, 0f);
        yield return cover.Open();
        cover.Clear();
        cover = null;
    }

    object Still()
    {
        cover.Wait(Time.unscaledDeltaTime);
        return null;
    }

    void Rumble()
    {
        stone.volume = Mathf.MoveTowards(stone.volume, stoneWanted, Time.unscaledDeltaTime * (stoneWanted > 0f ? 1f : 0.4f));
        if (stone.volume == 0f && stoneWanted == 0f && stone.isPlaying) stone.Stop();
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => (here, chosen, IsShut, IsPassingBy) = (null, null, false, false);
}
