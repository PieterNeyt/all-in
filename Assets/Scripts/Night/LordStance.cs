using UnityEngine;

// How the lord holds himself at one moment, apart from where his feet are. Degrees and metres; everything of the hands is seen from the shoulder: x outwards, y up, z ahead.
public struct LordStance
{
    // How far his hips sink and go ahead, and how he bends: below zero is backwards.
    public float Sink, Ahead, Lean, Belly, Chest, Twist, Roll;
    // Where his face points when he looks at nothing: down, aside and tilted. And how much he looks at what he wants.
    public float Nod, Turn, Tilt, Looks;
    // The jaw, the two halves of his head and his chest: 0 shut, 1 as far as they go. Beg: the face from behind the window. Small: his teeth and horns not grown yet.
    public float Jaw, Split, Ribs, Beg, Small, Lids;
    public Vector3 HandL, HandR;
    // Which way the fingers point and the palm looks.
    public Vector3 FingersL, FingersR, PalmL, PalmR;
    // 0 flat, 1 a fist. Spread: the fingers apart.
    public float GripL, GripR, Spread;
    // 1: off the floor, and his feet hang where these say, seen from the hip as the hands are from the shoulder.
    public float Air;
    public Vector3 FootL, FootR;

    public static LordStance Lerp(in LordStance a, in LordStance b, float t)
    {
        float M(float x, float y) => x + (y - x) * t;
        return new LordStance
        {
            Sink = M(a.Sink, b.Sink), Ahead = M(a.Ahead, b.Ahead), Lean = M(a.Lean, b.Lean), Belly = M(a.Belly, b.Belly), Chest = M(a.Chest, b.Chest), Twist = M(a.Twist, b.Twist), Roll = M(a.Roll, b.Roll),
            Nod = M(a.Nod, b.Nod), Turn = M(a.Turn, b.Turn), Tilt = M(a.Tilt, b.Tilt), Looks = M(a.Looks, b.Looks),
            Jaw = M(a.Jaw, b.Jaw), Split = M(a.Split, b.Split), Ribs = M(a.Ribs, b.Ribs), Beg = M(a.Beg, b.Beg), Small = M(a.Small, b.Small), Lids = M(a.Lids, b.Lids),
            HandL = Vector3.Lerp(a.HandL, b.HandL, t), HandR = Vector3.Lerp(a.HandR, b.HandR, t),
            FingersL = Vector3.Slerp(a.FingersL, b.FingersL, t), FingersR = Vector3.Slerp(a.FingersR, b.FingersR, t), PalmL = Vector3.Slerp(a.PalmL, b.PalmL, t), PalmR = Vector3.Slerp(a.PalmR, b.PalmR, t),
            GripL = M(a.GripL, b.GripL), GripR = M(a.GripR, b.GripR), Spread = M(a.Spread, b.Spread),
            Air = M(a.Air, b.Air), FootL = Vector3.Lerp(a.FootL, b.FootL, t), FootR = Vector3.Lerp(a.FootR, b.FootR, t),
        };
    }

    // Both hands alike.
    public LordStance Hands(Vector3 at, Vector3 fingers, Vector3 palm, float grip)
    {
        LordStance s = this;
        (s.HandL, s.HandR, s.FingersL, s.FingersR, s.PalmL, s.PalmR, s.GripL, s.GripR) = (at, at, fingers, fingers, palm, palm, grip, grip);
        return s;
    }

    public LordStance Right(Vector3 at, Vector3 fingers, Vector3 palm, float grip)
    {
        LordStance s = this;
        (s.HandR, s.FingersR, s.PalmR, s.GripR) = (at, fingers, palm, grip);
        return s;
    }

    public LordStance Left(Vector3 at, Vector3 fingers, Vector3 palm, float grip)
    {
        LordStance s = this;
        (s.HandL, s.FingersL, s.PalmL, s.GripL) = (at, fingers, palm, grip);
        return s;
    }
}
