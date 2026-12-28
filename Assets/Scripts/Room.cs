using System;
using System.Collections.Generic;
using UnityEngine;

// A room or corridor of the castle. The great hall is one too.
public class Room : MonoBehaviour
{
    // On the floor, in the middle of the hole, on the outer face of the wall. Its z points out of the room.
    [Serializable]
    public struct Port
    {
        public string Name;
        public Transform At;
    }

    public string Name;
    public Port[] Ports;
    // In the room itself, not in the world.
    public Bounds Bounds;
    public Light[] Lamps;
    public Transform Things;
    // You walk over its ceiling, see UpsideSteps: loot falls up there.
    public bool IsUpside;

    public bool IsShown { get; private set; } = true;
    // Next to a room that is seen, with at most a door in between. Only the castle that stands still knows this.
    public bool IsBeside { get; set; }

    readonly HashSet<Renderer> lent = new HashSet<Renderer>();

    void Start()
    {
        Tune.Button($"Rooms/{Name}/Middle", () => DevTools.GoTo(transform.position, transform.eulerAngles.y), this);
        foreach (Port port in Ports)
        {
            // A step inside, with the way out behind you.
            Tune.Button($"Rooms/{Name}/{port.Name}", () => DevTools.GoTo(port.At.position - port.At.forward * 1.3f, port.At.eulerAngles.y + 180f), this);
            Tune.Box("Rooms/Show ports", port.At, new Vector3(0f, 1.9f, 0f), new Vector3(3f, 3.8f, 0.05f));
        }
    }

    public Transform At(string port)
    {
        int i = Array.FindIndex(Ports, p => p.Name == port);
        if (i < 0) throw new ArgumentException($"{Name} has no port {port}.");
        return Ports[i].At;
    }

    // The doorway is also the end of the room behind it, so from now on the castle hides it.
    public Renderer[] Lend(string port)
    {
        Renderer[] parts = At(port).GetComponentsInChildren<Renderer>(true);
        lent.UnionWith(parts);
        return parts;
    }

    // Only what you see goes off. Floors and walls stay solid, because people can stand behind a shut door.
    public void Show(bool isShown)
    {
        if (isShown == IsShown) return;
        IsShown = isShown;
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            if (isShown || !lent.Contains(part)) part.forceRenderingOff = !isShown;
        foreach (Light lamp in Lamps) lamp.enabled = isShown;
    }
}
