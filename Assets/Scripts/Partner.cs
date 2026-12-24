using System.Collections.Generic;
using UnityEngine;

// Playing alone: the computer walks the other body, and a key puts you into it.
[DefaultExecutionOrder(-20)]
public class Partner : MonoBehaviour
{
    const float Glide = 0.4f, Crumb = 0.25f, Jump = 1.5f;
    // Measured along the way the other one went. Closer than Near it only starts behind somebody who walks.
    // Pulled this often, it pulls back.
    const int Patience = 3;
    const float Remembers = 5f;
    const float Behind = 1f, Near = 0.95f, Far = 1.25f;
    // Left behind this far for this long, it goes on from closer by where the other one does not look.
    const float Threshold = 1.35f, TooFar = 7f, LostAfter = 2.5f;

    public Player[] Bodies; // the first one is where you start
    public Camera View;
    public Chain Chain;
    public int Me;
    // Where the body of the computer has to be, point by point. Without it, it follows.
    [System.NonSerialized] public List<Vector3> Errand;

    // Low by itself (NoteMate).
    [System.NonSerialized] public bool Ducks;

    readonly List<Vector3> trail = new List<Vector3>();
    readonly List<Player> watching = new List<Player>();
    Door[] doors;
    Vector3 from, last, aside;
    Quaternion fromTurn;
    float gliding = 1f, asideLeft, stuck, rest, lost, turnSpeed, upSpeed, untilLook;
    Vector3 look;
    bool isGoing;
    int tugs;
    float sinceTug, untilRevenge;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void Start()
    {
        // In a narrow corridor nobody may lock somebody else up.
        Physics.IgnoreCollision(Bodies[0].GetComponent<CharacterController>(), Bodies[1].GetComponent<CharacterController>());
        doors = FindObjectsByType<Door>();
        Forget();
        Chain.Tugged += Feel;
    }

    // Looks at who pulled.
    void Feel(Player who)
    {
        if (who != Bodies[Me]) return;
        tugs = sinceTug < Remembers ? tugs + 1 : 1;
        (sinceTug, untilLook, look) = (0f, 1.6f, who.Eye.position);
        if (tugs == Patience) untilRevenge = 0.9f;
    }

    // Looks at what was pointed at.
    public void Glance(Vector3 place) => (untilLook, look) = (3f, place);

    void Revenge(float delta)
    {
        sinceTug += delta;
        if (untilRevenge <= 0f) return;
        untilRevenge -= delta;
        if (untilRevenge > 0f) return;
        tugs = 0;
        Chain.Tug(Bodies[1 - Me]);
    }

    // Taken back from somebody who left: the old trail means nothing.
    void OnEnable() => Forget();

    void Update()
    {
        Player me = Bodies[Me];
        if (me.HasControl && gliding >= 1f && Cursor.lockState == CursorLockMode.Locked && Keys.Down(Do.Body)) Change();
        if (Errand != null) Run(Bodies[Me], Bodies[1 - Me], Time.deltaTime);
        else Walk(Bodies[Me], Bodies[1 - Me], Time.deltaTime);
        Revenge(Time.deltaTime);
    }

    // The camera goes last, when both bodies stand where they stand.
    void LateUpdate()
    {
        if (gliding >= 1f) return;
        gliding = Mathf.Min(1f, gliding + Time.deltaTime / Glide);
        float t = Mathf.SmoothStep(0f, 1f, gliding);
        Transform eye = Bodies[Me].Eye;
        View.transform.SetPositionAndRotation(Vector3.Lerp(from, eye.position, t), Quaternion.Slerp(fromTurn, eye.rotation, t));
    }

    // At once, without gliding. Before the first Update of a scene.
    public void Be(int body)
    {
        (Bodies[Me].HasControl, Me) = (false, body);
        View.transform.SetParent(Bodies[Me].Eye, false);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Forget();
    }

    public void Change()
    {
        Bodies[Me].HasControl = false;
        Bodies[Me].Say("");
        Me = 1 - Me;
        Bodies[Me].HasControl = true;
        (from, fromTurn, gliding) = (View.transform.position, View.transform.rotation, 0f);
        View.transform.SetParent(Bodies[Me].Eye, true);
        Forget();
    }

    void Forget()
    {
        trail.Clear();
        (isGoing, asideLeft, stuck, rest, untilLook) = (false, 0f, 0f, 0f, 0f);
        lost = 0f;
        (tugs, untilRevenge) = (0, 0f);
        last = Bodies[1 - Me].transform.position;
    }

