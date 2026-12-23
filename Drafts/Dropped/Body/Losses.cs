using System;
using UnityEngine;

[Flags]
public enum Part
{
    None = 0,
    Tongue = 1,
    EyeLeft = 2,
    EyeRight = 4,
    EarLeft = 8,
    EarRight = 16,
    HandLeft = 32,
    HandRight = 64,
    Finger = 128
}

// On the player: which parts were gambled away. Only Lost has to be the same on every machine.
public class Losses : MonoBehaviour
{
    public event Action Changed;
    public Part Lost { get; private set; }

    // How many things can be held at once.
    public int Hands => (Has(Part.HandLeft) ? 1 : 0) + (Has(Part.HandRight) ? 1 : 0);

    public bool Has(Part part) => (Lost & part) == 0;
    public void Lose(Part part) => Become(Lost | part);
    public void Return(Part part) => Become(Lost & ~part);

    // Everything at once, for what arrives over the network.
    public void Become(Part lost)
    {
        if (lost == Lost) return;
        Lost = lost;
        Changed?.Invoke();
    }
}
