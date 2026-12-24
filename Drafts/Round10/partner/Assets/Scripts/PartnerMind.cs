using System;
using UnityEngine;

// What the computer notices, and where it looks: at you, at what you look at, at things by the way, at the host. Head first, then the body.
// Now and then it finds something by itself, goes to stand there and points at it. It never touches anything.
public class PartnerMind
{
    // In seconds.
    const float Freezes = 1.2f, Shies = 5f, Forgets = 12f, Looks = 0.2f;
    const float FindsAfter = 2.2f, FindsAgain = 20f, StaysThere = 4f;
    // From the thing to where it stands, and how far it goes from you for it.
    const float Before = 0.65f, Nearest = 0.6f, Furthest = 1.15f;
    // Degrees. While walking the head does not turn further than the hips follow.
    const float Aside = 50f, Beside = 95f;

    public Curios Curios;

    // Goes and stands here.
    public bool HasPlace => found >= 0;
    public Vector3 Place { get; private set; }
    // As a share of how far it usually stays.
    public float Closeness => shy > 0f ? 0.82f : 1f;
    public bool IsFrozen => frozen > 0f;
    public bool IsScared => shy > 0f;

    // The same evening every time.
    readonly System.Random dice = new System.Random(7);
    bool[] shown = new bool[0];
    Vector3 look;
    int found;
    bool isPointed, isFollowingEyes, isAlert;
    float left, frozen, shy, untilLook, sinceHost, still, untilFind, there, turnSpeed, upSpeed, sinceMet;

    static StoryState Story => NetStage.Now == null || NetStage.Now.Story == null ? null : NetStage.Now.Story.State;

    float Between(float a, float b) => a + (b - a) * (float)dice.NextDouble();
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    public void Forget() => (found, left, frozen, shy, sinceHost, still, untilFind, isAlert) = (-1, 0f, 0f, 0f, Forgets, 0f, FindsAgain / 2f, false);

    public void Look(Vector3 place, float seconds) => (look, left, isFollowingEyes, isAlert) = (place, seconds, false, true);

    public void Startle(Vector3 place)
    {
        Look(place, 1.1f);
        (frozen, shy, found) = (0.35f, Shies, -1);
    }

    // The place cannot be reached.
    public void GiveUp() => (found, untilFind) = (-1, 4f);

    public void Think(Player leader, Player body, PartnerWalk walk, bool isBusy, float delta)
    {
        left -= delta;
        frozen -= delta;
        shy -= delta;
        sinceHost += delta;
        sinceMet += delta;
        untilFind -= delta;
        still = leader.Speed.magnitude > 0.35f ? 0f : still + delta;
        if (left <= 0f) isAlert = false;
        if ((untilLook -= delta) <= 0f)
        {
            untilLook = Looks;
            WatchHost(leader, body);
        }
        if (isBusy || walk.IsLeaving || body.Seated > 0f) found = -1;
        else if (found >= 0) Show(leader, body, delta);
        else if (Curios != null && body.Chain != null && still > FindsAfter && untilFind <= 0f && shy <= 0f) Find(leader.transform.position);
    }

    // Suddenly he stands there. It does not move for a moment, and then it would rather stand closer to you.
    void WatchHost(Player leader, Player body)
    {
        if (Story == null || !Story.IsHostHere) return;
        Vector3 head = Story.HostAt + Vector3.up * 1.6f, eye = body.Eye.position;
        if (Vector3.Angle(body.Eye.forward, head - eye) > Beside && Vector3.Angle(leader.Eye.forward, head - leader.Eye.position) > 35f) return;
        if (Physics.Linecast(eye, head, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController) && (hit.point - head).magnitude > 0.5f) return;
        bool isNew = sinceHost >= Forgets;
        sinceHost = 0f;
        if (!isNew || (head - eye).magnitude < 3f) return;
        Look(head, 2.6f);
        (frozen, shy, found) = (Freezes, Shies + Freezes, -1);
    }

    // Something near that neither of the two has looked at.
    void Find(Vector3 you)
    {
        untilFind = 1f;
        if (shown.Length != Curios.All.Length) shown = new bool[Curios.All.Length];
        float least = float.PositiveInfinity;
        for (int i = 0; i < shown.Length; i++)
        {
            if (shown[i] || Curios.State.Used[i] > 0) continue;
            Vector3 at = Curios.All[i].At.position, way = Flat(you - at);
            if (Mathf.Abs(at.y - you.y - 1f) > 1.3f || way.magnitude > least || way.magnitude < 0.3f) continue;
            Vector3 place = at + way.normalized * Before;
            float far = Flat(place - you).magnitude;
            if (far < Nearest || far > Furthest) continue;
            place.y = you.y;
            (least, found, Place, there, isPointed) = (way.magnitude, i, place, 0f, false);
        }
    }

