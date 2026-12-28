using System;
using System.Linq;
using UnityEngine;

// The first look: the door is open and he stands in the hall. Everybody stands side by side before him, whoever opened the door; the view goes there from where each of them was.
// He smiles, much too wide, walks to a dark door and worms himself through its planks. It comes once a game. From when he turns away whoever wants to can walk on.
// After Crew, before the bodies follow their players.
[DefaultExecutionOrder(-28)]
public class NightStare : MonoBehaviour
{
    // The view narrows this far, and further at the planks. His eyes are this high, and so is the gap. Through the door it goes over everybody's head.
    const float Narrowest = 12f, AtPlanks = 14f, EyesHigh = 1.85f, GapHigh = 1.2f, OverHeads = 2.05f;
    // The black behind the door stands further back while he is there: metres, and how much larger and lower.
    const float Back = 3.6f, Larger = 3f, Lower = 2.5f;
    // Seconds after he turned away that somebody can walk on, how far a key or a stick has to go for it, and how fast the view is wide again, in degrees a second.
    const float Lingers = 0.5f, Moves = 0.3f, Widens = 90f;

    // Nobody else moves him during the stare.
    public DemonLook Him;
    // In the hall. By number of the body, a step past the bedroom door; where he stands; and the floor in the middle of the planks, looking through them.
    public Transform[] Starts;
    public Transform Stands, Planks;
    public int DarkDoor;

    float since;
    // He is there; and this one still looks at him.
    // His own body is in the hall only when the view is through the door: House draws every room from the one it is in.
    bool isOn, isWatching, isThrough, hasLeft, hasStretched;
    Light lamp;
    // In the bedroom: where the view was when the door opened.
    Vector3 cameFrom;
    Quaternion cameTurned;
    // And where it is on its way.
    Vector3 shownAt;
    Quaternion shownTurned;
    Renderer[] unseen = Array.Empty<Renderer>();

    public float Since => since;
    public bool IsWorming => isOn && since >= StareRules.Stops;

    static Player Mine => Crew.Now.Mine;
    static Transform View => Crew.Now.View.transform;
    static Transform Bedroom => House.Now.Rooms[NightRing.Bedroom].transform;

