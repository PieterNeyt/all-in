using System;
using System.Collections.Generic;
using UnityEngine;

// The castle while it stands still: rooms lie port to port, and only those you can look into are drawn.
public class Fixed : MonoBehaviour
{
    [Serializable]
    public struct Link
    {
        public Room A, B;
        public string PortA, PortB;
        // None for an open passage.
        public Door Door;
    }

    // Stays where it is: the great hall.
    public Room First;
    public Link[] Links;
    // Of the player on this computer, or the camera of a cutscene.
    public Transform Eye;

    public Room Here { get; private set; }

    readonly HashSet<Room> seen = new HashSet<Room>();
    readonly Queue<Room> toLook = new Queue<Room>();
    static readonly RaycastHit[] below = new RaycastHit[32];
    static bool showsAll;
    Room[] rooms;
    // The leaf and the doorways of every link: they belong to the rooms on both sides.
    Renderer[][] between;

    // Call it once while the scene is made, before anything is put into the rooms.
    public void Place()
    {
        var placed = new HashSet<Room> { First };
        var left = new List<Link>(Links);
        while (left.Count > 0)
        {
            int i = left.FindIndex(l => placed.Contains(l.A) || placed.Contains(l.B));
            if (i < 0) throw new InvalidOperationException($"No way leads to {left[0].A.Name} and {left[0].B.Name}.");
            Link link = left[i];
            left.RemoveAt(i);
            Transform a = link.A.At(link.PortA), b = link.B.At(link.PortB);
            bool hasA = placed.Contains(link.A), hasB = placed.Contains(link.B);
            if (hasA && hasB)
            {
                if ((a.position - b.position).magnitude > 0.02f || Vector3.Dot(a.forward, b.forward) > -0.999f) throw new InvalidOperationException($"The circle does not close: {link.A.Name} {link.PortA} is {(a.position - b.position).magnitude:0.00} m from {link.B.Name} {link.PortB}.");
            }
            else if (hasA) Meet(a, link.B.transform, b);
            else Meet(b, link.A.transform, a);
            placed.Add(link.A);
            placed.Add(link.B);
            if (link.Door != null) link.Door.transform.SetPositionAndRotation(a.position, a.rotation);
        }
    }

    // Moves a room so that its port stands against the other one, face to face.
    static void Meet(Transform port, Transform room, Transform own)
    {
        room.rotation = port.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(own.rotation) * room.rotation;
        room.position += port.position - own.position;
    }

    void Awake()
    {
        Tune.Toggle("Rooms/Draw all rooms", () => showsAll, v => showsAll = v, this, false);
        var all = new HashSet<Room> { First };
        between = new Renderer[Links.Length][];
        for (int i = 0; i < Links.Length; i++)
        {
            Link link = Links[i];
            all.Add(link.A);
            all.Add(link.B);
            var parts = new List<Renderer>(link.A.Lend(link.PortA));
            parts.AddRange(link.B.Lend(link.PortB));
            if (link.Door != null) parts.AddRange(link.Door.GetComponentsInChildren<Renderer>(true));
            between[i] = parts.ToArray();
        }
        rooms = new List<Room>(all).ToArray();
    }

    // After the doors have moved, so that a room is there before its door shows a crack.
    void LateUpdate()
    {
        // Between two floors you are still where you were.
        Room under = Below();
        if (under != null) Here = under;
        if (Here == null) return;
        seen.Clear();
        seen.Add(Here);
        toLook.Enqueue(Here);
        while (toLook.Count > 0)
        {
            Room from = toLook.Dequeue();
            foreach (Link link in Links)
            {
                Room other = link.A == from ? link.B : link.B == from ? link.A : null;
                if (other != null && (link.Door == null || !link.Door.IsShut) && seen.Add(other)) toLook.Enqueue(other);
            }
        }
        foreach (Room room in rooms)
        {
            room.Show(showsAll || seen.Contains(room));
            room.IsBeside = false;
        }
        for (int i = 0; i < Links.Length; i++)
        {
            bool isSeen = showsAll || seen.Contains(Links[i].A) || seen.Contains(Links[i].B);
            foreach (Renderer part in between[i]) part.forceRenderingOff = !isSeen;
            if (isSeen) Links[i].A.IsBeside = Links[i].B.IsBeside = true;
        }
    }

    // The floor tells where you are, also in rooms with a bend. Somebody or something in between is not a floor.
    Room Below()
    {
        int count = Physics.RaycastNonAlloc(Eye.position, Vector3.down, below, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        Room nearest = null;
        float least = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (below[i].distance >= least) continue;
            Room room = below[i].collider.GetComponentInParent<Room>();
            if (room != null) (nearest, least) = (room, below[i].distance);
        }
        return nearest;
    }
}
