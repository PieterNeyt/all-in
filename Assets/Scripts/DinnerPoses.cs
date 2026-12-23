using UnityEngine;

// The last word about how everybody sits, lies and holds their hands. After Gait, HostActor, Voice and NpcBody.
[DefaultExecutionOrder(32)]
public class DinnerPoses : MonoBehaviour
{
    // His shoes, whatever he looks at.
    static readonly Quaternion FrontDoor = Quaternion.Euler(0f, 180f, 0f);

    public DinnerTable Table;
    public DinnerBodies Bodies;
    public DinnerScreen Screen;
    public Gait Host, Tourist, Bro;
    public Transform TouristPillow;
    // The suitcase that the nerd takes to bed.
    public Transform Case;

    const float BiteTime = 1.8f;

    readonly int[] bites = new int[2];
    readonly float[] eaten = { 1f, 1f };
    Vector3 casePlace;
    Quaternion caseTurn;

    void Awake() => (casePlace, caseTurn) = (Case.position, Case.rotation);

    void LateUpdate()
    {
        DinnerState state = Table.State;
        Case.SetPositionAndRotation(casePlace, caseTurn);
        for (int i = 0; i < 2; i++)
        {
            Player player = NetStage.Now.Bodies[i];
            Walker walker = NetStage.Now.Chain.Bodies[i].Gait.Walker;
            eaten[i] = state.Bites[i] > bites[i] ? 0f : Mathf.Min(1f, eaten[i] + Time.deltaTime / BiteTime);
            bites[i] = state.Bites[i];
            // Whoever stood up after Bodies looked is still sitting there for a frame, without a chair.
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit && state.Seats[i] >= 0) SitDown(walker, player, state.Seats[i], Bodies.AheadOf(i));
            // On the way up to the chair the body is there already, otherwise the own jersey fills the picture.
            if (state.Fetch == 3) SitDown(walker, player, i == 0 ? DinnerRules.PlateOfBig : DinnerRules.PlateOfNerd, Bodies.AheadOf(i));
            else if (Bodies.Of(i) == DinnerBodies.Pose.Lie) DinnerBodies.PoseLie(walker, Bodies.HeadOf(i), Bodies.AheadOf(i), player.EyeHeight);
            if (state.Seats[i] >= DinnerState.BedLeft && player.Who == Speaker.Nerd && state.Fetch == 0 && state.Scene != 3) Hug(walker);
        }
        if (Host.gameObject.activeSelf && state.HostSeat >= 0 && !Screen.HasHost) SitHost();
        if (state.Crack > 0 && state.Scene < 0) DinnerBodies.PoseLie(Tourist.Walker, TouristPillow.position + Vector3.up * 0.2f, TouristPillow.eulerAngles.y, 1.25f);
        Screen.PoseLast(Host.Walker, Bro.Walker);
    }

    void SitDown(Walker walker, Player player, int seat, float ahead)
    {
        int meal = DinnerRules.MealAt(seat);
        BodyState now = player.State;
        DinnerBodies.PoseSit(walker, SeatKind.Dining, Bodies.Chairs[seat].position, ahead, new Vector2(Mathf.DeltaAngle(ahead, now.Turn), now.Up), meal >= 0 && eaten[meal] < 1f ? eaten[meal] : -1f);
    }

    void SitHost()
    {
        (Vector3 floor, float turn) = Bodies.HostFloor();
        Walker walker = Host.Walker;
        DinnerBodies.PoseSit(walker, SeatKind.Throne, floor, turn, Seating.LookOf(walker, turn), -1f);
        for (int i = 0; i < 2; i++) walker.Legs[i].End.rotation = FrontDoor;
    }

    void Hug(Walker walker)
    {
        Vector3 chest = (walker.Arms[0].Upper.position + walker.Arms[1].Upper.position) / 2f + walker.transform.forward * 0.24f - walker.transform.up * 0.15f;
        Case.SetPositionAndRotation(chest - walker.transform.up * 0.23f, walker.transform.rotation);
        for (int i = 0; i < 2; i++) walker.Arms[i].Reach(chest + walker.transform.right * (i == 0 ? -0.3f : 0.3f), walker.transform.right * (i == 0 ? -1f : 1f), walker.transform.forward);
    }
}