    void Start()
    {
        Night.Now.Turned += Turn;
        lamp = new GameObject("Planks light").AddComponent<Light>();
        lamp.transform.SetParent(transform);
        (lamp.type, lamp.range, lamp.color, lamp.enabled) = (LightType.Point, 5f, new Color(1f, 0.72f, 0.45f), false);
    }

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Turned -= Turn;
    }

    void Turn(NightPhase phase)
    {
        if (phase == NightPhase.Stare)
        {
            (isOn, hasLeft, hasStretched, since) = (true, false, false, 0f);
            Him.gameObject.SetActive(true);
            Him.Become(0f);
            Mixer.Here.Hold(StareRules.Leaves);
            Deepen(true);
            if (Crew.Now.IsIn) BeginWatching();
        }
        else if (isOn)
        {
            isOn = false;
            Him.Grins = 0f;
            Him.gameObject.SetActive(false);
            Deepen(false);
            lamp.enabled = false;
            StopWatching();
            Crew.Now.View.fieldOfView = Settings.View.Value;
        }
    }

    void BeginWatching()
    {
        (isWatching, isThrough) = (true, Settings.CalmCamera.IsOn);
        (cameFrom, cameTurned) = (Bedroom.InverseTransformPoint(View.position), Quaternion.Inverse(Bedroom.rotation) * View.rotation);
        NightEyes.Now.LeaveBed();
        Mine.HasControl = false;
        // The view comes from behind his own head.
        unseen = Array.FindAll(Mine.GetComponentsInChildren<Renderer>(true), part => !part.forceRenderingOff);
        foreach (Renderer part in unseen) part.forceRenderingOff = true;
        SkipVote.Now.Begin(SkipVote.FirstLook);
        Watch();
    }

    void StopWatching()
    {
        if (!isWatching) return;
        isWatching = false;
        if (!isThrough) Mine.Place(Starts[Crew.Now.Me].position, Starts[Crew.Now.Me].eulerAngles.y, 0f);
        ShowMe();
        View.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        SkipVote.Now.End();
        Mine.HasControl = !GreatDoor.IsEnd;
    }

    void ShowMe()
    {
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
        unseen = Array.Empty<Renderer>();
    }

    void Update()
    {
        if (!isOn) return;
        since += Time.deltaTime;
        MoveHim();
        lamp.enabled = since > StareRules.Leaves;
        lamp.intensity = 11f * Mathf.SmoothStep(0f, 1f, since - StareRules.Leaves);
        lamp.transform.position = Planks.position - Planks.forward * 1.9f + Vector3.up * 2.3f;
        if (!isWatching)
        {
            Camera view = Crew.Now.View;
            view.fieldOfView = Mathf.MoveTowards(view.fieldOfView, Settings.View.Value, Widens * Time.deltaTime);
            return;
        }
        Watch();
        if (Session.Decides && SkipVote.Now.IsSkipped) Night.Now.Skip();
        else if (since > StareRules.Leaves + Lingers && Keys.Walk.magnitude > Moves) StopWatching();
    }

    void MoveHim()
    {
        Vector3 end = DemonWorm.Start(Planks), before = Him.transform.position, now = Vector3.Lerp(Stands.position, end, StareRules.Along(since));
        bool isLeaving = since > StareRules.Leaves;
        Vector3 speed = isLeaving && Time.deltaTime > 0f ? (now - before) / Time.deltaTime : Vector3.zero;
        Quaternion going = Quaternion.LookRotation(end - Stands.position), turned = Quaternion.Slerp(going, DemonWorm.Heading(Planks), Mathf.SmoothStep(0f, 1f, (since - StareRules.Stops) / 0.5f + 0.7f));
        Him.transform.SetPositionAndRotation(now, isLeaving ? turned : Stands.rotation);
        Him.Move(speed, View.position, isLeaving ? HunterMood.Wanders : HunterMood.Stares);
        Him.Grins = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StareRules.Smiles, StareRules.Grown, since));
        if (!hasStretched && since > StareRules.Smiles)
        {
            hasStretched = true;
            Mixer.Here.Play("Turn stretch", now + Vector3.up * EyesHigh, 0.7f);
        }
        if (!isLeaving) return;
        if (!hasLeft && Session.Decides) House.Now.Open(Ring.Hall, DarkDoor, true);
        hasLeft = true;
    }

    void Deepen(bool isDeep)
    {
        Transform dark = House.Now.DarkOf(NightRing.Hall, DarkDoor).transform;
        dark.localPosition = isDeep ? new Vector3(0f, -Lower, Back) : Vector3.zero;
        dark.localScale = isDeep ? new Vector3(Larger, Larger, 1f) : Vector3.one;
    }

    void Watch()
    {
        float near = Mathf.SmoothStep(0f, 1f, (since - StareRules.Stops + 0.6f) / 1.4f);
        Vector3 at = Vector3.Lerp(Him.transform.position + Vector3.up * EyesHigh, Planks.position + Vector3.up * GapHigh, near), place = Starts[Crew.Now.Me].position, way = at - place - Vector3.up * Mine.EyeHeight;
        if (unseen.Length > 0) Come(place + Vector3.up * Mine.EyeHeight, Quaternion.LookRotation(way));
        if (isThrough) Mine.Place(place, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
        if (unseen.Length > 0) View.SetPositionAndRotation(shownAt, shownTurned);
        if (Settings.CalmCamera.IsOn) return;
        float look = Mathf.Lerp(Settings.View.Value, Narrowest, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StareRules.Comes * 0.6f, StareRules.Grown, since)));
        Crew.Now.View.fieldOfView = Mathf.Lerp(look, AtPlanks, near);
    }

    // Out of his own eyes, through the open door. Who wants a calm camera is there at once.
    void Come(Vector3 eye, Quaternion looks)
    {
        float come = Settings.CalmCamera.IsOn ? 1f : Mathf.SmoothStep(0f, 1f, since / StareRules.Comes);
        Vector3 from = Bedroom.TransformPoint(cameFrom), door = House.Now.DoorOf(NightRing.Bedroom, Night.Now.DoorOut).transform.position + Vector3.up * OverHeads;
        shownAt = Vector3.Lerp(Vector3.Lerp(from, door, come), Vector3.Lerp(door, eye, come), come);
        shownTurned = Quaternion.Slerp(Bedroom.rotation * cameTurned, looks, come);
        isThrough |= come >= 1f || House.Now.RoomAt(shownAt) == NightRing.Hall;
        if (come < 1f) return;
        ShowMe();
        View.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }
}
