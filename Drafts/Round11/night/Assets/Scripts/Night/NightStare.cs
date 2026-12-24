using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// The door is open and he stands in the hall. Everybody is put side by side and looks at him; then he walks off through a dark door. Anybody can end it for all.
// After Crew, before the bodies follow their players.
[DefaultExecutionOrder(-28)]
public class NightStare : MonoBehaviour
{
    // The view narrows this far, and his eyes are this high.
    const float Narrowest = 30f, EyesHigh = 1.85f;

    // Nobody else moves him during the stare.
    public DemonLook Him;
    // In the hall. By number of the body, a step past the bedroom door; and where he stands, his corners, and a place behind the dark door.
    public Transform[] Starts, Way;
    public int DarkDoor;

    Image black;
    float since;
    bool isOn, hasLeft;

    static Player Mine => Crew.Now.Mine;
    static bool PlaysAlong => Crew.Now.Playing.Contains(Crew.Now.Me);

    void Start()
    {
        Night.Now.Turned += Turn;
        black = Paper.Block("Black", Paper.Screen("Stare", 40).transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
    }

    void OnDestroy() => Night.Now.Turned -= Turn;

    void Turn(NightPhase phase)
    {
        if (phase == NightPhase.Stare)
        {
            (isOn, hasLeft, since) = (true, false, 0f);
            Him.gameObject.SetActive(true);
            Him.Become(0f);
            if (PlaysAlong) Mine.HasControl = false;
            Mixer.Here.Hold(StareRules.Leaves);
        }
        else if (isOn)
        {
            isOn = false;
            Him.gameObject.SetActive(false);
            black.color = Color.clear;
            Crew.Now.View.fieldOfView = Settings.View.Value;
            if (PlaysAlong) Mine.HasControl = true;
        }
    }

    void Update()
    {
        if (!isOn) return;
        since += Time.deltaTime;
        MoveHim();
        if (!PlaysAlong) return;
        black.color = new Color(0f, 0f, 0f, StareRules.Black(since));
        if (since < StareRules.Shut) return;
        Watch();
        if (Keys.Down(Do.Use) || Keys.Down(Do.Jump)) Night.Now.Skip();
    }

    void MoveHim()
    {
        Vector3 before = Him.transform.position, now = PlaceAt(StareRules.Along(since));
        bool isLeaving = since > StareRules.Leaves;
        Vector3 speed = isLeaving && Time.deltaTime > 0f ? (now - before) / Time.deltaTime : Vector3.zero;
        Him.transform.SetPositionAndRotation(now, speed.sqrMagnitude > 0.01f ? Quaternion.LookRotation(new Vector3(speed.x, 0f, speed.z)) : isLeaving ? Him.transform.rotation : Way[0].rotation);
        Him.Move(speed, Crew.Now.View.transform.position, isLeaving ? HunterMood.Wanders : HunterMood.Stares);
        if (!isLeaving) return;
        if (!hasLeft && Session.Decides) House.Now.Open(Ring.Hall, DarkDoor, true);
        hasLeft = true;
    }

    Vector3 PlaceAt(float share)
    {
        float left = share * Enumerable.Range(1, Way.Length - 1).Sum(i => Vector3.Distance(Way[i - 1].position, Way[i].position));
        for (int i = 1; i < Way.Length; i++)
        {
            float far = Vector3.Distance(Way[i - 1].position, Way[i].position);
            if (left <= far) return Vector3.Lerp(Way[i - 1].position, Way[i].position, left / far);
            left -= far;
        }
        return Way[Way.Length - 1].position;
    }

    void Watch()
    {
        Vector3 place = Starts[Crew.Now.Me].position, way = Him.transform.position + Vector3.up * EyesHigh - place - Vector3.up * Mine.EyeHeight;
        Mine.Place(place, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg);
        if (!Settings.CalmCamera.IsOn) Crew.Now.View.fieldOfView = Mathf.Lerp(Settings.View.Value, Narrowest, Mathf.SmoothStep(0f, 1f, (since - StareRules.Open) / StareRules.Still));
    }
}
