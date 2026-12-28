using UnityEngine;

// The two seconds of whoever he has, one of the ways in ScareAct. Everything follows from the time, so it is the same at every frame rate.
// The light goes up and never down before it is black: nothing flickers.
public class DemonScare
{
    public const float Length = 2f;
    const float Black = 1.76f, Shuts = 0.16f;
    // In metres. How far you see before and after the dark, how close he comes with fewer scares, what stays free between his back and a wall, and between him and the floor.
    const float SeenBefore = 16f, SeenAfter = 1.5f, FarOfFewer = 0.75f, Behind = 0.3f, LeastFar = 0.4f, LeastHigh = 0.22f, HandHigh = 0.08f;
    // Before your eyes nothing of him comes nearer than the camera can draw: half as wide and as high as that place, and how fast he comes back to it.
    const float Clear = 0.035f, ClearWide = 0.12f, ClearHigh = 0.08f, ClearDeep = 0.2f, Returns = 1.2f;
    const float WristBends = 60f, LightOfFewer = 0.7f;

    public readonly ScareAct Act;
    readonly Walker walker;
    readonly Vector3 eye, towards, aside;
    readonly Quaternion before;
    readonly float floor, danger, shake, side, near, most;
    readonly bool isStill, isFewer, isDim;
    int nextCue;
    float pushed;

    public float Time { get; private set; }
    public float Dark => Go(0f, Act.Dies);
    public float Seen => Mathf.Lerp(SeenBefore, SeenAfter, Dark);
    public float SinceMain => Time - Act.Main;
    // Of the eyelids of whoever he has: 1 as long as it was black before.
    public float Shut => Go(Black - Shuts, Black - 0.01f);
    public bool IsOver => Time >= Length;
    // How he looks now.
    public float Danger => Mathf.Lerp(danger, Mathf.Max(danger, Act.Becomes), At(Act.Changes));
    public float Open => At(Act.Open) + 0.05f * Trembles * Mathf.Sin(Time * 41f) * Mathf.Sin(Time * 17f);
    // They swell a little.
    public float Bulge => 1f + Act.Mad * Go(Act.Main, Act.Main + 0.1f) * (0.02f + 0.01f * Mathf.Sin(Time * 19f));
    public float Light => isDim ? Mathf.Min(LightOfFewer, At(Act.Light)) : At(Act.Light);
    public Vector3 LampAt => eye + aside * (side * Act.Lamp.x) + Vector3.up * Act.Lamp.y + towards * Act.Lamp.z;

    float Trembles => Act.Mad * shake * Go(Act.Main, Act.Main + 0.1f);

    // Calm keeps the camera still, fewer keeps him further away, dim keeps the light low.
    public DemonScare(ScareAct act, Walker walker, Camera view, float danger, bool isCalm, bool isFewer, bool isDim)
    {
        (Act, this.walker, this.danger, this.isFewer, this.isDim, isStill) = (act, walker, danger, isFewer, isDim, isCalm || isFewer);
        shake = isFewer ? 0f : isCalm ? 0.3f : 1f;
        (eye, before, floor, near) = (view.transform.position, view.transform.rotation, walker.transform.position.y, view.nearClipPlane + Clear);
        towards = Vector3.ProjectOnPlane(walker.transform.position - eye, Vector3.up).normalized;
        if (towards == Vector3.zero) towards = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
        aside = Vector3.Cross(Vector3.up, towards);
        most = Mathf.Max(LeastFar, Free(towards, 1.6f) - Behind);
        // He comes from the side that has room. Whoever shows one half of himself cannot choose.
        side = act.HasHalves || Free(aside + towards, 1f) + UnityEngine.Random.Range(0f, 0.05f) >= Free(towards - aside, 1f) ? 1f : -1f;
    }

