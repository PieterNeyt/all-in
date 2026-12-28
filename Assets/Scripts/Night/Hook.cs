using UnityEngine;

public enum HangKind { Hook, Cross }

// A place where somebody can hang: upside down by one ankle on a hook, or tied to a cross on the wall. This transform is the floor below or before it, where he lands, and looks to where a friend stands who frees him. Child of its room.
public class Hook : MonoBehaviour
{
    public HangKind Kind;
    // By number, see NightRing.
    public int Room;
    // Of a hook: the place on the ceiling or the beam that the chain swings around, and its ring, where the ankle goes. Of a cross: its foot against the wall, and the middle of the planks.
    public Transform Top, Ring;
    // From the floor to the ring.
    public float High;
    // Only of a cross, left and right: the ropes around the wrists and the ankles.
    public Transform[] Wrists, Ankles;

    public bool IsCross => Kind == HangKind.Cross;

    // Nobody is as long as another, so the ropes of a cross go where his wrists and ankles are.
    public void Bind(Walker body)
    {
        for (int i = 0; i < Wrists.Length; i++)
        {
            Put(Wrists[i], body.Arms[i]);
            Put(Ankles[i], body.Legs[i]);
        }
    }

    public void Unbind()
    {
        foreach (Transform rope in Wrists) rope.gameObject.SetActive(false);
        foreach (Transform rope in Ankles) rope.gameObject.SetActive(false);
    }

    void Put(Transform rope, Walker.Limb limb)
    {
        Vector3 along = limb.End.position - limb.Lower.position;
        rope.gameObject.SetActive(true);
        rope.SetPositionAndRotation(limb.End.position, Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward, along), along));
    }
}
