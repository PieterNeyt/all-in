using System;
using System.Collections.Generic;
using UnityEngine;

// A friend with his face to a shut door, where no friend is. Only on this computer, nobody can touch it, and it is gone when you have looked away.
public class DreadShape : MonoBehaviour
{
    // In metres: from the door, how far off it may stand and from where it is gone, and how near a lamp has to be to see it.
    const float Before = 0.75f, Nearest = 9f, Furthest = 22f, Gone = 6.5f, LampNear = 7f;
    // In degrees from where you look: it only comes and goes beside the picture, and is seen in the middle.
    const float Beside = 65f, Seen = 32f;
    const float SeenFor = 0.35f, Stands = 25f;
    static readonly int solid = Physics.DefaultRaycastLayers;

    Transform[] figures;
    Transform now;
    float seen, stood;
    int room;

    public bool IsThere => now != null;

    // From the bodies as they are before anybody has moved.
    public void Make(Player[] bodies) => figures = Array.ConvertAll(bodies, b => Copy(b.GetComponentInChildren<Walker>(true)));

    Transform Copy(Walker body)
    {
        Transform t = body.transform, figure = new GameObject("Dread shape").transform;
        body.Stand(t.position, t.rotation, t.position + t.right * body.Apart(0), t.position + t.right * body.Apart(1), Quaternion.Euler(4f, 0f, 0f));
        // His head hangs.
        body.Head.localRotation = Quaternion.Euler(24f, 0f, 7f);
        for (int i = 0; i < 2; i++)
        {
            body.Open(i);
            body.Hand(i, body.Hanging(i));
        }
        figure.SetParent(transform, false);
        foreach (MeshRenderer part in body.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (part.name == "Shadow" || !IsWorn(part.transform, t)) continue;
            Transform copy = new GameObject(part.name).transform;
            copy.SetParent(figure, false);
            copy.SetLocalPositionAndRotation(t.InverseTransformPoint(part.transform.position), Quaternion.Inverse(t.rotation) * part.transform.rotation);
            copy.localScale = part.transform.lossyScale;
            copy.gameObject.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
            var drawn = copy.gameObject.AddComponent<MeshRenderer>();
            (drawn.sharedMaterials, drawn.shadowCastingMode) = (part.sharedMaterials, UnityEngine.Rendering.ShadowCastingMode.Off);
        }
        figure.gameObject.SetActive(false);
        return figure;
    }

    // Not the fist while the hand is open, nor what he could carry. The body itself may be off: nobody plays it.
    static bool IsWorn(Transform part, Transform body)
    {
        for (; part != body; part = part.parent) if (!part.gameObject.activeSelf) return false;
        return true;
    }

    // Where he would stand to be seen when you turn round. False: nowhere now.
    public bool Come()
    {
        House house = House.Now;
        Crew crew = Crew.Now;
        Transform view = crew.View.transform;
        int here = house.Here, who = Who(here);
        if (IsThere || who < 0) return false;
        for (int port = 0; port < House.Ports(here); port++)
        {
            if (house.IsDoorOpen(here, port)) continue;
            RoomSpot door = house.PortOf(here, port);
            Vector3 place = house.World(new RoomSpot(here, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * Before)), chest = place + Vector3.up * 1.3f;
            float far = Vector3.Distance(view.position, chest);
            if (far < Nearest || far > Furthest || Off(view, chest) < Beside || LitBy(here, chest) == null) continue;
            if (Physics.Linecast(view.position, chest, solid, QueryTriggerInteraction.Ignore) || Physics.CheckCapsule(place + Vector3.up * 0.5f, place + Vector3.up * 1.5f, 0.25f, solid, QueryTriggerInteraction.Ignore)) continue;
            (now, room, seen, stood) = (figures[who], here, 0f, 0f);
            now.SetPositionAndRotation(place, house.Rooms[here].transform.rotation * Quaternion.Euler(0f, door.Turn, 0f));
            now.gameObject.SetActive(true);
            House.Mark(now, here);
            return true;
        }
        return false;
    }

    // Any friend who is somewhere else. Alone it is yourself.
    static int Who(int here)
    {
        Crew crew = Crew.Now;
        int start = UnityEngine.Random.Range(0, crew.Playing.Count);
        for (int i = 0; i < crew.Playing.Count; i++)
        {
            int body = crew.Playing[(start + i) % crew.Playing.Count];
            if (body != crew.Me && crew.At(body).Room != here && !Night.Now.IsTied(body)) return body;
        }
        return crew.Playing.Count == 1 ? crew.Me : -1;
    }

    static float Off(Transform view, Vector3 place) => Vector3.Angle(view.forward, place - view.position);

    static Light LitBy(int room, Vector3 place)
    {
        foreach (Light lamp in House.Now.Rooms[room].Lamps)
            if (lamp.intensity > 0f && Vector3.Distance(lamp.transform.position, place) < LampNear) return lamp;
        return null;
    }

    // Once a frame while it is there. True in the frame in which somebody has seen it. A lamp comes out when that has to hide how it goes.
    public bool Stay(float delta, out Light covers)
    {
        covers = null;
        Transform view = Crew.Now.View.transform;
        Vector3 chest = now.position + Vector3.up * 1.3f;
        float off = Off(view, chest);
        bool wasSeen = seen >= SeenFor;
        stood += delta;
        if (House.Now.Here != room || off > Beside && (wasSeen || stood > Stands)) { Go(); return false; }
        if (Vector3.Distance(view.position, chest) < Gone)
        {
            covers = LitBy(room, chest);
            // In the dark a moment later.
            if (covers == null || covers.intensity == 0f) Go();
            return !wasSeen;
        }
        if (off < Seen && !Physics.Linecast(view.position, chest, solid, QueryTriggerInteraction.Ignore)) seen += delta;
        return !wasSeen && seen >= SeenFor;
    }

    public void Go()
    {
        if (now != null) now.gameObject.SetActive(false);
        now = null;
    }
}