    // Goes where the other one went, so it needs no map of the rooms.
    public void Walk(Player leader, Player body, float delta)
    {
        if (delta <= 0f) return;
        Vector3 me = body.transform.position, ahead = leader.transform.position;
        Remember(ahead);
        Shorten(body, me);
        float gap = Flat(trail[0] - me).magnitude;
        for (int i = 1; i < trail.Count; i++) gap += Vector3.Distance(trail[i - 1], trail[i]);

        lost = gap > TooFar ? lost + delta : 0f;
        if (lost > LostAfter && CatchUp(leader, body)) return;

        Vector3 to = me - ahead, walk = Vector3.zero;
        bool isLevel = Mathf.Abs(to.y) < 1.2f;
        to.y = 0f;
        float leaving = -Vector3.Dot(leader.Speed, to.normalized);
        if (asideLeft <= 0f && isLevel && IsInTheWay(leader, to)) StepAside(leader, body, to);
        asideLeft -= delta;
        rest -= delta;
        if (asideLeft > 0f) walk = aside;
        else if (leader.Speed.magnitude < 0.5f && OutOfDoorway(body, ahead) is Vector3 past) walk = Flat(past - me).normalized * Player.WalkSpeed;
        else
        {
            isGoing = rest <= 0f && gap > (isGoing ? Behind : leaving > 0.5f ? Near : Far);
            if (isGoing) walk = Flat(trail[0] - me).normalized * Mathf.Clamp(leader.Speed.magnitude + (gap - Behind) * 3f, 0.5f, Player.SprintSpeed);
        }
        // Whoever gets nowhere waits a moment before trying again.
        stuck = isGoing && asideLeft <= 0f && Flat(me - last).magnitude < 0.15f * delta ? stuck + delta : 0f;
        last = me;
        if (stuck > 0.8f) (rest, stuck, isGoing) = (1f, 0f, false);
        if (isLevel && to.magnitude < 0.6f) walk += (to.magnitude > 0.01f ? to.normalized : body.transform.right) * (0.6f - to.magnitude) * 4f;

        Turn(leader, body, walk, delta);
        bool isLow = Ducks || leader.Crouched > 0.5f || IsLow(body, me + walk.normalized * 0.4f);
        Vector3 wish = body.transform.InverseTransformDirection(walk);
        bool isSprinting = !isLow && walk.magnitude > Player.WalkSpeed && wish.z > 0f;
        wish /= isLow ? Player.CrouchSpeed : isSprinting ? Player.SprintSpeed : Player.WalkSpeed;
        body.Move(new Vector2(wish.x, wish.z), isSprinting, isLow, delta);
    }

    // The last crumb of the way that the other one cannot see, neither where it is nor where it goes.
    bool CatchUp(Player leader, Player body)
    {
        watching.Clear();
        watching.Add(leader);
        if (Sight.IsSeen(watching, body.transform.position)) return false;
        for (int i = trail.Count - 1; i > 0; i--)
        {
            if (Vector3.Distance(trail[i], leader.transform.position) < 3f || Sight.IsSeen(watching, trail[i])) continue;
            body.Place(trail[i], leader.transform.eulerAngles.y, 0f);
            trail.RemoveRange(0, i);
            (last, lost) = (body.transform.position, 0f);
            return true;
        }
        return false;
    }

    // Somebody on a threshold keeps the door open. When the other one stands still past it, it comes all the way through.
    Vector3? OutOfDoorway(Player body, Vector3 ahead)
    {
        Vector3 me = body.transform.position;
        foreach (Door door in doors)
        {
            Vector3 at = door.transform.InverseTransformPoint(me), other = door.transform.InverseTransformPoint(ahead);
            if (!door.Now.IsOpen || Mathf.Abs(at.y) > 1f || Mathf.Abs(at.x) > door.Opening.x / 2f + 0.3f || Mathf.Abs(at.z) > Threshold) continue;
            float side = Mathf.Sign(other.z);
            foreach (float across in new[] { 0f, 0.8f, -0.8f, 1.4f, -1.4f })
            {
                Vector3 place = door.transform.TransformPoint(across, at.y, side * (Threshold + 0.4f));
                if (Flat(place - ahead).magnitude > 0.75f && IsFree(body, me, place)) return place;
            }
        }
        return null;
    }

