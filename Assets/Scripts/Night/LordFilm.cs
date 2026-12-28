using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// What the films of the lord share: on every computer at the same moment the view goes there, and everybody stays standing where he is. House puts the rooms around the view.
// After SoulFlight, which gives the view back in the frame in which this one takes it.
[DefaultExecutionOrder(50)]
public abstract class LordFilm : MonoBehaviour
{
    // The own clock is set to that of the host when it is further off than this; a sound that should have begun longer ago is left out.
    const float Off = 0.35f, Late = 0.3f, BarHigh = 84f;
    // Under the subtitles.
    const int Order = 4;
    // The numbers of SkipVote: 15, 16 and 17.
    const int SkipFrom = 10;

    protected struct Sound
    {
        public float At, Loud, Pitch;
        public string Name;
        // Something that springs at you: softer for whoever wants no scares.
        public bool IsScare;
        public Sound(float at, string name, float loud = 1f, float pitch = 1f, bool isScare = false) => (At, Name, Loud, Pitch, IsScare) = (at, name, loud, pitch, isScare);
    }

    public Light Key;

    readonly List<Renderer> unseen = new List<Renderer>();
    readonly List<(AudioSource source, AudioClip clip)> heard = new List<(AudioSource, AudioClip)>();
    Canvas[] others;
    GameObject page;
    float zoom;
    int next, said;
    bool isOn, hadControl;

    protected Transform Stage { get; private set; }
    // Where whoever plays here stands meanwhile, and after it.
    protected RoomSpot Spot { get; set; }
    protected static Lord Him => Lord.Now;
    protected static Camera View => Crew.Now.View;
    protected static Player Mine => Crew.Now.Mine;
    protected static bool IsGory => Settings.Gore.IsOn;
    protected static bool IsCalm => Settings.CalmCamera.IsOn;
    protected static bool IsScary => Settings.JumpScares.IsOn;

    public bool IsOn => isOn;
    public float Since { get; private set; }
    public bool IsOver => isOn && Since >= Lasts;

    protected abstract EndStage When { get; }
    protected abstract float Lasts { get; }
    protected abstract Sound[] Sounds { get; }
    protected abstract (float at, string id)[] Says { get; }
    // A film that is a stage of the last day goes with that stage.
    protected virtual bool IsNow => LastDay.Now.Is(When);
    protected virtual float Clock => LastDay.Now.Since;
    // Only where it is decided: it is over, or everybody wants to go on.
    protected virtual void Over() => LastDay.Now.Next(When);
    protected virtual IEnumerable<int> Unseen => new[] { Crew.Now.Me };
    // What only this film needs, and gone again.
    protected abstract void Set();
    protected abstract void Clear();
    // Which room the view is in and which doors stand open.
    protected abstract void Rooms(float t);
    protected abstract void Play(float t, float delta);
    protected abstract void Shot(float t, out Vector3 at, out Quaternion turn, out float wide);

    protected virtual void Start() => Mixer.Here.Prepare(Sounds.Select(s => Mixer.Group(s.Name)).Distinct().ToArray());

    // Next is of the host: when another stage has begun, this is over for everybody.
    public void Begin()
    {
        if (isOn) return;
        (isOn, Since, next, said) = (true, 0f, 0, 0);
        Spot = Crew.Now.At(Crew.Now.Me);
        (hadControl, zoom) = (Mine.HasControl, View.fieldOfView);
        others = FindObjectsByType<Canvas>().Where(c => c.enabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < Order).ToArray();
        foreach (Canvas other in others) other.enabled = false;
        page = Paper.Screen("Film", Order).gameObject;
        foreach (float side in new[] { -1f, 1f }) Paper.Block("Edge", page.transform, new Vector2(0f, side * (360f - BarHigh / 2f)), new Vector2(4000f, BarHigh), Color.black);
        Rooms(0f);
        Stage = new GameObject(GetType().Name).transform;
        Set();
        Him.IsLit = true;
        Key.gameObject.SetActive(true);
        Hide();
        SkipVote.Now.Begin(SkipFrom + (int)When);
    }

    // The own body is never cut by a doorway, so it would be seen in every room.
    void Hide()
    {
        foreach (int body in Unseen)
        {
            unseen.AddRange(Crew.Now.Bodies[body].GetComponentsInChildren<Renderer>(true));
            Transform held = Bags.Now.InHand(body);
            if (held != null) unseen.AddRange(held.GetComponentsInChildren<Renderer>(true));
        }
        unseen.RemoveAll(part => part.forceRenderingOff);
    }

