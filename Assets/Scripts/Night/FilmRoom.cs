using System.Collections.Generic;
using UnityEngine;

// What stands where a film is played is put aside before it begins, and stands there again when it is over. Walls, floors and whatever is as large as a bed stay.
public class FilmRoom
{
    const float Largest = 2.6f, Flat = 0.07f;

    readonly List<Renderer> aside = new List<Renderer>();
    readonly int room;

    public int Count => aside.Count;

    // The box is seen from this place, in metres.
    public FilmRoom(int room, Vector3 at, Quaternion turn, Vector3 low, Vector3 high, Transform stays)
    {
        this.room = room;
        Quaternion back = Quaternion.Inverse(turn);
        bool IsIn(Bounds bounds)
        {
            Vector3 middle = back * (bounds.center - at), half = bounds.extents;
            // The same box seen from the turned place.
            Vector3 x = back * new Vector3(half.x, 0f, 0f), y = back * new Vector3(0f, half.y, 0f), z = back * new Vector3(0f, 0f, half.z);
            for (int i = 0; i < 3; i++)
            {
                float reach = Mathf.Abs(x[i]) + Mathf.Abs(y[i]) + Mathf.Abs(z[i]);
                if (middle[i] + reach < low[i] || middle[i] - reach > high[i]) return false;
            }
            return true;
        }
        void Look(Renderer part)
        {
            Vector3 size = part.bounds.size;
            if (!part.enabled || size.y < Flat || Mathf.Max(size.x, Mathf.Max(size.y, size.z)) > Largest || part.GetComponentInParent<Door>() != null || stays != null && part.transform.IsChildOf(stays)) return;
            if (IsIn(part.bounds)) aside.Add(part);
        }
        foreach (Renderer part in House.Now.Rooms[room].GetComponentsInChildren<Renderer>()) Look(part);
        foreach (LootThing thing in Object.FindObjectsByType<LootThing>()) foreach (Renderer part in thing.GetComponentsInChildren<Renderer>()) if (!aside.Contains(part)) Look(part);
    }

    // Every frame: House shows and hides its rooms itself.
    public void Hide()
    {
        foreach (Renderer part in aside) if (part != null) part.forceRenderingOff = true;
    }

    public void Back()
    {
        bool isShown = House.Now.Rooms[room].IsShown;
        foreach (Renderer part in aside) if (part != null) part.forceRenderingOff = !isShown;
    }
}
