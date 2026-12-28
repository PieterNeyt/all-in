using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using static RitualSceneBeats;

// A dead friend comes back in the circle: pulled up by his chest, taken apart while the whole room trips, and put together again bone by bone until the light goes through the vault. Ritual says when; here is only what is seen and heard.
// Everything follows from the seconds since it began, so every computer shows the same, also one that comes in halfway.
// After whoever sets the view or the lamps of the rooms.
[DefaultExecutionOrder(49)]
public class RitualScene : MonoBehaviour
{
    public const float Lasts = Ends;

    // A sound that should have begun longer ago than this is left out.
    const float Late = 0.25f, Fewer = 0.55f;
    // Over the words of the night, under the black of Passage.
    const int Order = 45;
    const float Round = 1.62f, BarHigh = 90f;
    // The view goes to the film, and back into his own eyes.
    const float Leaves = 1.2f, Returns = 12.5f, IsBack = 13.75f, SecondShot = 4.85f, ThirdShot = 11.45f;

    public static RitualScene Now { get; private set; }

    public GameObject Bones;
    public Material Beam, Cloud;
    // In the ritual room: they tremble and burst, and are whole again when it is over.
    public Transform[] Jars;

    // Who carries it out: set by Ritual. He sees the film, the dead one goes through it in his own body, and everybody else sees it from where he stands.
    [NonSerialized] public int By = -1;

    // Who lies in the circle, -1 when nobody does.
    public int Body { get; private set; } = -1;
    // The view is of the film.
    public bool HasView { get; private set; }

    public static readonly string[] Names = Sounds.Select(s => s.Name).Distinct().ToArray();

    readonly List<(AudioSource source, AudioClip clip)> heard = new List<(AudioSource, AudioClip)>();
    Transform circle, stage;
    RitualSceneBody body;
    RitualSceneLight lights;
    RitualSceneStorm storm;
    RitualSceneTrip trip;
    float since, zoom;
    int next;
    bool hadControl, isStill, isCut;
    RectTransform[] bars;
    Image lids;
    GameObject page;

    static Player Mine => Crew.Now.Mine;
    static Room Room => House.Now.Rooms[NightRing.Ritual];
    static bool IsHere => House.Now.Here == NightRing.Ritual;
    bool IsActor => Crew.Now.Me == Body || Crew.Now.Me == By;

    // How much is left of the flames of a ring of candles at this moment, 0 is the outermost. They go out one ring after the other and come back when he stands.
    public static float Candle(int ring, float since) => 1f - FilmTrack.Rise(since, 0.05f + 0.15f * ring, 0.2f) * (1f - FilmTrack.Rise(since, 12.6f + 0.2f * ring, 0.7f));

    void Awake() => Now = this;
    void Start() => Mixer.Here.Prepare(Names);

    void OnDestroy()
    {
        if (Body >= 0) Clean();
        if (Now == this) Now = null;
    }

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;

    public void Show(int body, Transform circle, float since)
    {
        if (Body != body)
        {
            Stop();
            Begin(body, circle);
        }
        this.since = Mathf.Clamp(since, 0f, Lasts);
    }

    public void Stop()
    {
        if (Body < 0) return;
        // When it went to its end he may breathe on.
        if (since < Drops) Quiet();
        heard.Clear();
        LeaveView();
        if (isStill) Mixer.Here.Wake();
        if (hadControl && !Hunter.Now.HoldsMe && !GreatDoor.IsEnd && Night.Now.State.Phase != NightPhase.Stare) Mine.HasControl = true;
        Clean();
    }

    void Begin(int body, Transform circle)
    {
        (this.circle, next, hadControl, isStill, isCut) = (circle, 0, false, false, false);
        stage = new GameObject("Ritual scene").transform;
        stage.SetPositionAndRotation(circle.position, circle.rotation);
        this.body = new RitualSceneBody(body, stage, Bones);
        lights = new RitualSceneLight(stage, Beam);
        storm = new RitualSceneStorm(stage, Room, Bones, Jars, lights.Sheet, Cloud);
        trip = new RitualSceneTrip(stage, Room, Bones, Crew.Now.Me == body);
        House.Mark(stage, NightRing.Ritual);
        // Last: without all of it there is nothing to clean up.
        Body = body;
    }

    void Clean()
    {
        storm.Gone();
        trip.Gone();
        body.Gone();
        lights.Gone();
        // The castle goes away too.
        if (stage != null) Destroy(stage.gameObject);
        (Body, By) = (-1, -1);
    }

