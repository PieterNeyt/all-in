using UnityEngine;

// The one of the public without strings. It has another seat every time that this room was out of sight.
public class TheatreGuest : MonoBehaviour
{
    public Room Room;
    public Transform[] Seats;

    int at;
    bool wasShown;

    void Update()
    {
        if (Room.IsShown == wasShown) return;
        wasShown = Room.IsShown;
        if (wasShown) return;
        at = (at + 1) % Seats.Length;
        transform.SetPositionAndRotation(Seats[at].position, Seats[at].rotation);
    }
}
