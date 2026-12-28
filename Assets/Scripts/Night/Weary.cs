using UnityEngine;

// The door is shut and they have the night in their legs. Others see it on a body that stands still; one step and it is gone. Your own eyes and hands are left alone.
// After Gait and TiedPoses, that place the body again every frame.
[DefaultExecutionOrder(33)]
public class Weary : MonoBehaviour
{
    const float Lasts = 75f, Settles = 1.2f, Begins = 1.1f, Ends = 5f, StillBelow = 0.05f, BedNear = 0.6f, LooksFar = 6f, Every = 7f, Holds = 1.9f;

    public Walker[] Walkers;
    // The bed in the bedroom: half of its width, from where to where one sits on its side, and how high.
    public float EdgeX, EdgeFrom, EdgeTo, EdgeHigh;

    readonly float[] still = new float[Crew.Most], much = new float[Crew.Most];
    readonly WearyPose.Kind[] kinds = new WearyPose.Kind[Crew.Most];
    NightPhase before;
    float since = float.PositiveInfinity;

    void LateUpdate()
    {
        NightPhase now = Night.Now.State.Phase;
        if (now != before && now == NightPhase.Home) since = before is NightPhase.Out or NightPhase.Demon ? 0f : float.PositiveInfinity;
        before = now;
        if (since > Lasts || now != NightPhase.Home) return;
        since += Time.deltaTime;
        float tired = Mathf.Clamp01((Lasts - since) / 12f);
        for (int body = 0; body < Crew.Most; body++) if (body != Crew.Now.Me) Show(body, tired);
    }

    void Show(int body, float tired)
    {
        Player who = Crew.Now.Bodies[body];
        if (!who.gameObject.activeSelf || !Crew.Now.IsPlaying(body))
        {
            still[body] = much[body] = 0f;
            return;
        }
        BodyState state = Crew.Now.StateOf(body);
        bool isStill = state.Wish.sqrMagnitude < 0.01f && who.Speed.magnitude < StillBelow && !state.InAir && !state.Works && state.Crouched < 0.1f && who.Seated == 0f && Bags.Now.Held(body) == Good.None && tired > 0f;
        still[body] = isStill ? still[body] + Time.deltaTime : 0f;
        if (much[body] == 0f && still[body] > Settles) kinds[body] = KindOf(body, who.transform.position);
        much[body] = still[body] > Settles ? Mathf.MoveTowards(much[body], 1f, Time.deltaTime / Begins) : Mathf.MoveTowards(much[body], 0f, Time.deltaTime * Ends);
        if (much[body] == 0f) return;
        Walker walker = Walkers[body];
        WearyPose.Show(walker, kinds[body], Mathf.SmoothStep(0f, 1f, much[body]), since, body, kinds[body] == WearyPose.Kind.Sits ? Seat(who.transform.position) : default);
        LookUp(body, walker);
        Mixer.Here.Keep("Breath scared", walker.Head, 0.16f * much[body] * tired, WearyPose.PitchOf(body));
    }

    WearyPose.Kind KindOf(int body, Vector3 place) =>
        IsByBed(place) ? WearyPose.Kind.Sits : NightRules.Has(Night.Now.State.Caught, body) ? WearyPose.Kind.Rubs : WearyPose.Kind.Leans;

    Vector3 InRoom(Vector3 place) => House.Now.Rooms[Night.Now.Bedroom].transform.InverseTransformPoint(place);

    bool IsByBed(Vector3 place)
    {
        Vector3 at = InRoom(place);
        float aside = Mathf.Abs(at.x) - EdgeX;
        return aside > 0f && aside < BedNear && at.z > EdgeFrom && at.z < EdgeTo;
    }

    // Where he sits: on the edge that he stands at, with his back to the bed.
    Pose Seat(Vector3 place)
    {
        Transform room = House.Now.Rooms[Night.Now.Bedroom].transform;
        Vector3 at = InRoom(place);
        float side = Mathf.Sign(at.x);
        return new Pose(room.TransformPoint(new Vector3(side * EdgeX, EdgeHigh, at.z)), room.rotation * Quaternion.LookRotation(Vector3.right * side));
    }

    // Now and then to the friend who is nearest: still there, all of us.
    void LookUp(int body, Walker walker)
    {
        float turn = Mathf.Repeat(since + body * 1.7f, Every);
        if (since < 4f || turn > Holds) return;
        Transform nearest = null;
        float least = LooksFar;
        foreach (int other in Crew.Now.Playing)
        {
            if (other == body || Night.Now.IsDead(other)) continue;
            Transform eye = other == Crew.Now.Me ? Crew.Now.View.transform : Walkers[other].Head;
            float far = (eye.position - walker.Head.position).magnitude;
            if (far < least) (nearest, least) = (eye, far);
        }
        if (nearest != null) WearyPose.LookAt(walker, nearest.position, much[body] * Mathf.Sin(Mathf.Clamp01(turn / Holds) * Mathf.PI));
    }
}
