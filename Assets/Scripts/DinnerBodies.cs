using System;
using UnityEngine;

// Puts everybody who does not walk where they belong: on a chair, on a bed, on their back through the corridor. On every computer from the State alone.
// Each computer moves the bodies it owns; the others only get the pose. Before the players move.
[DefaultExecutionOrder(-25)]
public class DinnerBodies : MonoBehaviour
{
    public enum Pose { Walk, Sit, Lie }

    const float Aside = 2.55f, OnBed = 0.34f;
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
                Lay(i, head, turn, angle, !wasCarried || State.Fetch == 3);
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

    public (Vector3 eye, float turn, float up) OnChair(int body, int seat)
    {
        Vector3 eye = Seating.EyeOf(Stage.Chain.Bodies[body].Gait.Walker, SeatKind.Dining);
        return (Chairs[seat].position + Chairs[seat].forward * eye.z + Vector3.up * eye.y, Chairs[seat].eulerAngles.y, -8f);
    }

    void Sit(int body, Transform chair, bool isNew)
    {
        Player player = Stage.Bodies[body];
        poses[body] = Pose.Sit;
        Vector3 eye = Seating.EyeOf(Stage.Chain.Bodies[body].Gait.Walker, SeatKind.Dining);
        player.Seated = eye.y;
        (ahead[body], up[body]) = (chair.eulerAngles.y, -8f);
        if (isNew && IsOurs(body)) player.Place(chair.position + chair.forward * eye.z, ahead[body], up[body]);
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

    static readonly Seating.Shape shape = new Seating.Shape();

    // Look is where they look, bite is as in Seating.
    public static void PoseSit(Walker walker, SeatKind kind, Vector3 floor, float turn, Vector2 look, float bite)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        walker.transform.SetPositionAndRotation(floor, heading);
        Seating.Work(shape, walker, kind, floor, heading, look, Time.time, bite);
        shape.Put(walker);
    }

    // On the back, the feet to where the eyes look.
    public static void PoseLie(Walker walker, Vector3 head, float turn, float tall)
    {
        Quaternion heading = Quaternion.Euler(0f, turn, 0f);
        walker.transform.SetPositionAndRotation(head + heading * Vector3.forward * tall + Vector3.down * 0.12f, heading * Quaternion.Euler(-90f, 0f, 0f));
    }

    public (Vector3 place, float turn) HostFloor() => (Flat(HostChair.position), HostChair.eulerAngles.y);

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
