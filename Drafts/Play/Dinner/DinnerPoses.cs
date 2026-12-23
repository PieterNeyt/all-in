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
            if (Bodies.Of(i) == DinnerBodies.Pose.Sit) DinnerBodies.PoseSit(walker, player.transform.position - Quaternion.Euler(0f, Bodies.AheadOf(i), 0f) * Vector3.forward * 0.12f, Bodies.AheadOf(i), 0.54f, true);
            if (Bodies.Of(i) == DinnerBodies.Pose.Lie) DinnerBodies.PoseLie(walker, Bodies.HeadOf(i), Bodies.AheadOf(i), player.EyeHeight);
            if (state.Seats[i] >= DinnerState.BedLeft && player.Who == Speaker.Nerd && state.Fetch == 0 && state.Scene != 3) Hug(walker);
        }
        if (Host.gameObject.activeSelf && state.HostSeat >= 0 && !Screen.HasHost) SitHost(state.HostSeat);
        if (state.Crack > 0 && state.Scene < 0) DinnerBodies.PoseLie(Tourist.Walker, TouristPillow.position + Vector3.up * 0.2f, TouristPillow.eulerAngles.y, 1.25f);
        Screen.PoseLast(Host.Walker, Bro.Walker);
    }

    void SitHost(int seat)
    {
        (Vector3 floor, float turn) = Bodies.HostFloor();
        Walker walker = Host.Walker;
        Quaternion head = walker.Head.rotation;
        DinnerBodies.PoseSit(walker, floor, turn, Bodies.SeatOf(seat), false);
        walker.Head.rotation = head;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            walker.Legs[i].End.rotation = FrontDoor;
            // On the table, one on the other.
            walker.Hand(i, walker.Body.position + walker.transform.forward * 0.42f + walker.transform.right * side * 0.05f + Vector3.up * 0.4f, 0.5f);
        }
    }

    void Hug(Walker walker)
    {
        Vector3 chest = (walker.Arms[0].Upper.position + walker.Arms[1].Upper.position) / 2f + walker.transform.forward * 0.24f - walker.transform.up * 0.15f;
        Case.SetPositionAndRotation(chest - walker.transform.up * 0.23f, walker.transform.rotation);
        for (int i = 0; i < 2; i++) walker.Arms[i].Reach(chest + walker.transform.right * (i == 0 ? -0.3f : 0.3f), walker.transform.right * (i == 0 ? -1f : 1f), walker.transform.forward);
    }
}
