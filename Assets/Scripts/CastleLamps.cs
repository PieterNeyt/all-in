using System;
using System.Linq;
using UnityEngine;

// The lamps of the room you are in go out one by one when nobody moves.
public class CastleLamps : MonoBehaviour
{
    const float Glow = 0.12f;

    public Moving Castle;
    public Transform Viewer;

    Light[] order;
    Room dimmed;
    int isOut;


    void Update()
    {
        int wanted = Castle.State.LampsOut;
        Room here = Castle.Here;
        if (wanted == isOut && here == dimmed) return;
        if (here != dimmed || isOut == 0)
        {
            if (dimmed != null) Put(dimmed, dimmed.Lamps, 0);
            // The one furthest away first, and then closer.
            order = here.Lamps.OrderByDescending(l => (l.transform.position - Viewer.position).sqrMagnitude).ToArray();
        }
        if (wanted > isOut && here == dimmed) Mixer.Here.Play("Blink", order[Mathf.Min(isOut, order.Length - 1)].transform.position, 0.6f);
        (dimmed, isOut) = (here, wanted);
        Put(here, order, wanted);
    }

    static void Put(Room room, Light[] lamps, int count)
    {
        for (int i = 0; i < lamps.Length; i++) lamps[i].enabled = room.IsShown && i >= count;
        float left = lamps.Length == 0 ? 1f : Mathf.Clamp01(1f - count / (float)lamps.Length);
        room.GetComponent<RoomLight>().Power = Mathf.Lerp(Glow, 1f, left);
    }
}