    void End()
    {
        isOn = false;
        Clear();
        Quiet();
        SkipVote.Now.End();
        Destroy(Stage.gameObject);
        Destroy(page);
        foreach (Canvas other in others) if (other != null) other.enabled = true;
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
        unseen.Clear();
        Him.Prey = null;
        Him.IsLit = false;
        Him.Hide();
        Key.gameObject.SetActive(false);
        House.Now.Land();
        House.Now.Bring(Spot);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        View.fieldOfView = zoom;
        if (hadControl) Mine.HasControl = true;
    }

    protected virtual void Update()
    {
        // First of all: the next film begins in this same frame, when this one has given everything back.
        if (isOn && Session.Decides && (IsOver || SkipVote.Now.IsSkipped)) Over();
        bool isNow = IsNow;
        if (!isOn)
        {
            if (isNow) Begin();
            return;
        }
        if (!isNow)
        {
            End();
            return;
        }
        Since += Time.deltaTime;
        if (Mathf.Abs(Clock - Since) > Off) Since = Clock;
        // Whatever gives the control back halfway gets it after the film.
        if (Mine.HasControl) (hadControl, Mine.HasControl) = (true, false);
        Stay();
        Rooms(Since);
        // Before House puts the rooms around the view: in the first frame of a shot it has to know where that is.
        Look();
    }

    // The room where everybody stands is put elsewhere meanwhile, and the own body goes along.
    void Stay() => Mine.Place(House.Now.World(Spot) + Vector3.up * 0.01f, Spot.Turn + House.Now.Rooms[Spot.Room].transform.eulerAngles.y, 0f);

    void LateUpdate()
    {
        if (!isOn) return;
        Stay();
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = true;
        float t = Mathf.Min(Since, Lasts);
        Play(t, Time.deltaTime);
        Look();
        Hear(t);
    }

    void Look()
    {
        Shot(Mathf.Min(Since, Lasts), out Vector3 at, out Quaternion turn, out float wide);
        View.transform.SetPositionAndRotation(at, turn);
        View.fieldOfView = wide;
    }

    void Hear(float t)
    {
        Mixer.Here.Hold(0.5f);
        while (next < Sounds.Length && Sounds[next].At <= t)
        {
            Sound one = Sounds[next++];
            if (t - one.At > Late) continue;
            AudioSource source = Mixer.Here.Play(Mixer.Group(one.Name), View.transform.position + View.transform.forward, one.Loud * (one.IsScare && !IsScary ? 0.45f : 1f));
            source.pitch = one.Pitch;
            heard.Add((source, source.clip));
        }
        while (said < Says.Length && Says[said].at <= t)
        {
            (float begins, string id) = Says[said++];
            if (t - begins <= Late) Him.Speak(id);
        }
    }

    // The Mixer may have given a source to something else since then.
    void Quiet()
    {
        foreach ((AudioSource source, AudioClip clip) in heard) if (source != null && source.clip == clip) source.Stop();
        heard.Clear();
    }

    // ---- For both

    protected static float Rise(float t, float from, float lasts) => FilmTrack.Rise(t, from, lasts);
    protected static float Own(int i, float seed) => FilmTrack.Own(i, seed);

    // Of something heavy that lands: at once, and gone in half a second.
    protected static float Knock(float t, float at, float much) => t < at || IsCalm ? 0f : much * Mathf.Sin((t - at) * 46f) * Mathf.Exp(-(t - at) * 7f);

    // Thrown away at this moment: how it lies after that. It turns until it is on the floor.
    protected static void Flies(Transform thing, Vector3 from, Quaternion turn, Vector3 speed, Vector3 spin, float since, float floor)
    {
        const float falls = 4.9f;
        float down = from.y - floor, lands = (speed.y + Mathf.Sqrt(Mathf.Max(0f, speed.y * speed.y + 4f * falls * down))) / (2f * falls), t = Mathf.Min(since, lands), slides = 0.12f * (1f - Mathf.Exp(-5f * Mathf.Max(0f, since - lands)));
        Vector3 flat = new Vector3(speed.x, 0f, speed.z);
        thing.position = from + flat * (t + slides) + Vector3.up * (speed.y * t - falls * t * t);
        thing.rotation = Quaternion.Euler(spin * t) * turn;
    }

    // Everything of him goes along until his head is there: how he stands is hidden.
    protected static void HeadTo(Vector3 place) => Him.transform.position += place - Him.Bones.Head.position;
}