    void LateUpdate()
    {
        if (Body < 0) return;
        // Rooms move around whoever plays here.
        stage.SetPositionAndRotation(circle.position, circle.rotation);
        stage.gameObject.SetActive(Room.IsShown);
        if (IsActor && Mine.HasControl) (hadControl, Mine.HasControl) = (true, false);
        lights.Show(since);
        storm.Show(since);
        // One trip at a time.
        if (IsHere) Trips.Now.Wake();
        if (Room.IsShown) body.Show(since);
        if (IsActor && IsHere && !Hunter.Now.HoldsMe && !LastBlow.Now.Has(Crew.Now.Me)) Film();
        else LeaveView();
        if (Room.IsShown)
        {
            body.Rains(Crew.Now.View, since);
            lights.Rise(Crew.Now.View, since);
            storm.Draw(Crew.Now.View, since);
        }
        trip.Show(IsHere ? Crew.Now.View : null, since);
        Hear();
    }

    // ---- What is heard

    void Hear()
    {
        // In the middle of the loudest of it: nothing.
        if (!isCut && since >= Drops)
        {
            isCut = true;
            Quiet();
            heard.Clear();
        }
        while (next < Sounds.Length && Sounds[next].At <= since)
        {
            Sound one = Sounds[next++];
            if (since - one.At > Late || !House.Now.IsPlaced(NightRing.Ritual)) continue;
            AudioSource source = Mixer.Here.Play(one.Name, stage.position + Vector3.up * (one.At is > Lifts and < Drops ? 1.4f : 0.3f), one.Loud * (Settings.JumpScares.IsOn ? 1f : Fewer));
            source.pitch = one.Pitch;
            heard.Add((source, source.clip));
        }
        if (!IsHere) return;
        // Not even the castle makes a sound before it begins, and after he fell.
        if (since < Lifts) Still(Lifts - since);
        else if (since > Drops && since < Eyes) Still(Eyes - since);
    }

    void Still(float seconds)
    {
        Mixer.Here.Hold(seconds);
        isStill = true;
    }

    void Quiet()
    {
        // The Mixer may have given a source to something else since then.
        foreach ((AudioSource source, AudioClip clip) in heard) if (source != null && source.clip == clip) source.Stop();
    }

    // ---- The film

