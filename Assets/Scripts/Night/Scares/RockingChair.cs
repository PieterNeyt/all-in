using System;
using UnityEngine;

[Serializable]
public class RockerState
{
    public bool Rocks;
    public float Turn;
}

[Serializable]
public struct RockerAsk { }

// The chair in the cellar rocks as long as nobody looks at it, and when it was alone for a while it has turned to you.
[DefaultExecutionOrder(27)]
public class RockingChair : Post<RockerState, RockerAsk>
{
    // Seconds, degrees, how fast it goes, and how fast that begins and ends.
    const float TurnsAfter = 9f, Degrees = 8f, Pace = 2.3f, Starts = 0.4f, Stops = 7f;

    public int Number;
    // Its middle is that of the circle it rocks on. In the room itself.
    public Transform Chair;

    float alone, much, time;
    bool wasBack;

    protected override string Line => "rocking chair";

    void Awake() => State.Turn = Chair.localEulerAngles.y;

    protected override void Judge(RockerAsk ask, int body) { }

    void Decide(float delta)
    {
        int nearest = -1;
        float least = float.PositiveInfinity;
        foreach (int body in Crew.Now.Playing)
        {
            if (Crew.Now.IsGone(body) || Crew.Now.At(body).Room != Number) continue;
            float far = (Crew.Now.At(body).At - Chair.localPosition).sqrMagnitude;
            if (far < least) (nearest, least) = (body, far);
        }
        bool rocks = nearest >= 0 && ChoreKit.IsUnseenByAll(Number, Chair.position);
        if (rocks != State.Rocks)
        {
            State.Rocks = rocks;
            Changed();
        }
        alone = rocks ? alone + delta : 0f;
        if (alone < TurnsAfter) return;
        alone = 0f;
        Vector3 way = Crew.Now.At(nearest).At - Chair.localPosition;
        State.Turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        Changed();
    }

    protected override void Update()
    {
        float delta = Time.deltaTime;
        if (Decides) Decide(delta);
        base.Update();
        if (!House.Now.IsPlaced(Number)) return;
        much = Mathf.MoveTowards(much, State.Rocks ? 1f : 0f, (State.Rocks ? Starts : Stops) * delta);
        if (State.Rocks) time += delta * Pace;
        float sway = Mathf.Sin(time);
        Chair.localRotation = Quaternion.Euler(0f, State.Turn, 0f) * Quaternion.Euler(Degrees * much * sway, 0f, 0f);
        bool isBack = sway < 0f;
        if (isBack != wasBack && State.Rocks && much > 0.3f) Mixer.Here.Play("Rope creaks", Chair.position + Vector3.down, 0.35f * much).pitch = isBack ? 0.7f : 0.8f;
        wasBack = isBack;
    }
}
