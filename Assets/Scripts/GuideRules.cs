using UnityEngine;

// How a room of the castle looks to the two on the plan of the host.
public enum RoomLook { Unseen, Seen, Friends, Dining }

// What is on the plan of the host, and where. No scene, so it can be tried without Unity.
public static class GuideRules
{
    public static readonly Vector2 Card = new Vector2(252f, 302f), PlanAt = new Vector2(0f, 24f), KeyAt = new Vector2(102f, 129f);
    public const float PlanSize = 0.8f, WordsAt = -124f;
    public const int Letters = 17;

    public const string Letter = "Dinner at twelve. The black doors.\nYou are the red ring. For now.", Served = "Twelve. Follow the candles.";

    public static RoomLook LookOf(CastleState state, int room) =>
        room == Ring.Friends ? RoomLook.Friends
        : room == Ring.Dining ? RoomLook.Dining
        : (state.Visited >> room & 1) == 1 ? RoomLook.Seen : RoomLook.Unseen;

}
