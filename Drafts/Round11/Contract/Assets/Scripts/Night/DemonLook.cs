using System;
using UnityEngine;

// Owner: demon. How he looks: from the host to the demon, on the prefab Assets/Models/The Demon.prefab. Knows nothing of rooms or rules.
public class DemonLook : MonoBehaviour
{
    // 0 is the host as everybody knows him, 1 the whole demon. Goes smoothly.
    public void Become(float danger) => throw new NotImplementedException();
    // Every frame, by the hunter: metres per second in the world, and where his eyes go.
    public void Move(Vector3 speed, Vector3 lookAt, HunterMood mood) => throw new NotImplementedException();
    // The scare, only on the computer of whoever is taken: 2 seconds that end in black, then done.
    public void Scare(Camera view, Action done) => throw new NotImplementedException();
}
