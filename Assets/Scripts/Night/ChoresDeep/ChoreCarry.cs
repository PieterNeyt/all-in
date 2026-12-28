using UnityEngine;

// Something in both arms of whoever walks with it, the same from his own eyes and for the others. In LateUpdate, after everybody has moved.
public static class ChoreCarry
{
    // Low and ahead are from his eyes; the hands hold it so far from its middle, at this height of it.
    public static void Before(int body, Transform thing, Quaternion turn, float low, float ahead, float apart, float high)
    {
        Player who = Crew.Now.Bodies[body];
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), back = Quaternion.Inverse(turn);
        thing.SetPositionAndRotation(who.Eye.position + heading * Vector3.forward * ahead + Vector3.down * low, heading * turn);
        for (int hand = 0; hand < 2; hand++)
        {
            float side = hand == 0 ? -1f : 1f;
            ChoreHands.Now.Put(body, hand, thing, back * new Vector3(side * apart, high, 0f), back * ChoreHands.Flat(hand, new Vector3(0f, 0.2f, 0.98f), Vector3.left * side), false);
        }
    }
}
