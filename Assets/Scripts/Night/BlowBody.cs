using UnityEngine;

// The body of whoever is killed: stands, hangs from what holds him, or lies. A blow says every frame how he is, and Put draws it.
public class BlowBody
{
    // How long he takes from how he was into the blow.
    const float Joins = 0.35f, Sole = 0.085f, Palm = 0.08f, Step = 1.2f;

    readonly Walker walker;
    readonly Face face;
    readonly Stance before = new Stance();
    readonly Vector3 chest, neck;
    readonly float back, front, hangs, headThick, headHigh;
    Stance now = new Stance(), kept = new Stance(), mixed = new Stance();

    // How far his front comes out at its furthest, and the front of his neck, both from the middle; and half of his upper arm.
    public readonly float Leg, Arm, Belly, Throat, ArmWide;
    public float HipsHigh => Leg + Sole;
    public float ChestHigh => HipsHigh + chest.y;
    public float NeckHigh => HipsHigh + neck.y;
    public float EyeHigh => NeckHigh + 0.17f;

    // Where they are in the picture.
    public Vector3 Eye => walker.Head.TransformPoint(0f, 0.17f, 0.1f);
    public Vector3 FaceAt => walker.Head.TransformPoint(0f, 0.13f, 0.06f);
    public Vector3 Front => walker.Body.TransformPoint(chest + Vector3.forward * front);
    public Vector3 Back => walker.Body.TransformPoint(chest + Vector3.back * back);
    public Vector3 ChestAt => walker.Body.TransformPoint(chest);
    public Vector3 Crown => walker.Head.TransformPoint(0f, headHigh, 0f) + Vector3.up * headThick;
    public Quaternion Turn => walker.Body.rotation;

    public BlowBody(Walker walker, Face face)
    {
        (this.walker, this.face) = (walker, face);
        Leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;
        Arm = walker.ArmLength;
        chest = new Vector3(0f, walker.Arms[0].Upper.localPosition.y * 0.72f, 0f);
        neck = walker.Head.localPosition;
        (back, front) = (Girth.Back(walker), Girth.Front(walker, chest.y, 0f));
        (Belly, Throat, ArmWide) = (Girth.Belly(walker), Mathf.Max(0.065f, Girth.Front(walker, neck.y - 0.05f, 0f)), walker.Arms[0].Upper.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x);
        (headThick, headHigh) = Girth.Head(walker);
        // As far aside as Walker.Hanging, or his arms hang in his sides.
        hangs = Mathf.Abs(walker.Arms[0].Upper.localPosition.x) * 0.48f / Arm;
        before.Read(walker);
    }

    public Vector3 HipsUnderChest(Vector3 at, Quaternion turn) => at - turn * chest;
    public Vector3 HipsUnderNeck(Vector3 at, Quaternion turn) => at - turn * neck;

    // ---- How he is

    // Sink bends his knees.
    public void Stand(Vector3 floor, Quaternion heading, Quaternion bend, float sink = 0f)
    {
        (now.Turn, now.Hips) = (heading * bend, floor + Vector3.up * (HipsHigh * 0.985f - sink));
        for (int i = 0; i < 2; i++)
        {
            (now.Ankles[i], now.Knees[i]) = (floor + heading * new Vector3(walker.Apart(i), Sole, 0f), heading * Vector3.forward);
            now.Feet[i] = heading * Quaternion.Euler(0f, Stance.Side(i) * 7f, 0f);
        }
        Arms(0f);
        now.Head = now.Turn;
    }

    // Nothing under his feet. Stiff from 0 to 1: how far his limbs go along with his back instead of straight down.
    public void Hang(Vector3 hips, Quaternion turn, float stiff, float kick, float time)
    {
        (now.Turn, now.Hips) = (turn, hips);
        for (int i = 0; i < 2; i++)
        {
            float wave = Mathf.Sin(time * 11f + i * 2.4f) * kick;
            Vector3 along = Quaternion.AngleAxis(-34f * wave, turn * Vector3.right) * Vector3.Slerp(Vector3.down, turn * Vector3.down, stiff);
            now.Ankles[i] = now.Hip(walker, i) + along * (Leg * (0.97f - 0.14f * Mathf.Abs(wave)));
            (now.Knees[i], now.Feet[i]) = (turn * Vector3.forward, Along(along, turn) * Quaternion.Euler(32f, 0f, 0f));
        }
        Arms(stiff);
        now.Head = now.Turn;
    }

