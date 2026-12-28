using System;
using UnityEngine;

// The eyes of whoever plays here: the lids, and the short moments in which you see something else than what your body looks at.
// You wake up in bed, and he leans over you when he has everybody. Only on this computer, and only the view: bodies and rules know nothing of it.
// Every moment has its length and ends by itself. After DemonLook, so that this comes on top of how he moves. Crew makes one.
[DefaultExecutionOrder(47)]
public class NightEyes : MonoBehaviour
{
    enum Moment { None, Waits, Wakes, Leans, Rises }

    // In seconds: how fast the lids open by themselves, getting up in the morning and for whoever waited in bed, and how long he leans over you when the night is over.
    const float Opens = 0.35f, WakesFor = 3.85f, JoinsFor = 0.75f, LeansFor = 1.25f, RisesFor = 0.9f, Settles = 2f, Spare = 0.5f;
    // Hold the key this long to get up at once. After he lets go: until nobody expects the end of the night any more.
    const float SkipAfter = 0.35f, Forgets = 1.5f;
    const float PillowHigh = 0.3f;
    const float NeckAside = 50f, NeckUp = 30f, CanopyUp = 32f;

    // In seconds, and how far shut the lids are then.
    static readonly Vector2[] Waking = { V(0f, 0.6f), V(1.5f, 0.5f), V(1.75f, 1f), V(1.95f, 1f), V(2.35f, 0.3f), V(2.6f, 0.35f), V(2.75f, 1f), V(2.85f, 1f), V(3.15f, 0f), V(WakesFor, 0f) };
    static readonly Vector2[] Leaning = { V(0f, 1f), V(0.05f, 1f), V(0.3f, 0.15f), V(1.05f, 0.1f), V(1.17f, 1f), V(LeansFor, 1f) };

    public static NightEyes Now { get; private set; }

    NightTied bed;
    Evenings evenings;
    Lids lids;
    Moment moment;
    float since, length, asked, shown, sinceHeld = 100f, skipping, fear;
    bool wasHeld;
    Vector2 neck;
    // Where the view goes from, in the room it is in.
    Vector3 from;
    Quaternion looked;
    Renderer[] unseen = Array.Empty<Renderer>();

    static Vector2 V(float x, float y) => new Vector2(x, y);
    static Player Mine => Crew.Now.Mine;
    static Transform View => Crew.Now.View.transform;
    static DemonLook Him => Hunter.Now.Look;
    // A film has him and the view, see the part turn.
    static bool IsFilm => !Him.enabled;

    // He is where these eyes need him, and the hunter does not move him.
    public static bool HasHim => Now != null && Now.moment is Moment.Leans;

    void Awake()
    {
        Now = this;
        // Below what somebody says and below the pause.
        Canvas canvas = Paper.Screen("Eyelids", 3);
        lids = new GameObject("Lids").AddComponent<Lids>();
        lids.transform.SetParent(canvas.transform, false);
        (lids.rectTransform.anchorMin, lids.rectTransform.anchorMax, lids.rectTransform.sizeDelta, lids.raycastTarget) = (Vector2.zero, Vector2.one, Vector2.zero, false);
    }

