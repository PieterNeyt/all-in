using UnityEngine;

// One loose thing of the chase in a room: it stands where that room stands on this computer, and is only drawn when the room is.
public class RoomThing
{
    public readonly Transform Root;
    public RoomSpot At;
    readonly Renderer[] parts;
    int number = -1;

    public RoomThing(GameObject prefab, Transform parent)
    {
        Root = Object.Instantiate(prefab, parent).transform;
        parts = Root.GetComponentsInChildren<Renderer>(true);
        Root.gameObject.SetActive(false);
    }

    public bool IsOn => Root.gameObject.activeSelf;
    public Quaternion Turn => House.Now.Rooms[At.Room].transform.rotation * Quaternion.Euler(0f, At.Turn, 0f);

    // Lift and tips: from where it stands, and how it is turned there.
    public void Show(RoomSpot at, float lift, Quaternion tips)
    {
        At = at;
        if (!House.Now.IsPlaced(at.Room) || !House.Now.Rooms[at.Room].IsShown)
        {
            Hide();
            return;
        }
        if (!IsOn) Root.gameObject.SetActive(true);
        if (number != at.Room)
        {
            number = at.Room;
            foreach (Renderer part in parts) House.Mark(part, at.Room);
        }
        Root.SetPositionAndRotation(House.Now.World(at) + Vector3.up * lift, Turn * tips);
    }

    public void Hide()
    {
        if (IsOn) Root.gameObject.SetActive(false);
    }
}