    void Show(Player leader, Player body, float delta)
    {
        Vector3 at = Curios.All[found].At.position;
        bool isThere = Flat(Place - body.transform.position).magnitude < 0.3f;
        there += delta;
        if (!isThere)
        {
            if (there > 3f) GiveUp();
            return;
        }
        if (!isPointed)
        {
            (isPointed, shown[found], there) = (true, true, 0f);
            Look(at, 1.8f);
            Pointing.Hear(at);
        }
        else if (left <= 0f && there < StaysThere)
        {
            // Did you see it?
            bool isAtYou = (look - at).sqrMagnitude < 0.01f;
            Look(isAtYou ? leader.Eye.position : at, isAtYou ? 1.1f : 1.4f);
        }
        if (there > StaysThere) (found, untilFind) = (-1, FindsAgain * Between(0.8f, 1.6f));
    }

    // ---- The head

    public void Turn(Player leader, Player body, Vector3 way, float delta)
    {
        float pace = way.magnitude;
        bool isWalking = pace > 0.6f;
        if (left <= 0f) Choose(leader, body, isWalking);
        if (isFollowingEyes) look = leader.Eye.position;
        float turn = body.transform.eulerAngles.y, up = body.State.Up, ahead = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        Vector3 to = look - body.Eye.position;
        float far = Flat(to).magnitude, wanted = far < 0.3f ? turn : Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, wantedUp = Mathf.Clamp(Mathf.Atan2(to.y, far) * Mathf.Rad2Deg, -40f, 30f);
        if (isWalking)
        {
            // Whoever runs looks where he runs.
            float off = Mathf.DeltaAngle(ahead, wanted), most = pace > Player.WalkSpeed * 1.2f ? Aside / 2f : Aside;
            // Not over the shoulder all the time: what is behind it does not count.
            if (Mathf.Abs(off) > 120f && !isAlert) (off, wantedUp) = (0f, -6f);
            wanted = ahead + Mathf.Clamp(off, -most, most);
        }
        (float soft, float fast) = isAlert ? (0.12f, 520f) : isWalking ? (0.2f, 230f) : (0.32f, 170f);
        // It cannot run backwards.
        if (isWalking && Mathf.Abs(Mathf.DeltaAngle(turn, ahead)) > 80f && pace > Player.WalkSpeed) (soft, fast) = (0.1f, 520f);
        body.Look(new Vector2(
            Mathf.SmoothDampAngle(turn, wanted, ref turnSpeed, soft, fast, delta) - turn,
            Mathf.SmoothDamp(up, wantedUp, ref upSpeed, 0.25f, 150f, delta) - up));
    }

    void Choose(Player leader, Player body, bool isWalking)
    {
        isFollowingEyes = false;
        Vector3 eye = body.Eye.position;
        float chance = (float)dice.NextDouble();
        // He is still there. Better keep an eye on him.
        if (sinceHost < 1f && chance < 0.45f) (look, left) = (Story.HostAt + Vector3.up * 1.6f, Between(1.2f, 2.5f));
        else if (isWalking)
        {
            if (chance < 0.2f) (isFollowingEyes, left) = (true, Between(0.7f, 1.2f));
            else if (chance < 0.45f) (look, left) = (AtWhatYouSee(leader), Between(0.8f, 1.6f));
            else (look, left) = (eye + Quaternion.Euler(Between(0f, 10f), body.transform.eulerAngles.y + Between(-35f, 35f), 0f) * Vector3.forward * 5f, Between(1.2f, 3f));
        }
        // You look at it, so it looks back.
        else if (sinceMet > 6f && Vector3.Angle(leader.Eye.forward, eye - leader.Eye.position) < 20f) (isFollowingEyes, left, sinceMet) = (true, Between(1.2f, 2.2f), 0f);
        else if (chance < 0.4f) (look, left) = (AtWhatYouSee(leader), Between(2f, 4f));
        else if (chance < 0.5f) (isFollowingEyes, left) = (true, Between(1f, 1.6f));
        else (look, left) = (eye + Quaternion.Euler(Between(-12f, 22f), body.transform.eulerAngles.y + Between(-75f, 75f), 0f) * Vector3.forward * 4f, Between(1.8f, 4.5f));
    }

    static Vector3 AtWhatYouSee(Player leader)
    {
        Transform eye = leader.Eye;
        return Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.point : eye.position + eye.forward * 12f;
    }
}
