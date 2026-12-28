using System.Collections.Generic;
using UnityEngine;

// A body that is moved on another computer. It arrives about 20 times a second and is looked at a little later, so that it glides.
// It is kept in its room and only put in the world when somebody looks, because the rooms here can move meanwhile.
public class FarBody
{
    const float Late = 0.12f, Jump = 2f;

    readonly List<Moved> heard = new List<Moved>();
    ulong from;
    float apart;

    // The newest there is, for whoever decides.
    public Moved Last { get; private set; }
    public bool IsKnown => heard.Count > 0;

    public void Forget() => heard.Clear();

    public void Hear(ulong sender, Moved moved, float now)
    {
        // Somebody else in this body, with another clock.
        if (sender != from) heard.Clear();
        from = sender;
        // Something that overtook another on the way.
        if (heard.Count > 0 && moved.At <= Last.At) return;
        float difference = now - moved.At;
        apart = heard.Count == 0 ? difference : Mathf.Lerp(apart, difference, 0.05f);
        heard.Add(moved);
        Last = moved;
    }

    // False: nothing heard yet, or in a room that does not stand here.
    public bool Look(float now, out BodyState state)
    {
        state = default;
        if (heard.Count == 0) return false;
        float at = now - apart - Late;
        while (heard.Count > 1 && heard[1].At <= at) heard.RemoveAt(0);
        Moved a = heard[0];
        if (!Look(a, out state)) return false;
        if (heard.Count < 2 || !Look(heard[1], out BodyState next)) return true;
        Moved b = heard[1];
        if ((next.Place - state.Place).magnitude < Jump) state = BodyState.Between(state, next, Mathf.InverseLerp(a.At, b.At, at));
        return true;
    }

    static bool Look(Moved moved, out BodyState state)
    {
        state = default;
        if (Ducts.Now.Leads(new RoomSpot(moved.Room, moved.Body.Place), out bool isHere, out Pose room))
        {
            if (isHere) state = RoomBody.InWorld(moved.Body, room);
            return isHere;
        }
        if (!House.Now.IsPlaced(moved.Room)) return false;
        state = RoomBody.InWorld(moved.Body, moved.Room);
        return true;
    }
}
