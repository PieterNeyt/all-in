using UnityEngine;

// What he can hold. Every thing hangs in the hand that uses it.
public enum GeraldThing : byte { None, Rag, Pencil, Coin, Goods, Spoon, Book, Watch }

// Where a hand wants to be, in the space of the window: a point of the hand on a place, with the fingers and the palm each their way.
public struct GeraldHand
{
    // Another number is another place to go to; the same number is a place that may move.
    public int Place;
    public Vector3 At, Fingers, Palm, Elbow;
    public GeraldTouch With;
    // 0 is a fist, 1 flat. Pinch: only thumb and first finger together.
    public float Open, Pinch;
    public GeraldThing Holds;
    // It holds on to a bar: -1 the left one, 1 the right one.
    public int Bar;
    // How much faster than he would by himself.
    public float Haste;
}

// The point of the hand that touches.
public enum GeraldTouch : byte { Fist, Palm, Tips, Pinch, Point, Rag }

// Everything he wants at one moment. GeraldBody gets there in its own time.
public struct GeraldPose
{
    // The body, in degrees and metres: forward, to the side and around, and where he sits.
    public float Lean, Roll, Turn;
    public Vector3 Shift;
    // 0 is straight, 1 a round back. Shoulders: 1 is up to the ears.
    public float Slump, Shoulders;
    // Where he looks, and how much of it his head does.
    public Vector3 Looks;
    public float Follows;
    // On top of looking: down, around and to the side, and how fast.
    public float Nod, Shake, Tilt;
    // 1 is shut, below 0 wide open. Squint shuts only the left one.
    public float Lids, Squint, Brows;
    public float Breath, Lamp, Haste;
    // Above the hat, in metres.
    public float Hat;
    public bool IsStill, IsStaring;
    public GeraldHand Left, Right;
}