    // His head turned so many degrees aside, and tipped so far that it lies on the floor and not in it.
    public void Lie(Vector3 floor, Vector3 toHead, bool isOnBack, float aside)
    {
        Vector3 up = isOnBack ? Vector3.up : Vector3.down;
        (now.Turn, now.Hips) = (Quaternion.LookRotation(up, toHead), floor + Vector3.up * (isOnBack ? back : front));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            now.Ankles[i] = OnFloor(now.Hip(walker, i) + now.Turn * new Vector3(side * (0.05f + 0.06f * i), -0.985f * Leg, 0f), floor, 0.08f);
            (now.Knees[i], now.Feet[i]) = (now.Turn * new Vector3(side, 0f, 0.4f), Along(-toHead, now.Turn) * Quaternion.Euler(isOnBack ? 18f : 62f, side * 24f, 0f));
            Vector3 arm = now.Turn * (i == 0 ? new Vector3(-0.8f, 0.5f, 0f) : new Vector3(0.75f, -0.65f, 0f)).normalized;
            (now.Wrists[i], now.Elbows[i], now.Hands[i]) = (OnFloor(now.Shoulder(walker, i) + arm * (Arm * 0.92f), floor, 0.05f), now.Turn * new Vector3(0f, i == 0 ? 1f : -1f, 0f), Along(arm, now.Turn));
        }
        float tips = Mathf.Asin(Mathf.Clamp01((headThick - (isOnBack ? back : front)) / headHigh)) * Mathf.Rad2Deg;
        Nod(isOnBack ? tips : -tips, aside, 0f);
    }

    // Upside down by one ankle, and this far swung out. The chain still turns, see TiedMan.
    public void HangOn(Hook hook, Quaternion sways, float time) => TiedBody.Hang(now, walker, new TiedBody.Effort { Ankle = hook.Ring.position, Floor = hook.transform.position.y, Faces = Quaternion.Euler(0f, hook.Top.eulerAngles.y, 0f), Sways = sways, Time = time });

    static Vector3 OnFloor(Vector3 at, Vector3 floor, float high) => new Vector3(at.x, floor.y + high, at.z);

    void Arms(float stiff)
    {
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 along = Vector3.Slerp((Vector3.down + now.Turn * new Vector3(side * hangs, 0f, 0f)).normalized, now.Turn * new Vector3(side * 0.6f, -0.8f, 0f), stiff);
            (now.Wrists[i], now.Elbows[i], now.Hands[i]) = (now.Shoulder(walker, i) + along * (Arm * 0.96f), now.Turn * new Vector3(side * 0.4f, 0f, -1f), Along(along, now.Turn));
        }
    }

    // A limb that goes this way; its front stays the front of the body, also when he hangs over.
    static Quaternion Along(Vector3 way, Quaternion turn)
    {
        Vector3 ahead = Vector3.ProjectOnPlane(turn * Vector3.forward, way);
        return Quaternion.LookRotation(ahead.sqrMagnitude > 0.01f ? ahead : Vector3.ProjectOnPlane(turn * Vector3.up, way), -way);
    }

    // From how he is said to be up to here, to what is said after it.
    public void Keep() => (now, kept) = (kept, now);

    public void Blend(float t)
    {
        mixed.Mix(kept, now, t);
        (now, mixed) = (mixed, now);
    }

    // The wrist goes there, as far as the arm is long.
    public void Reach(int i, Vector3 at, float much)
    {
        now.Wrists[i] = Vector3.Lerp(now.Wrists[i], at, much);
        // His elbow out and down, or it goes through his own side.
        now.Elbows[i] = Vector3.Slerp(now.Elbows[i], now.Turn * new Vector3(Stance.Side(i), -0.6f, -0.1f), much);
        now.Hands[i] = Quaternion.Slerp(now.Hands[i], Along((now.Wrists[i] - now.Elbow(walker, i)).normalized, now.Turn), much);
    }

    // His elbow this way, as his body is turned.
    public void Bends(int i, Vector3 way) => now.Elbows[i] = now.Turn * way;

    // The palm there, instead of the wrist.
    public void Hold(int i, Vector3 at, float much) => Reach(i, at - (at - Shoulder(i)).normalized * Palm, much);

    public Vector3 Shoulder(int i) => now.Shoulder(walker, i);

    // In degrees from his back: down on his chest, aside, and over to a shoulder.
    public void Nod(float down, float aside, float over) => now.Head = now.Turn * Quaternion.Euler(down, aside, over);

    public void Look(Vector3 at, float much) => now.Head = Quaternion.Slerp(now.Head, Quaternion.LookRotation(at - (now.Hips + now.Turn * neck)), much);

    // Whoever is killed further away than a step from where he stood is there at once, in the dark.
    public bool IsFar(Vector3 at) => Vector3.ProjectOnPlane(at - before.Hips, Vector3.up).magnitude > Step;

    // ---- The picture

    public void Put(float t)
    {
        bool joins = t < Joins && !IsFar(now.Hips);
        if (joins) mixed.Mix(before, now, Mathf.SmoothStep(0f, 1f, t / Joins));
        Stance shown = joins ? mixed : now;
        shown.Put(walker);
        shown.Ease(walker);
        for (int i = 0; i < 2; i++) Stance.Shut(walker, i, false);
    }

    // Dead from 0 to 1: his eyes stay half open and look at nothing.
    public void Show(float open, float scared, float dead, float time)
    {
        float restless = (1f - dead) * scared;
        face.Show(Mathf.Lerp(open, 0.32f, dead), 0f, scared * (1f - dead), new Vector2(5f * restless * Mathf.Sin(time * 13f), 4f * restless * Mathf.Sin(time * 9f) + 9f * dead), 0.42f * dead);
    }
}
