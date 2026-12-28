using UnityEngine;

// The basket of the cleaning lady in the great hall: what lies somewhere for too long is in here. Nobody can lay anything in it himself.
public class LostBasket : MonoBehaviour
{
    // Two next to each other across it, and the next two on top of those.
    const float Aside = 0.23f, Fill = 0.27f, Layer = 0.3f;

    public static LostBasket Now { get; private set; }

    void Awake() => Now = this;

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    public static bool Is(RaycastHit hit) => hit.collider.GetComponentInParent<LostBasket>() != null;

    float Top(float side)
    {
        float top = Fill;
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            if (thing.IsCarried || !Holds(thing.At)) continue;
            Vector3 at = transform.InverseTransformPoint(House.Now.World(thing.At));
            if (at.x < 0f == side < 0f) top = Mathf.Max(top, at.y + (thing.What == Good.Proof ? LuggageKinds.All[thing.Extra].Size.y : Layer));
        }
        return top;
    }

    // Something lies in it here.
    public bool Holds(RoomSpot spot)
    {
        Vector3 at = transform.InverseTransformPoint(House.Now.World(spot));
        return spot.Room == NightRing.Hall && Mathf.Abs(at.x) < 2f * Aside && Mathf.Abs(at.z) < 2f * Aside;
    }

    // On the lower of the two heaps.
    public RoomSpot Free()
    {
        float left = Top(-Aside), right = Top(Aside);
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        Vector3 at = left <= right ? new Vector3(-Aside, left, 0f) : new Vector3(Aside, right, 0f);
        return new RoomSpot(NightRing.Hall, hall.InverseTransformPoint(transform.TransformPoint(at)), transform.eulerAngles.y - hall.eulerAngles.y + 90f);
    }
}