    void Run(Player leader, Player body, float delta)
    {
        if (delta <= 0f) return;
        Vector3 me = body.transform.position;
        while (Errand.Count > 0 && Flat(Errand[0] - me).magnitude < 0.15f) Errand.RemoveAt(0);
        Vector3 walk = Errand.Count > 0 ? Flat(Errand[0] - me).normalized * Player.WalkSpeed : Vector3.zero;
        trail.Clear();
        last = me;
        Turn(leader, body, walk, delta);
        bool isLow = IsLow(body, me + walk.normalized * 0.4f);
        Vector3 wish = body.transform.InverseTransformDirection(walk) / Player.WalkSpeed;
        body.Move(new Vector2(wish.x, wish.z), false, isLow, delta);
    }

    void Remember(Vector3 place)
    {
        // The other one was put somewhere else, there is no way to follow.
        if (trail.Count > 0 && Vector3.Distance(trail[trail.Count - 1], place) > Jump) trail.Clear();
        if (trail.Count > 1 && Vector3.Distance(trail[trail.Count - 2], place) < Crumb) trail[trail.Count - 1] = place;
        else trail.Add(place);
    }

    // Straight to the other one when that is possible, otherwise past the crumbs that are reached.
    void Shorten(Player body, Vector3 me)
    {
        if (IsFree(body, me, trail[trail.Count - 1])) trail.RemoveRange(0, trail.Count - 1);
        while (trail.Count > 1 && (Vector3.Distance(me, trail[0]) < 0.2f || IsFree(body, me, trail[1]))) trail.RemoveAt(0);
    }

    // Stairs are walked crumb by crumb.
    static bool IsFree(Player body, Vector3 a, Vector3 b)
    {
        if (Mathf.Abs(a.y - b.y) > 0.3f) return false;
        Vector3 up = Vector3.up * 0.7f, way = Flat(b - a);
        return !Physics.SphereCast(a + up, body.Physique.Radius, way.normalized, out RaycastHit hit, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;
    }

    static bool IsLow(Player body, Vector3 place) => Physics.Raycast(place + Vector3.up * 0.3f, Vector3.up, body.Physique.Tall - 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    static bool IsInTheWay(Player leader, Vector3 to)
    {
        Vector3 speed = leader.Speed;
        if (speed.magnitude < 0.5f || to.magnitude > 1.9f) return false;
        float when = Vector3.Dot(to, speed) / speed.sqrMagnitude;
        return when > 0f && when < 0.9f && (to - speed * when).magnitude < 0.6f;
    }

    void StepAside(Player leader, Player body, Vector3 to)
    {
        Vector3 way = leader.Speed.normalized, across = Vector3.Cross(Vector3.up, way), me = body.transform.position;
        if (Vector3.Dot(to, across) < 0f) across = -across;
        if (!IsFree(body, me, me + across * 0.7f)) across = -across;
        // Between two walls it walks on in front.
        aside = IsFree(body, me, me + across * 0.7f) ? across * 1.9f : way * leader.Speed.magnitude;
        asideLeft = 0.4f;
    }

    // Looks where it goes; standing still, at the other one or at what the other one looks at.
    void Turn(Player leader, Player body, Vector3 walk, float delta)
    {
        untilLook -= delta;
        if (untilLook <= 0f)
        {
            untilLook = Random.Range(2.5f, 6f);
            look = Random.value < 0.4f ? leader.Eye.position : leader.Eye.position + Quaternion.Euler(Random.Range(-8f, 8f), Random.Range(-30f, 30f), 0f) * leader.Eye.forward * 6f;
        }
        Vector3 wanted = asideLeft <= 0f && walk.magnitude > 0.6f ? walk : look - body.Eye.position;
        float turn = body.transform.eulerAngles.y, up = body.State.Up;
        float wantedTurn = Flat(wanted).magnitude < 0.3f ? turn : Mathf.Atan2(wanted.x, wanted.z) * Mathf.Rad2Deg;
        float wantedUp = Mathf.Clamp(Mathf.Atan2(wanted.y, Flat(wanted).magnitude) * Mathf.Rad2Deg, -45f, 35f);
        body.Look(new Vector2(
            Mathf.SmoothDampAngle(turn, wantedTurn, ref turnSpeed, 0.18f, 420f, delta) - turn,
            Mathf.SmoothDamp(up, wantedUp, ref upSpeed, 0.25f, 200f, delta) - up));
    }
}
