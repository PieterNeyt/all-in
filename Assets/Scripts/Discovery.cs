using System;
using UnityEngine;

// By hand, or once by itself: when somebody has seen it and nobody of the two looks any more.
public enum Happens { ByHand, Unseen }

// A thing in a room that is different afterwards, or answers when it is touched.
[Serializable]
public class Discovery
{
    public string Name;
    public Happens When;
    public Room Room;
    // Where it is, in the room: there the sound comes from, and there somebody has to look.
    public Vector3 At;

    // What moves, and its place, turn and size afterwards.
    public Transform What;
    public Vector3 Place, Size = Vector3.one;
    public Quaternion Turn = Quaternion.identity;
    public float Time = 0.8f;
    public bool CanGoBack;
    public GameObject[] On = new GameObject[0], Off = new GameObject[0];

    // Says: the answer in words, only for whoever touched it.
    public string Prompt = "", Back = "", Says = "", Sound = "";
    public float Loud = 0.7f;
    // Something answers from the other side.
    public string Answer = "";
    public Vector3 AnswerAt;
    public float AnswerAfter;
    // The number of a small door: it happens behind it, after somebody was inside and it is shut again. Below 0: none.
    public int Behind = -1;

    [NonSerialized] public int Shown;
    [NonSerialized] public float Moved, UntilAnswer;
    [NonSerialized] public bool IsSeen;
    [NonSerialized] public Vector3 RestPlace, RestSize;
    [NonSerialized] public Quaternion RestTurn;

    public bool IsOther(int times) => CanGoBack ? times % 2 == 1 : times > 0;
}
