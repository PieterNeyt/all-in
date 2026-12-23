using System;
using UnityEngine;

// Puts everybody who does not walk where they belong: on a chair, on a bed, on their back through the corridor. On every computer from the State alone.
// Each computer moves the bodies it owns; the others only get the pose. Before the players move.
[DefaultExecutionOrder(-25)]
public class DinnerBodies : MonoBehaviour
{
    public enum Pose { Walk, Sit, Lie }

    const float ChairSeat = 0.54f, HostSeat = 0.62f, Torso = 0.79f, Hips = 0.12f, Sole = 0.085f, Aside = 2.55f, OnBed = 0.34f;
    // How far you can look around on a chair and on your back.
    const float ChairAside = 125f, BackAside = 38f, BackUp = 24f;

    public DinnerTable Table;
    public DinnerScreen Screen;
    public Transform[] Chairs;
    public Transform HostChair;
    // The pillow, looking at the feet: left and right.
    public Transform[] Pillows;

    readonly Pose[] poses = new Pose[2];
    readonly int[] seats = { DinnerState.Standing, DinnerState.Standing };
    readonly Vector3[] heads = new Vector3[2];
    readonly float[] ahead = new float[2], up = new float[2];
    bool wasCarried;

    DinnerState State => Table.State;
    static NetStage Stage => NetStage.Now;

    static bool IsOurs(int body) => Stage.Bodies[body] == Stage.Me || Stage.Partner.enabled;

    public Pose Of(int body) => poses[body];
    public Vector3 HeadOf(int body) => heads[body];
    public float AheadOf(int body) => ahead[body];

    void Update()
    {
        bool isCarried = Screen.IsCarried;
        for (int i = 0; i < 2; i++)
        {
            Player player = Stage.Bodies[i];
            int seat = State.Seats[i];
            player.Heavy = State.Weary;
            if (isCarried)
            {
                (Vector3 head, float turn, float angle) = Screen.Carried(i);
                Lay(i, head, turn, angle, !wasCarried);
            }
            else if (seat >= DinnerState.BedLeft)
            {
                Transform pillow = Pillows[seat - DinnerState.BedLeft];
                Lay(i, pillow.position + Vector3.up * OnBed, pillow.eulerAngles.y, 22f, seats[i] != seat || wasCarried);
            }
            else if (seat >= 0) Sit(i, Chairs[seat], seats[i] != seat || wasCarried);
            else if (poses[i] != Pose.Walk) GetUp(i);
            seats[i] = seat;
        }
        wasCarried = isCarried;
    }

    void Sit(int body, Transform chair, bool isNew)
    {
        Player player = Stage.Bodies[body];
        poses[body] = Pose.Sit;
        player.Seated = ChairSeat + Torso * player.Physique.Tall / 1.95f;
        (ahead[body], up[body]) = (chair.eulerAngles.y, -8f);
        if (isNew && IsOurs(body)) player.Place(chair.position, ahead[body], up[body]);
    }

    // The head stays where it is told; the player looks around from there.
    void Lay(int body, Vector3 head, float turn, float angle, bool isNew)
    {
        Player player = Stage.Bodies[body];
        poses[body] = Pose.Lie;
        player.Seated = 0.3f;
        (heads[body], ahead[body], up[body]) = (head, turn, angle);
        if (!IsOurs(body)) return;
        BodyState now = player.State;
        player.Place(head - Vector3.up * player.Seated, isNew ? turn : now.Turn, isNew ? angle : now.Up);
    }

    // Beside the chair, on the side without a table.
    void GetUp(int body)
    {
        Player player = Stage.Bodies[body];
        player.Seated = 0f;
        if (IsOurs(body))
        {
            if (seats[body] >= DinnerState.BedLeft) player.Place(Pillows[seats[body] - DinnerState.BedLeft].position + Pillows[0].forward * 3f + Vector3.down * 0.85f, ahead[body], 0f);
            else if (seats[body] >= 0) player.Place(new Vector3(DinnerRules.Side(seats[body]) * Aside, 0f, Chairs[seats[body]].position.z), ahead[body], 0f);
        }
        poses[body] = Pose.Walk;
    }

    void LateUpdate()
    {
        for (int i = 0; i < 2; i++) if (poses[i] != Pose.Walk && IsOurs(i)) Hold(Stage.Bodies[i], i);
    }

    // The neck only goes so far.
    void Hold(Player player, int body)
    {
        bool isLying = poses[body] == Pose.Lie;
        float most = isLying ? BackAside : ChairAside, aside = Mathf.DeltaAngle(ahead[body], player.transform.eulerAngles.y), high = player.State.Up;
        float over = aside - Mathf.Clamp(aside, -most, most), above = isLying ? high - Mathf.Clamp(high, up[body] - BackUp, up[body] + BackUp) : 0f;
        if (over != 0f || above != 0f) player.Look(new Vector2(-over, -above));
    }

    public static void PoseSit(Walker walker, Vector3 floor, float turn, float seat, bool hasHands)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        Vector3 forward = heading * Vector3.forward, right = heading * Vector3.right;
        walker.transform.SetPositionAndRotation(floor, heading);
        walker.Body.position = floor + Vector3.up * (seat + Hips);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            walker.Legs[i].Reach(floor + forward * 0.42f + right * (walker.Apart(i) + side * 0.03f) + Vector3.up * Sole, forward + Vector3.up, forward);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(0f, side * 8f, 0f);
            if (!hasHands) continue;
            Vector3 knee = walker.Legs[i].Lower.position + Vector3.up * 0.09f - forward * 0.05f;
            walker.Arms[i].Reach(knee, right * side - forward * 0.4f, forward);
        }
    }

    // On the back, the feet to where the eyes look.
    public static void PoseLie(Walker walker, Vector3 head, float turn, float tall)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        walker.transform.SetPositionAndRotation(head + heading * Vector3.forward * tall + Vector3.down * 0.12f, heading * Quaternion.Euler(-90f, 0f, 0f));
    }

    public (Vector3 place, float turn) HostFloor()
    {
        if (State.HostSeat == DinnerState.HeadOfTable) return (Flat(HostChair.position), HostChair.eulerAngles.y);
        return (Flat(Chairs[State.HostSeat].position), Chairs[State.HostSeat].eulerAngles.y);
    }

    public float SeatOf(int seat) => seat == DinnerState.HeadOfTable ? HostSeat : ChairSeat;

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
