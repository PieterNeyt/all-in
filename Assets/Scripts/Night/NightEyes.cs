using System;
using UnityEngine;

// The eyes of whoever plays here: the lids, and the short moments in which you see something else than what your body looks at.
// You wake up in bed, you are dragged half awake, he leans over you, and at the end he stands in the front door. Only on this computer, and only the view: bodies and rules know nothing of it.
// Every moment has its length and ends by itself. After DemonLook, so that this comes on top of how he moves. Crew makes one.
[DefaultExecutionOrder(47)]
public class NightEyes : MonoBehaviour
{
    enum Moment { None, Waits, Wakes, Leans, Ends }

    // In seconds: how fast the lids open by themselves, getting up in the morning and for whoever waited in bed, and how long he leans over you, tied and when the night is over.
    const float Opens = 0.35f, WakesFor = 4.2f, JoinsFor = 0.75f, LeansFor = 3.1f, LeansShort = 1.25f, Settles = 2f, Spare = 0.5f;
    // Hold the key this long to get up at once. After he lets go: until the ropes are there, and until nobody expects them any more.
    const float SkipAfter = 0.35f, Lasts = 0.3f, Forgets = 1.5f;
    // The drag after the scare, for the host and for the demon (HunterRules), and when he looks round (Hunter).
    const float DragFrom = 2f, DragLong = 8f, DragShort = 4f, LooksBack = 3.4f, LooksOn = 5f, Blinks = 1.9f;
    const float NeckAside = 50f, NeckUp = 30f, CanopyUp = 32f;

    // In seconds, and how far shut the lids are then.
    static readonly Vector2[] Waking = { V(0f, 0.6f), V(1.5f, 0.5f), V(1.75f, 1f), V(1.95f, 1f), V(2.35f, 0.3f), V(2.6f, 0.35f), V(2.75f, 1f), V(2.85f, 1f), V(3.15f, 0f), V(3.85f, 0f), V(4f, 1f), V(WakesFor, 1f) };
    static readonly Vector2[] Leaning = { V(0f, 1f), V(0.12f, 1f), V(0.5f, 0.28f), V(1.35f, 0.32f), V(1.47f, 1f), V(1.55f, 1f), V(1.8f, 0.12f), V(2.85f, 0.1f), V(2.97f, 1f), V(LeansFor, 1f) };
    static readonly Vector2[] LeaningShort = { V(0f, 1f), V(0.05f, 1f), V(0.3f, 0.15f), V(1.05f, 0.1f), V(1.17f, 1f), V(LeansShort, 1f) };

    public static NightEyes Now { get; private set; }

    NightTied bed;
    Evenings evenings;
    Lids lids;
    Moment moment;
    float since, length, asked, shown, held, sinceHeld = 100f, skipping, fear;
    Vector2 neck;
    Renderer[] unseen = Array.Empty<Renderer>();

    static Vector2 V(float x, float y) => new Vector2(x, y);
    static Player Mine => Crew.Now.Mine;
    static Transform View => Crew.Now.View.transform;
    static DemonLook Him => Hunter.Now.Look;
    // A film has him and the view, see the part turn.
    static bool IsFilm => !Him.enabled;

    // He is where these eyes need him, and the hunter does not move him.
    public static bool HasHim => Now != null && Now.moment is Moment.Leans or Moment.Ends;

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

    // The body stands beside the bed already, and gets the keyboard when the eyes are there too.
    public void WakeUp()
    {
        bool hasWaited = moment == Moment.Waits && since > Settles;
        Begin(Moment.Wakes, hasWaited ? JoinsFor : WakesFor);
        if (hasWaited) Blink();
    }

    // The last picture of the game: the open front door from inside, and he looks out after whoever got away.
    public void WatchTheDoor()
    {
        if (House.Now.Here != NightRing.Hall) return;
        Begin(Moment.Ends, float.PositiveInfinity);
        Blink();
    }

    // ---- Every frame

