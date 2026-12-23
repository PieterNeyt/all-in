using System;
using UnityEngine;

// Does the other half when somebody plays alone. For as long as it has something to do, Partner lets go of the body.
[DefaultExecutionOrder(-15)]
public class ComputerBody : MonoBehaviour
{
    const float Waits = 1.6f, Near = 0.45f, Lost = 12f, GetsIn = 3f;

    public EscapeGame Game;
    // Where it stands for its half: at the bolts, at the wheel, at the gate.
    public Transform[] Bolts;
    public Transform Wheel, Gate;

    float waited, walking;
    EscapeErrand doing;
    int played = -1;

    static NetStage Stage => NetStage.Now;

    // Nobody sits behind the other body, here or on another computer.
    public static bool IsHere => Session.Decides && Stage.Other.GetComponent<RemoteBody>() == null;

    void Update()
    {
        if (!IsHere)
        {
            doing = EscapeErrand.Follow;
            return;
        }
        Player body = Stage.Other;
        int which = Array.IndexOf(Stage.Bodies, body);
        EscapeState now = Game.State;
        EscapeErrand next = Game.Rules.For(which);
        // Also after a change of body, so that the camera gets there first.
        if (next != doing || which != played) (doing, played, waited, walking) = (next, which, 0f, 0f);
        if (next != EscapeErrand.Sit && now.Seats[which] >= 0) Game.WishFor(which, EscapeWish.Stand);
        bool holdsRight = next == EscapeErrand.Wheel && now.Grips[which] == EscapeGrip.WheelRight || next == EscapeErrand.Gate && now.Grips[which] == EscapeGrip.Gate;
        if (now.Grips[which] != EscapeGrip.None && !holdsRight) Game.WishFor(which, EscapeWish.LetGo);
        waited += Time.deltaTime;
        bool isBusy = next != EscapeErrand.Follow && waited > Waits;
        Stage.Partner.enabled = !isBusy;
        if (!isBusy || now.Passing == which || now.Seats[which] >= 0) return;

        switch (next)
        {
            case EscapeErrand.Slide:
                int bolt = Game.Rules.CanSlide(which, EscapeRules.HighBolt) ? EscapeRules.HighBolt : EscapeRules.LowBolt;
                if (Goes(body, Bolts[bolt])) Game.WishFor(which, EscapeWish.Slide, bolt);
                break;
            case EscapeErrand.Pass:
                if (Goes(body, now.IsOut[which] ? Game.Outside : Game.Inside)) Game.WishFor(which, EscapeWish.Pass);
                break;
            case EscapeErrand.Wheel:
                if (Goes(body, Wheel) && !holdsRight) Game.WishFor(which, EscapeWish.Hold, (int)EscapeGrip.WheelRight);
                break;
            case EscapeErrand.Gate:
                if (Goes(body, Gate) && !holdsRight) Game.WishFor(which, EscapeWish.Hold, (int)EscapeGrip.Gate);
                break;
            case EscapeErrand.Sit:
                int seat = now.Step == EscapeStep.Breakfast ? 1 - now.Seats[1 - which] : which;
                if (Goes(body, Game.SeatOf(which, seat).Eye)) Game.WishFor(which, EscapeWish.Sit, seat);
                break;
        }
    }

    // Straight there. When something is in the way it is simply there after a while, but never while you look.
    bool Goes(Player body, Transform place)
    {
        Vector3 to = place.position - body.transform.position;
        to.y = 0f;
        float near = doing == EscapeErrand.Sit ? 1.3f : Near;
        walking += Time.deltaTime;
        float turn = body.transform.eulerAngles.y, wanted = to.magnitude > near ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : place.eulerAngles.y;
        body.Look(new Vector2(Mathf.DeltaAngle(turn, wanted) * (1f - Mathf.Exp(-6f * Time.deltaTime)), -body.State.Up * 3f * Time.deltaTime));
        if (to.magnitude <= near)
        {
            body.Move(Vector2.zero, false, false, Time.deltaTime);
            return true;
        }
        Vector3 steer = body.transform.InverseTransformDirection(to.normalized);
        body.Move(new Vector2(steer.x, steer.z), false, false, Time.deltaTime);
        if (walking < (doing == EscapeErrand.Sit ? GetsIn : Lost) || doing != EscapeErrand.Sit && Sight.Sees(Stage.Me.Eye, body.transform.position)) return false;
        if (doing != EscapeErrand.Sit) body.Place(place.position, place.eulerAngles.y, 0f);
        return true;
    }
}
