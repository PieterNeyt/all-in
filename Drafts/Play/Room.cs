using System;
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

    public bool IsShown { get; private set; } = true;

    public Transform At(string port)
    {
        int i = Array.FindIndex(Ports, p => p.Name == port);
        if (i < 0) throw new ArgumentException($"{Name} has no port {port}.");
        return Ports[i].At;
    }

    // Only what you see goes off. Floors and walls stay solid, because people can stand behind a shut door.
    public void Show(bool isShown)
    {
        if (isShown == IsShown) return;
        IsShown = isShown;
        foreach (Renderer part in GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = !isShown;
        foreach (Light lamp in Lamps) lamp.enabled = isShown;
    }
}