    // Whatever goes wrong below: when its time is over everybody plays on.
    void Update()
    {
        if (moment is not (Moment.Wakes or Moment.Leans) || since < length + Spare) return;
        if (Night.Now.IsTied(Crew.Now.Me)) Finish();
        else GetUp();
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        since += delta;
        if (IsFilm)
        {
            if (moment == Moment.Leans) Finish();
            (asked, shown, held) = (0f, 0f, 0f);
            lids.Show(0f);
            return;
        }
        LookAtHunter(delta);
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
            case Moment.Ends: End(); break;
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
        if (moment == Moment.Leans && Night.Now.IsTied(Crew.Now.Me)) return;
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

    // With the keyboard, unless somebody else has it by now.
    void GetUp()
    {
        Finish();
        Blink();
        Mine.HasControl = Night.Now.State.Phase != NightPhase.Stare && !Hunter.Now.HoldsMe && !GreatDoor.IsEnd;
    }

    // ---- In bed

    static float At(Vector2[] keys, float time)
    {
        for (int i = 1; i < keys.Length; i++)
            if (time < keys[i].x) return Mathf.SmoothStep(keys[i - 1].y, keys[i].y, Mathf.InverseLerp(keys[i - 1].x, keys[i].x, time));
        return keys[keys.Length - 1].y;
    }

    Vector3 Pillow => bed.Heads[Crew.Now.Me].position + Vector3.up * NightTied.EyesHigh;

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
            Hold(since > JoinsFor - 0.15f ? 1f : 0f);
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
            held += delta;
            (sinceHeld, fear) = (0f, Night.Now.Looks);
            if (moment != Moment.Ends) Finish();
            Hold(Dragged());
            return;
        }
        sinceHeld += delta;
        bool isTied = Night.Now.IsTied(Crew.Now.Me);
        if (held > 0f && (isTied && sinceHeld > Lasts / 2f || Night.Now.State.Phase == NightPhase.Home))
        {
            held = 0f;
            Begin(Moment.Leans, isTied ? LeansFor : LeansShort);
            Him.gameObject.SetActive(true);
            Blink();
        }
        // He let go, and the word of the bed comes a moment later.
        else if (held > 0f && sinceHeld < Lasts) Hold(shown);
        else if (sinceHeld > Forgets) held = 0f;
    }

    // Half awake on the floor: the lids get heavier, and only when he looks round they are wide open. The scare itself holds them too, see DemonLook.
    float Dragged()
    {
        float all = Night.Now.State.Phase == NightPhase.Demon ? DragShort : DragLong;
        if (held < DragFrom) return 0f;
        if (all == DragLong && held > LooksBack && held < LooksOn) return 0.08f;
        float blink = Mathf.Clamp01(1.4f - Mathf.Abs(Mathf.Repeat(held, Blinks) - Blinks / 2f) / 0.09f);
        return Mathf.Max(Mathf.Lerp(0.2f, 0.62f, Mathf.InverseLerp(DragFrom, all, held)), 0.95f * blink, Mathf.InverseLerp(all - 0.35f, all, held));
    }

    // Over whoever lies there, from the side of the bed. Closer after every blink, and then he is gone.
    void Lean()
    {
        bool isTied = Night.Now.IsTied(Crew.Now.Me), isShort = length == LeansShort;
        // Untied by a friend, the end of the night, somebody opened the door: play goes on at once.
        if (since >= length || isTied == isShort || isShort && Night.Now.State.Phase != NightPhase.Home || !isShort && Hunter.Now.State.Mood == HunterMood.Away || GreatDoor.IsEnd)
        {
            if (isShort) GetUp();
            else Finish();
            Blink();
            return;
        }
        if (isShort) Mine.HasControl = false;
        Hold(At(isShort ? LeaningShort : Leaning, since));
        bool isNear = isShort ? since > 0.6f : since > 1.5f, isFewer = !Settings.JumpScares.IsOn;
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
        View.SetPositionAndRotation(eye, Quaternion.Slerp(lies, towards, Mathf.SmoothStep(0.45f, 1f, since / (isShort ? 0.5f : 0.9f))));
    }

    // ---- The end

    void End()
    {
        const float turns = 3.2f, turned = 2.6f;
        Transform door = GreatDoor.Now.transform;
        View.SetPositionAndRotation(door.TransformPoint(0.5f, 1.45f, 9.5f - 1.6f * (1f - Mathf.Exp(-since / 5f))), Quaternion.LookRotation(door.TransformPoint(0f, 1.6f, 0f) - door.TransformPoint(0.5f, 1.45f, 9.5f)));
        if (!Him.gameObject.activeSelf) Him.gameObject.SetActive(true);
        // First only his head comes round, and then the rest of him.
        Him.transform.SetPositionAndRotation(door.TransformPoint(0f, 0f, 1.6f), door.rotation * Quaternion.Euler(0f, 180f + 180f * Mathf.SmoothStep(0f, 1f, (since - turns - 0.7f) / turned), 0f));
        Him.Become(1f);
        Him.Move(Vector3.zero, since < turns ? door.TransformPoint(0f, 1.8f, -9f) : View.position, HunterMood.Stares);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
