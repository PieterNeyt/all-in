using UnityEngine;

// Owner: loot. Everything loose in the castle: what lies where, and what everybody carries. What changes it is only called where it is decided.
public class Bags : MonoBehaviour
{
    public static Bags Now { get; private set; }

    // In the hand, or None.
    public Good Held(int body) => throw new System.NotImplementedException();
    public bool Has(int body, Good good) => throw new System.NotImplementedException();
    // Both arms full: no running, jumping, cupboard or torch.
    public bool IsLaden(int body) => throw new System.NotImplementedException();
    // The hand of a body on this computer, to hang a light or an effect on; null when its hands are empty.
    public Transform InHand(int body) => throw new System.NotImplementedException();
    public void Lay(Good good, RoomSpot at) => throw new System.NotImplementedException();
    // The thing in the hand is gone: used up or sold.
    public Good Spend(int body) => throw new System.NotImplementedException();
    // Everything falls where he stood.
    public void DropAll(int body) => throw new System.NotImplementedException();
    // Gone from the world; for the basket of Gerald.
    public bool Remove(Good good, RoomSpot near, float within) => throw new System.NotImplementedException();
}