    float Free(Vector3 way, float far) => Physics.Raycast(eye, way, out RaycastHit hit, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : far;

    float Go(float from, float to) => Mathf.SmoothStep(0f, 1f, (Time - from) / (to - from));
    float At(float[] track) => DemonTurn.At(track, Time);

    // A sound of his own that is due now.
    public bool Hear(out string name, out float loud)
    {
        (name, loud) = ("", 0f);
        if (nextCue == Act.Cues.Length || Time < Act.Cues[nextCue].at) return false;
        (_, name, loud) = Act.Cues[nextCue++];
        return true;
    }

    public Quaternion Dart(int eye)
    {
        // Both hold on to you, and shiver; now and then one jumps.
        float turn = Mathf.Floor(Time * 9f + eye * 0.5f), away = Mathf.Repeat(turn, 5f) < 4f ? 0f : 1f, shiver = 0.7f * Mathf.Sin(Time * 97f + eye);
        return Quaternion.Euler(Act.Mad * (7f * away * Mathf.Sin(turn * 12.9f) + shiver), Act.Mad * 11f * away * Mathf.Sin(turn * 7.7f + eye), 0f);
    }

    // Gives the view, that is written again every frame because the player also does.
    public Quaternion Show(float delta)
    {
        Time += delta;
        float wanted = At(Act.Far), far = Mathf.Min(wanted, most), tremble = Trembles;
        if (isFewer) far = Mathf.Max(far, FarOfFewer);
        Vector3 way = Quaternion.AngleAxis(side * At(Act.Side), Vector3.up) * towards;
        Vector3 face = eye + way * far + Vector3.up * (At(Act.Up) + 0.005f * tremble * Mathf.Sin(Time * 37f)) + aside * (0.008f * tremble * Mathf.Sin(Time * 44f));
        face.y = Mathf.Max(face.y, floor + LeastHigh);
        float tilt = side * At(Act.Tilt) + 2f * tremble * Mathf.Sin(Time * 31f);
        Vector3[] hands = { HandAt(0, far / wanted), HandAt(1, far / wanted) };
        if (Act.Hangs) CatchPose.Hang(walker, face, eye, tilt, hands);
        else CatchPose.Bend(walker, face, eye, floor, tilt, hands);
        walker.Head.rotation *= Quaternion.Euler(At(Act.Nod), side * At(Act.Away), 0f);
        walker.Body.position += face - walker.Head.TransformPoint(CatchPose.Face);
        for (int i = 0; i < 2; i++) Hold(i, hands[i]);
        Quaternion turn = Quaternion.Slerp(before, Quaternion.LookRotation(towards), At(Act.Turns));
        if (isStill) return turn;
        Vector2 jolt = Vector2.zero;
        foreach (float at in Act.Knocks) jolt += Knock(Time - at);
        return turn * Quaternion.Euler(At(Act.Pitch) + jolt.x, side * At(Act.Yaw) + jolt.y, side * At(Act.Roll));
    }

    // Where he faces you his left is on your right. Upside down it is not.
    float Outwards(int i) => (i == 0 ? 1f : -1f) * (Act.Hangs ? -1f : 1f);

    // Nearer: with a wall at his back everything comes closer alike, or his hands would be in his face.
    Vector3 HandAt(int i, float nearer)
    {
        // Mirrored he does it with the other hand.
        float[] track = i == 0 == side > 0f ? Act.Left : Act.Right;
        int to = 0;
        while (to < track.Length && track[to] <= Time) to += 4;
        int b = Mathf.Min(to, track.Length - 4), a = Mathf.Max(0, to - 4);
        Vector3 at = Vector3.Lerp(Point(track, a), Point(track, b), a == b ? 0f : Mathf.SmoothStep(0f, 1f, (Time - track[a]) / (track[b] - track[a])));
        float ahead = isFewer ? Mathf.Max(at.z, FarOfFewer - 0.35f) : at.z;
        Vector3 hand = eye + aside * (Outwards(i) * at.x) + Vector3.up * at.y + towards * (ahead * Mathf.Min(1f, nearer));
        hand.y = Mathf.Max(hand.y, floor + HandHigh);
        return hand;
    }

    static Vector3 Point(float[] track, int i) => new Vector3(track[i + 1], track[i + 2], track[i + 3]);

    // The lower arm turns with the hand, so all that is left for the wrist is to bend, and only as far as one does.
    void Hold(int i, Vector3 at)
    {
        Quaternion turn = Quaternion.Slerp(PalmOf(i, Act.Palm), PalmOf(i, Act.PalmAfter), Go(Act.Main - 0.02f, Act.Main + 0.12f));
        Walker.Limb arm = walker.Arms[i];
        arm.Reach(at, aside * Outwards(i) + Vector3.up * (Act.Hangs ? 1f : -0.7f), turn * Vector3.forward);
        arm.End.rotation = Quaternion.RotateTowards(arm.Lower.rotation, turn, WristBends);
    }

    // A hand points down out of its joint, with the palm to the inside. Past your head the claws spread, or they would curl into your eyes.
    Quaternion PalmOf(int i, ScarePalm palm)
    {
        Vector3 fingers = palm == ScarePalm.Round ? (-towards + aside * (0.35f * Outwards(i)) + Vector3.up * 0.2f).normalized : Vector3.up, faces = palm == ScarePalm.Round ? -aside * Outwards(i) : palm == ScarePalm.ToYou ? -towards : towards;
        return Quaternion.LookRotation(Vector3.Cross(i == 0 ? faces : -faces, -fingers), -fingers);
    }

    // After Show: what would come through the lens keeps him as much further away.
    public void KeepOut(DemonPart[] parts, Quaternion turn, float delta)
    {
        Matrix4x4 toView = Matrix4x4.TRS(eye, turn, Vector3.one).inverse;
        float needs = 0f;
        foreach (DemonPart part in parts)
        {
            Matrix4x4 to = toView * part.Filter.transform.localToWorldMatrix;
            for (int i = 0; i < part.Count; i++)
            {
                Vector3 at = to.MultiplyPoint3x4(part.At(i));
                if (at.z < near && at.z > -ClearDeep && Mathf.Abs(at.x) < ClearWide && Mathf.Abs(at.y) < ClearHigh) needs = Mathf.Max(needs, near - at.z);
            }
        }
        pushed = Mathf.Max(needs, pushed - Returns * delta);
        walker.Body.position += towards * pushed;
    }

    static Vector2 Knock(float since) => since < 0f ? Vector2.zero : new Vector2(Mathf.Sin(since * 47f), Mathf.Sin(since * 39f + 1f)) * (3.2f * Mathf.Exp(-since * 6f));
}
