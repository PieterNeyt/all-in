using System.Collections.Generic;
using UnityEngine;

// Playing alone: the computer walks the other body, and a key puts you into it. Where it goes is in PartnerWalk, what it notices in PartnerMind.
[DefaultExecutionOrder(-20)]
public class Partner : MonoBehaviour
{
    const float Glide = 0.4f, Turned = 0.35f;
    // Pulled this often, it pulls back.
    const int Patience = 3;
    const float Remembers = 5f;

    public Player[] Bodies; // the first one is where you start
    public Camera View;
    public Chain Chain;
    public int Me;
    // Where the body of the computer has to be, point by point. Without it, it follows.
    [System.NonSerialized] public List<Vector3> Errand;

    readonly PartnerWalk walk = new PartnerWalk();
    readonly PartnerMind mind = new PartnerMind();
    Vector3 from;
    Quaternion fromTurn;
    float gliding = 1f, ducking;
    int tugs;
    float sinceTug, untilRevenge;

    void Start()
    {
        // In a narrow corridor nobody may lock somebody else up.
        Physics.IgnoreCollision(Bodies[0].GetComponent<CharacterController>(), Bodies[1].GetComponent<CharacterController>());
        walk.Doors = FindObjectsByType<Door>();
        mind.Curios = FindAnyObjectByType<Curios>();
        Forget();
        Chain.Tugged += Feel;
    }

    // Looks at who pulled.
    void Feel(Player who)
    {
        if (who != Bodies[Me]) return;
        tugs = sinceTug < Remembers ? tugs + 1 : 1;
        sinceTug = 0f;
        mind.Look(who.Eye.position, 1.6f);
        if (tugs == Patience) untilRevenge = 0.9f;
    }

    // Looks at what was pointed at.
    public void Glance(Vector3 place) => mind.Look(place, 3f);

    // Something bangs or drags there: it starts, and stays close to you for a while.
    public void Startle(Vector3 place) => mind.Startle(place);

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
        if (Time.deltaTime > 0f) Live(Bodies[Me], Bodies[1 - Me], Time.deltaTime);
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
        // Only the computer may be faster than anybody can.
        Bodies[Me].Haste = 1f;
        (tugs, untilRevenge) = (0, 0f);
        walk.Forget(Bodies[1 - Me]);
        mind.Forget();
    }

    void Live(Player leader, Player body, float delta)
    {
        mind.Think(leader, body, walk, Errand != null, delta);
        // On a chair or on their back somebody else decides where it is.
        Vector3 way = body.Seated > 0f ? Vector3.zero : Errand != null ? walk.Along(Errand, body, delta) : walk.With(leader, body, mind, delta);
        if (walk.IsPlaced) return;
        mind.Turn(leader, body, way, delta);

        // The leader ducks for a moment more often than there is something to duck for.
        ducking = Errand == null && leader.Crouched > 0.5f ? ducking + delta : 0f;
        bool isLow = ducking > Turned || PartnerWalk.IsLow(body, body.transform.position + way.normalized * 0.4f);
        Vector3 wish = body.transform.InverseTransformDirection(way);
        bool isSprinting = !isLow && way.magnitude > Player.WalkSpeed && wish.z > 0f;
        // Falling behind is worse than running a little faster than anybody can.
        body.Haste = way.magnitude > Player.SprintSpeed ? way.magnitude / Player.SprintSpeed : 1f;
        wish /= isLow ? Player.CrouchSpeed : isSprinting ? Player.SprintSpeed : Player.WalkSpeed;
        body.Move(new Vector2(wish.x, wish.z), isSprinting, isLow, delta);
    }
}
