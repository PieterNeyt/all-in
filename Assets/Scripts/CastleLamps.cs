using System;
using System.Linq;
using UnityEngine;

// The lamps of the rooms that are shown: at most two throw a shadow, and they go out one by one when nobody moves.
public class CastleLamps : MonoBehaviour
{
    const int Most = 2;
    const float LookEvery = 0.25f, Fade = 2.5f, Glow = 0.12f;

    public Moving Castle;
    public Transform Viewer;

    class Lamp
    {
        public Room Room;
        public Light Light;
        public bool IsChosen;
        public float Far;
    }

    Lamp[] shadows;
    Light[] order;
    Room dimmed;
    int isOut;
    float untilLook;

    void Awake()
    {
        shadows = Castle.Rooms.Where(r => r != null).SelectMany(r => r.Lamps.Where(l => l.shadows != LightShadows.None).Select(l => new Lamp { Room = r, Light = l })).ToArray();
        foreach (Lamp lamp in shadows) lamp.Light.shadows = LightShadows.None;
    }

    void Update()
    {
        Dim();
        untilLook -= Time.deltaTime;
        if (untilLook <= 0f)
        {
            untilLook = LookEvery;
            Choose();
        }
        int going = 0;
        foreach (Lamp lamp in shadows)
        {
            if (lamp.IsChosen || lamp.Light.shadows == LightShadows.None) continue;
            lamp.Light.shadowStrength = Mathf.Max(0f, lamp.Light.shadowStrength - Time.deltaTime * Fade);
            if (lamp.Light.shadowStrength <= 0f || !lamp.Room.IsShown) lamp.Light.shadows = LightShadows.None;
            else going++;
        }
        foreach (Lamp lamp in shadows)
        {
            if (!lamp.IsChosen) continue;
            if (lamp.Light.shadows == LightShadows.None)
            {
                if (going > 0) continue;
                (lamp.Light.shadows, lamp.Light.shadowStrength) = (LightShadows.Soft, 0f);
            }
            lamp.Light.shadowStrength = Mathf.Min(1f, lamp.Light.shadowStrength + Time.deltaTime * Fade);
        }
    }

    // The nearest ones, first those of the room you are in.
    void Choose()
    {
        Room here = Array.Find(Castle.Rooms, r => r != null && r.IsShown && r.Bounds.Contains(r.transform.InverseTransformPoint(Viewer.position)));
        foreach (Lamp lamp in shadows)
        {
            bool isLit = lamp.Room.IsShown && lamp.Light.enabled;
            lamp.Far = !isLit ? float.MaxValue : (lamp.Light.transform.position - Viewer.position).magnitude + (lamp.Room == here ? 0f : 100f);
            lamp.IsChosen = false;
        }
        for (int i = 0; i < Most; i++)
        {
            Lamp best = null;
            foreach (Lamp lamp in shadows) if (!lamp.IsChosen && lamp.Far < float.MaxValue && (best == null || lamp.Far < best.Far)) best = lamp;
            if (best != null) best.IsChosen = true;
        }
    }

    void Dim()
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