    void Film()
    {
        Camera view = Crew.Now.View;
        bool isHim = Crew.Now.Me == Body;
        if (!HasView)
        {
            (HasView, zoom) = (true, view.fieldOfView);
            page = Paper.Screen("Ritual", Order).gameObject;
            lids = Paper.Block("Lids", page.transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
            bars = new[] { -1f, 1f }.Select(side => Paper.Block("Edge", page.transform, Vector2.zero, new Vector2(4000f, BarHigh), Color.black).rectTransform).ToArray();
        }
        // Where he looks when it is over: exactly where Spectate puts him, or where he stood all the time.
        Vector3 ownAt = isHim ? stage.position + Vector3.up * Mine.EyeHeight : Mine.Eye.position;
        Quaternion ownTurn = isHim ? stage.rotation : Mine.Eye.rotation;
        float own = Mathf.Max(FilmTrack.Rise(since, Returns, IsBack - Returns), isHim ? 0f : 1f - FilmTrack.Rise(since, 0f, Leaves));
        float knock = Settings.CalmCamera.IsOn ? 0f : Knock(since);
        Vector3 at;
        Quaternion turn;
        float wide;
        if (isHim && since >= SecondShot) Within(out at, out turn, out wide);
        else
        {
            Shot(out at, out Vector3 looks, out wide);
            turn = Quaternion.LookRotation(looks - at);
        }
        turn *= Quaternion.Euler(knock, knock * 0.4f, 0f);
        view.transform.SetPositionAndRotation(Vector3.Lerp(at, ownAt, own), Quaternion.Slerp(turn, ownTurn, own));
        view.fieldOfView = Mathf.Lerp(wide, zoom, own);
        body.ShowHead(!isHim || since < SecondShot);
        lids.color = new Color(0f, 0f, 0f, isHim ? FilmTrack.At(Shut, since) : 0f);
        for (int i = 0; i < bars.Length; i++) bars[i].anchoredPosition = new Vector2(0f, (i * 2f - 1f) * (340f + (BarHigh + 20f) * own));
    }

    static readonly float[] AngleTrack = { SecondShot, 38f, Held, 72f, Heals, 80f, Spine + 0.2f, 148f }, HighTrack = { SecondShot, 1.5f, Held, 0.42f, Heals, 0.4f, Spine, 1.35f, Bursts, 0.6f, Drops, 0.35f };
    static readonly float[] LookTrack = { SecondShot, 1.25f, Held, 1.75f, Heals, 1.6f, Spine, 1.35f, Bursts, 1.5f, Drops - 0.2f, 2.3f, Slams + 0.12f, 0.35f }, WideTrack = { SecondShot, 56f, Held, 70f, Heals, 68f, Spine, 58f, Bursts, 64f, Drops, 84f };

    // Up and down in his own body, in degrees: at what comes off him, up into the shaft, at himself while the bones go in, and along the light. On his back he looks at the vault.
    static readonly float[] Down = { SecondShot, 38f, 6.6f, 44f, Held + 0.2f, -62f, Heals + 0.5f, -30f, 9f, 34f, Neck, 20f, Bursts + 0.3f, -76f, Drops, -84f, Gasped, -84f, Sits, -8f, Crouches, 26f, Stands, 0f };
    static readonly float[] CalmDown = { SecondShot, 20f, Held, -20f, Bursts, -45f, Drops, -84f, Gasped, -84f, Sits, -8f, Crouches, 26f, Stands, 0f };
    static readonly float[] Stretch = { SecondShot, 62f, Held, 88f, Heals, 80f, Bursts, 94f, Drops, 74f, Gasps, 62f };
    // How black it is for him: the change into his own eyes, and shut from the fall to the first breath.
    static readonly float[] Shut = { SecondShot - 0.2f, 0f, SecondShot, 1f, SecondShot + 0.35f, 0f, Drops, 0f, Slams, 1f, Eyes, 1f, Gasps + 0.15f, 0f };

    // Out of his own eyes, while he is taken apart.
    void Within(out Vector3 at, out Quaternion turn, out float wide)
    {
        bool isCalm = Settings.CalmCamera.IsOn;
        float around = since < Drops ? Turned(since) : 0f, rolls = isCalm || since >= Drops ? 0f : 13f * Mathf.Sin(since * 1.7f) * FilmTrack.Rise(since, RitualSceneBeats.Loose, 1f);
        at = body.Sees;
        turn = stage.rotation * Quaternion.Euler(FilmTrack.At(isCalm ? CalmDown : Down, since), isCalm ? 0f : around, rolls);
        wide = isCalm ? 65f : FilmTrack.At(Stretch, since);
    }

    // For whoever carries it out. Three of them, on the side of the circle where the friend does not stand: low beside him, around him while it happens, and by his face on the floor.
    void Shot(out Vector3 at, out Vector3 looks, out float wide)
    {
        float side = By >= 0 && stage.InverseTransformPoint(Crew.Now.Bodies[By].transform.position).x > 0f ? -1f : 1f;
        if (since >= ThirdShot)
        {
            float near = Mathf.Lerp(0.72f, 0.56f, FilmTrack.Rise(since, ThirdShot, 1.2f));
            Vector3 head = stage.InverseTransformPoint(body.Eyes);
            at = stage.TransformPoint(new Vector3(side * near, 0.32f, RitualScenePoses.HipsLie - 0.55f));
            (looks, wide) = (stage.TransformPoint(head), 50f);
            return;
        }
        bool isFirst = since < SecondShot;
        float angle = (isFirst ? Mathf.Lerp(66f, 80f, since / SecondShot) : FilmTrack.At(AngleTrack, since)) * Mathf.Deg2Rad, high = isFirst ? Mathf.Lerp(0.5f, 0.8f, since / SecondShot) : FilmTrack.At(HighTrack, since);
        at = stage.TransformPoint(new Vector3(side * Mathf.Sin(angle) * Round, high, Mathf.Cos(angle) * Round));
        looks = stage.TransformPoint(isFirst ? new Vector3(0f, Mathf.Lerp(0.25f, 1.2f, Height(since)), Mathf.Lerp(-0.5f, -0.12f, Height(since))) : new Vector3(0f, FilmTrack.At(LookTrack, since), -0.12f));
        wide = isFirst ? 54f : FilmTrack.At(WideTrack, since);
    }

    void LeaveView()
    {
        if (!HasView) return;
        HasView = false;
        Destroy(page);
        body.ShowHead(true);
        Crew.Now.View.fieldOfView = zoom;
        // Whoever is still dead gets the view from Spectate.
        if (!Spectate.Now.IsOn) Crew.Now.View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
