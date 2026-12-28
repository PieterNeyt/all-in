using System;
using UnityEngine;

// The joints of the lord, on his prefab. Left before right.
[Serializable]
public class LordBones
{
    public Transform Hips, Belly, Chest, Neck, Head, Gullet, Brain, Heart, Hat;
    public Walker.Limb[] Arms, Legs;
    // Ten for each hand: two for each finger, the thumb first.
    public Transform[] Fingers;
    // The two halves of his head, on their hinges, with an eye, a lid and a row of fangs each.
    public Transform[] Halves, Eyes, Lids, Fangs;
    // Shapes of a face: the jaw down, and the brows of the beggar.
    public SkinnedMeshRenderer[] Faces;
    // Shape: his chest open.
    public SkinnedMeshRenderer Torso;
    public Transform[] Ribs;
    // From the crown to the chin. Only there while he is still sewn together.
    public Transform[] Stitches;
    public Transform[] Chain;
}
