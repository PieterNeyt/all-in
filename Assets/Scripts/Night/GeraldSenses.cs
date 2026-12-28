using UnityEngine;

// What Gerald notices: who comes near, who talks, who looks at his goods, and the demon. Only on this screen: he looks at whom you see him look at.
[DefaultExecutionOrder(20)]
public class GeraldSenses : MonoBehaviour
{
    // Metres from the bars, and how much further away before somebody has left again.
    const float Close = 2.3f, Leaves = 0.5f, Nearer = 1.6f;
    // Seconds: how long he looks up from his work, and how long before he lifts his hat.
    const float Attends = 7f, GreetsAfter = 0.7f, MarksAfter = 0.35f;
    const float Loud = 0.12f, OutOfSight = 78f;

    public GeraldMoves Moves;

    int whom = -1, greeted;
    float near, attends, marked;
    NightPhase phase;

    public static double Clock => Session.IsTogether ? Session.Now.Manager.ServerTime.Time : Time.timeAsDouble;

    void Start() => phase = Night.Now.State.Phase;

    void Update()
    {
        NightState night = Night.Now.State;
        if (night.Phase != phase)
        {
            // The door goes open, and they go.
            if (night.Phase == NightPhase.Out) Moves.Wave();
            if (night.Phase == NightPhase.Home) greeted = 0;
            phase = night.Phase;
        }
        HunterState hunter = Hunter.Now.State;
        // In his last film he is always seen, is afraid of nobody and looks at you.
        bool isTurning = LastDay.Now.Is(EndStage.Turning);
        Moves.IsInDanger = !isTurning && hunter.Mood != HunterMood.Away && hunter.At.Room == NightRing.Hall && night.Phase != NightPhase.Home;
        float delta = Time.deltaTime;
        Notice(delta);
        Transform view = Crew.Now.View.transform;
        bool isSeen = isTurning || House.Now.Here == Night.Now.Bedroom && !Passage.IsShut && Vector3.Angle(view.forward, transform.TransformPoint(0f, 1.5f, 0f) - view.position) < OutOfSight;
        if (isSeen) Moves.Step(delta, Clock, isTurning ? view.position : whom < 0 ? null : Crew.Now.Bodies[whom].Eye.position);
        else Moves.Pass(delta);
    }

    void Notice(float delta)
    {
        // Whoever is nearest, but rather the one who talks, and not back and forth.
        int best = -1;
        float least = 99f, far = 99f;
        bool isTalking = false;
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsDead(body) || Crew.Now.At(body).Room != Night.Now.Bedroom) continue;
            float away = Vector3.ProjectOnPlane(Crew.Now.Bodies[body].transform.position - transform.position, Vector3.up).magnitude, counts = away - (body == whom ? 0.4f : 0f);
            bool talks = Crew.Now.Loudness(body) > Loud;
            if (talks) counts -= Nearer;
            if (counts >= least) continue;
            (best, least, far, isTalking) = (body, counts, away, talks);
        }
        bool isOther = best != whom, isNear = far < Close + (Moves.IsNear ? Leaves : 0f);
        whom = best;
        if (isNear && (isOther || !Moves.IsNear) || isTalking && isNear) attends = Attends;
        near = isNear && !isOther ? near + delta : 0f;
        (Moves.IsNear, Moves.IsTalkedTo) = (isNear, isTalking && isNear);
        attends -= delta;
        Moves.IsAttending = isNear && attends > 0f;
        if (near > GreetsAfter && (greeted & 1 << best) == 0 && !Moves.IsHushed && !Moves.IsDucked)
        {
            greeted |= 1 << best;
            Moves.Greet();
        }
        Mark(delta);
    }

    // What you look at on his plank.
    void Mark(float delta)
    {
        Transform view = Crew.Now.View.transform;
        Vector3 from = transform.InverseTransformPoint(view.position), way = transform.InverseTransformDirection(view.forward);
        float along = way.y < -0.05f ? (GeraldPlace.Plank + 0.05f - from.y) / way.y : -1f;
        Vector3 place = from + way * along;
        bool isOnPlank = along > 0f && along < 2.2f && place.z > 0f && place.z < 0.5f && Mathf.Abs(place.x) < 0.66f;
        marked = isOnPlank ? marked + delta : 0f;
        if (marked > MarksAfter) Moves.LooksAt(transform.TransformPoint(place));
    }
}