    void Start()
    {
        bed = FindAnyObjectByType<NightTied>();
        evenings = new Evenings(House.Now.Rooms[Night.Now.Bedroom]);
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    // ---- For the rest of the night

    // This far shut in this frame. They open by themselves.
    public void Hold(float shut) => asked = Mathf.Max(asked, shut);

    // Somebody is put elsewhere: shut now, and open again.
    public void Blink() => shown = 1f;

    // In bed, or on the way out of it.
    public bool IsInBed => moment is Moment.Waits or Moment.Wakes or Moment.Rises;

    // The first look takes the view from here, wherever it was.
    public void LeaveBed()
    {
        if (moment is Moment.Wakes or Moment.Rises) Finish();
        (asked, shown) = (0f, 0f);
    }

    // The body stands beside the bed already, and gets the keyboard when the eyes are there too.
    public void WakeUp()
    {
        bool hasWaited = moment == Moment.Waits && since > Settles;
        Begin(Moment.Wakes, hasWaited ? JoinsFor : WakesFor);
        if (hasWaited) Blink();
    }

    // ---- Every frame

    // Whatever goes wrong below: when its time is over everybody plays on.
    void Update()
    {
        if (moment is not (Moment.Wakes or Moment.Leans or Moment.Rises) || since < length + Spare) return;
        if (Night.Now.IsTied(Crew.Now.Me)) Finish();
        else StandUp();
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        since += delta;
        if (IsFilm)
        {
            if (moment == Moment.Leans) Finish();
            (asked, shown, wasHeld) = (0f, 0f, false);
            lids.Show(0f);
            return;
        }
        LookAtHunter(delta);
        // A game that was kept can begin with him dead, and the word of it comes later than the morning.
        if (Spectate.Now.IsOn && moment is Moment.Waits or Moment.Wakes or Moment.Rises) Finish();
        if (moment == Moment.None && !Crew.Now.IsIn && !Passage.IsShut) Begin(Moment.Waits, float.PositiveInfinity);
        switch (moment)
        {
            case Moment.Waits:
                // In the first moments nobody knows yet whether the others began without him.
                Hold(since < Settles ? Waking[0].y : 0f);
                LieInBed(CanopyUp);
                break;
            case Moment.Wakes: Wake(delta); break;
            case Moment.Leans: Lean(); break;
            case Moment.Rises: Rise(); break;
        }
        shown = asked > shown ? asked : Mathf.MoveTowards(shown, asked, delta / Opens);
        asked = 0f;
        lids.Show(shown);
        evenings.Show(delta, Crew.Now.IsIn);
    }

    void Begin(Moment next, float length)
    {
        Finish();
        (moment, this.length, since, skipping, neck) = (next, length, 0f, 0f, Vector2.zero);
        // The body stands somewhere else meanwhile, and would be in the picture.
        unseen = Array.FindAll(Mine.GetComponentsInChildren<Renderer>(true), part => !part.forceRenderingOff);
        foreach (Renderer part in unseen) part.forceRenderingOff = true;
    }

    // Everything as it was, whatever moment it is.
    void Finish()
    {
        if (moment == Moment.None) return;
        if (!IsFilm)
        {
            if (HasHim) Him.gameObject.SetActive(false);
            View.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        moment = Moment.None;
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
        unseen = Array.Empty<Renderer>();
    }

    void Leave(Transform place) => (from, looked) = (place.InverseTransformPoint(View.position), Quaternion.Inverse(place.rotation) * View.rotation);

    // Out of bed, without a black moment. A calm camera does not travel.
    void GetUp()
    {
        if (Settings.CalmCamera.IsOn)
        {
            StandUp();
            Blink();
            return;
        }
        Leave(House.Now.Rooms[Night.Now.Bedroom].transform);
        Begin(Moment.Rises, RisesFor);
    }

    void Rise()
    {
        Mine.HasControl = false;
        Transform room = House.Now.Rooms[Night.Now.Bedroom].transform;
        float gone = Mathf.SmoothStep(0f, 1f, since / RisesFor);
        View.SetPositionAndRotation(Vector3.Lerp(room.TransformPoint(from), Mine.Eye.position, gone), Quaternion.Slerp(room.rotation * looked, Mine.Eye.rotation, gone));
        if (since >= RisesFor) StandUp();
    }

    // With the keyboard, unless somebody else has it by now.
    void StandUp()
    {
        Finish();
        Mine.HasControl = !Night.Now.IsDead(Crew.Now.Me) && Night.Now.State.Phase != NightPhase.Stare && !Hunter.Now.HoldsMe && !GreatDoor.IsEnd;
    }

    // ---- In bed

    static float At(Vector2[] keys, float time)
    {
        for (int i = 1; i < keys.Length; i++)
            if (time < keys[i].x) return Mathf.SmoothStep(keys[i - 1].y, keys[i].y, Mathf.InverseLerp(keys[i - 1].x, keys[i].x, time));
        return keys[keys.Length - 1].y;
    }

    Vector3 Pillow => bed.Heads[Crew.Now.Me].position + Vector3.up * PillowHigh;

    // The head on the pillow turns with the mouse. Sits is how far somebody has come up.
    void LieInBed(float up, float sits = 0f)
    {
        if (Cursor.lockState == CursorLockMode.Locked) neck += Player.Turning;
        neck = new Vector2(Mathf.Clamp(neck.x, -NeckAside, NeckAside), Mathf.Clamp(neck.y, -NeckUp, NeckUp));
        Transform head = bed.Heads[Crew.Now.Me];
        View.SetPositionAndRotation(Pillow + (Vector3.up * 0.42f + head.forward * 0.3f) * sits, head.rotation * Quaternion.Euler(-up - neck.y, neck.x, 0f));
    }

    void Wake(float delta)
    {
        // The door opened, or it is over: nobody sleeps through that.
        skipping = Press.IsSkipHeld ? skipping + delta : 0f;
        if (since >= length || skipping > SkipAfter || Night.Now.State.Phase is not (NightPhase.Locked or NightPhase.Home) || GreatDoor.IsEnd)
        {
            GetUp();
            return;
        }
        Mine.HasControl = false;
        if (length == JoinsFor)
        {
            LieInBed(6f, Mathf.SmoothStep(0f, 1f, since / JoinsFor));
            return;
        }
        Mine.Tell($"Hold {(Keys.IsPad ? "A" : "Space")} to get up");
        Hold(At(Waking, since));
        // First the cloth above the bed. Behind shut lids the head comes down.
        LieInBed(since < 1.85f ? CanopyUp : 6f, Mathf.SmoothStep(0f, 1f, (since - 3.05f) / 0.85f));
    }

    // ---- He

    void LookAtHunter(float delta)
    {
        if (Hunter.Now.HoldsMe)
        {
            (wasHeld, sinceHeld, fear) = (true, 0f, Night.Now.Looks);
            Finish();
            return;
        }
        sinceHeld += delta;
        if (wasHeld && Night.Now.State.Phase == NightPhase.Home)
        {
            wasHeld = false;
            Begin(Moment.Leans, LeansFor);
            Him.gameObject.SetActive(true);
            Blink();
        }
        else if (sinceHeld > Forgets) wasHeld = false;
    }

    // Over whoever lies there, from the side of the bed. Closer after every blink, and then he is gone.
    void Lean()
    {
        // Somebody opened the door: play goes on at once.
        if (since >= length || Night.Now.State.Phase != NightPhase.Home || GreatDoor.IsEnd)
        {
            GetUp();
            Blink();
            return;
        }
        Mine.HasControl = false;
        Hold(At(Leaning, since));
        bool isNear = since > 0.6f, isFewer = !Settings.JumpScares.IsOn;
        if (since >= 0.2f && since - Time.deltaTime < 0.2f) Mixer.Here.Play("Demon growls", Pillow, isFewer ? 0.35f : 0.7f);
        Transform head = bed.Heads[Crew.Now.Me], room = House.Now.Rooms[Night.Now.Bedroom].transform;
        float side = Mathf.Sign(room.InverseTransformPoint(head.position).x);
        Vector3 eye = Pillow, way = (room.right * side + head.forward * 0.65f).normalized, across = Vector3.Cross(Vector3.up, way);
        float far = (isNear ? 0.36f : 0.52f) - 0.02f * since + (isFewer ? 0.3f : 0f);
        Vector3 face = eye + way * far + Vector3.up * (0.26f + 0.006f * Mathf.Sin(since * 5f));
        Him.Become(fear);
        Him.Move(Vector3.zero, eye, HunterMood.Searches);
        // His feet for the next frame, his pose for this one.
        Him.transform.position = new Vector3(eye.x, room.position.y, eye.z) + way * (far + 0.75f);
        Vector3[] hands = { eye + across * 0.3f + way * 0.12f + Vector3.down * 0.16f, eye - across * 0.3f + way * 0.12f + Vector3.down * 0.16f };
        CatchPose.Bend(Him.Walker, face, eye, room.position.y, 12f + 6f * Mathf.Sin(since * 1.7f), hands);
        Quaternion lies = head.rotation * Quaternion.Euler(-12f, 0f, 0f), towards = Quaternion.LookRotation(face + Vector3.up * 0.04f - eye);
        View.SetPositionAndRotation(eye, Quaternion.Slerp(lies, towards, Mathf.SmoothStep(0.45f, 1f, since / 0.5f)));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
