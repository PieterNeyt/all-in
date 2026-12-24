using System.Linq;
using UnityEngine;

// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks to a dark door and worms himself through its planks. Nobody can skip it: it comes once a game.
// After Crew, before the bodies follow their players.
[DefaultExecutionOrder(-28)]
public class NightStare : MonoBehaviour
{
    // The view narrows this far, and further at the planks. His eyes are this high, and so is the gap.
    const float Narrowest = 30f, AtPlanks = 14f, EyesHigh = 1.85f, GapHigh = 1.2f;
    // The black behind the door stands further back while he is there: metres, and how much larger and lower.
    const float Back = 3.6f, Larger = 3f, Lower = 2.5f;

    // Nobody else moves him during the stare.
    public DemonLook Him;
    // In the hall. By number of the body, a step past the bedroom door; where he stands; and the floor in the middle of the planks, looking through them.
    public Transform[] Starts;
    public Transform Stands, Planks;
    public int DarkDoor;

    float since;
    bool isOn, hasLeft;
    Light lamp;

    public float Since => since;
    public bool IsWorming => isOn && since >= StareRules.Stops;

    static Player Mine => Crew.Now.Mine;
    static bool PlaysAlong => Crew.Now.Playing.Contains(Crew.Now.Me);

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
            (isOn, hasLeft, since) = (true, false, 0f);
            Him.gameObject.SetActive(true);
            Him.Become(0f);
            if (PlaysAlong) Mine.HasControl = false;
            Mixer.Here.Hold(StareRules.Leaves);
            Deepen(true);
        }
        else if (isOn)
        {
            isOn = false;
            Him.gameObject.SetActive(false);
            Deepen(false);
            lamp.enabled = false;
            Crew.Now.View.fieldOfView = Settings.View.Value;
            if (PlaysAlong) Mine.HasControl = true;
        }
    }

    void Update()
    {
        if (!isOn) return;
        since += Time.deltaTime;
        MoveHim();
        lamp.enabled = since > StareRules.Leaves;
        lamp.intensity = 11f * Mathf.SmoothStep(0f, 1f, since - StareRules.Leaves);
        lamp.transform.position = Planks.position - Planks.forward * 1.9f + Vector3.up * 2.3f;
        if (!PlaysAlong) return;
        // Quite shut while everybody is put in the hall.
        NightEyes.Now.Hold(since < StareRules.Shut ? StareRules.Black(since) : since < StareRules.Shut + 0.1f ? 1f : 0f);
        if (since < StareRules.Shut) return;
        Watch();
    }

    void MoveHim()
    {
        Vector3 end = DemonWorm.Start(Planks), before = Him.transform.position, now = Vector3.Lerp(Stands.position, end, StareRules.Along(since));
        bool isLeaving = since > StareRules.Leaves;
        Vector3 speed = isLeaving && Time.deltaTime > 0f ? (now - before) / Time.deltaTime : Vector3.zero;
        Quaternion going = Quaternion.LookRotation(end - Stands.position), turned = Quaternion.Slerp(going, DemonWorm.Heading(Planks), Mathf.SmoothStep(0f, 1f, (since - StareRules.Stops) / 0.5f + 0.7f));
        Him.transform.SetPositionAndRotation(now, isLeaving ? turned : Stands.rotation);
        Him.Move(speed, Crew.Now.View.transform.position, isLeaving ? HunterMood.Wanders : HunterMood.Stares);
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
        Mine.Place(place, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
        if (!Settings.CalmCamera.IsOn) Crew.Now.View.fieldOfView = Mathf.Lerp(Mathf.Lerp(Settings.View.Value, Narrowest, Mathf.SmoothStep(0f, 1f, (since - StareRules.Open) / StareRules.Still)), AtPlanks, near);
    }
}
