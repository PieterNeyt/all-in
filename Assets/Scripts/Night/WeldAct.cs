using UnityEngine;

// The burner is lit, goes down along the crack through the plate over it, and leaves a line that is white, orange and then dark. He follows it down through his knees, peeks past the hand that keeps the light out of his eyes, and jumps when the plate comes down.
public class WeldAct : LockAct
{
    // Seconds: the flame, the cut, when the two halves begin to hang, and when it spits at him.
    const float Lights = 0.5f, Cuts = 1f, Through = 3.5f, Dies = 3.65f, Sags = 3f, Falls = 4f, Spits = 1.9f, SpitsAgain = 2.85f;
    // On the lock: from where to where, how far its front is out of the door, and where that puts the hand.
    const float Top = 1.27f, Low = 0.93f, Front = 0.079f, HandFar = 0.34f;
    const float Bright = 1.1f, Flickers = 0.5f, Calm = 0.7f, Bigger = 2.4f;
    // On the model of the welder: its handle, the mouth of the burner and where that points.
    static readonly Vector3 Handle = new Vector3(0f, 0.33f, -0.02f), Mouth = new Vector3(0f, 0.264f, 0.2275f), Points = new Vector3(0f, -0.755f, 0.656f);
    static readonly Quaternion Over = Quaternion.LookRotation(Vector3.left, new Vector3(0f, 0.4f, -1f)), Shields = Quaternion.LookRotation(Vector3.right, new Vector3(0.35f, -1f, 0.1f)), Wipes = Quaternion.LookRotation(new Vector3(0.2f, 1f, 0f), new Vector3(-1f, 0.1f, -0.25f));
    // After it fell: how far he is back, how deep, and how he leans.
    static readonly float[] backs = { 0f, 0f, 0.1f, -0.02f, 0.32f, 0.27f, 0.6f, 0.22f, 1.5f, 0.22f }, sinks = { 0f, 0.24f, 0.12f, 0.3f, 0.3f, 0.06f, 0.5f, 0.16f, 0.9f, 0.06f, 1.5f, 0.04f }, leans = { 0f, 18f, 0.15f, 20f, 0.35f, -9f, 0.65f, 9f, 1f, 3f, 1.5f, 3f };
    // How far the free hand is on its way to his forehead, along it, and down again.
    static readonly float[] wipes = { 0.35f, 0f, 0.62f, 1f, 1.05f, 1f, 1.45f, 0f };

    readonly Sparks sparks;
    readonly Transform flame;
    readonly WeldLine line;
    readonly WeldSmoke smoke;

    public WeldAct(Sparks sparks, Transform flame)
    {
        (this.sparks, this.flame) = (sparks, flame);
        sparks.Size = Bigger;
        line = new WeldLine(sparks.One.GetComponentInChildren<MeshRenderer>(true).sharedMaterial, Top, Low, Front);
        smoke = new WeldSmoke(flame.parent);
        flame.gameObject.SetActive(false);
    }

    public void Forget()
    {
        line.Forget();
        smoke.Forget();
    }

    protected override float Ends => Falls;
    protected override float Lasts => 1.5f;
    protected override float Backs => Track(backs, Since);
    float Cut => Mathf.InverseLerp(Cuts, Through, Done);
    // Where it burns now.
    Vector3 Spot => Lock.TransformPoint(0f, Mathf.Lerp(Top, Low, Cut), Front);
    protected override Vector3 LooksAt => At(0f, Mathf.Lerp(Top, Low, 0.35f), 0.12f);
    protected override float Stands(Walker walker) => HandFar + Mathf.Max(0.72f * walker.ArmLength + 0.06f, Girth.Belly(walker) + 0.13f);

    // How he starts back from the flame that lights and from what it spits.
    static float Starts(float t) => Kick(t - Lights) + 0.55f * Kick(t - Spits) + 0.65f * Kick(t - SpitsAgain);
    static float Kick(float t) => t < 0f ? 0f : Mathf.Min(1f, t / 0.07f) * Mathf.Exp(-t * 4.5f) * (1f + 0.4f * Mathf.Sin(t * 14f));

    protected override Vector3 Sway => Since < Lasts ? new Vector3(0f, -0.3f * (Track(sinks, Since) - 0.04f), 0f) : new Vector3(0.015f * Mathf.Sin(Done * 1.9f), -0.07f * Cut, -0.035f * Starts(Done));

    static Foot Left(Walker walker, float far) => new Foot { X = -0.03f - walker.Apart(1), Far = far, Yaw = -14f };
    static Foot Right(Walker walker, float far) => new Foot { X = 0.03f + walker.Apart(1), Far = far, Yaw = 20f };

    protected override void Pose(Walker walker, Transform tool, float much, float delta)
    {
        float time = Time.time, stands = Stands(walker), size = Size(walker), near = Rise(Done, 0.5f, 0.95f) * (1f - Rise(Done, Dies, Falls)), starts = Starts(Done), later = Starts(Done - 0.05f), follows = Mathf.InverseLerp(Cuts, Through, Done - 0.12f), weight = Mathf.Sin(Done * 1.9f - 0.6f), breath = Mathf.Sin(time * 2.2f);
        // Before it lights he already holds himself in, and then he sinks along with the flame.
        float braces = Bump(Done, Lights - 0.06f, 0.12f);
        Foot left = Left(walker, stands - 0.12f * size), right = Right(walker, stands + 0.16f * size);
        (left.Heel, right.Heel) = (9f * Mathf.Max(0f, weight), 7f + 16f * follows + 6f * Mathf.Max(0f, -weight));
        Stand(walker, new Trunk
        {
            X = 0.035f * weight, Far = stands + 0.07f * starts - 0.03f * braces, Sinks = 0.1f + 0.15f * follows + 0.05f * braces - 0.05f * starts + 0.006f * breath,
            Pitch = 9f + 9f * follows + 4f * braces - 11f * later + breath, Yaw = 9f - 5f * weight - 7f * later, Roll = -3f * weight,
        }, left, right, much);

        // A hand is never quite still.
        var shakes = new Vector2(Mathf.PerlinNoise(time * 2.3f, 1f) - 0.5f, Mathf.PerlinNoise(time * 3.1f, 7f) - 0.5f);
        Vector3 spot = Spot, point = spot + Lock.rotation * new Vector3(0.012f * shakes.x, 0.012f * shakes.y, 0.016f + 0.1f * (1f - near) + 0.02f * starts);
        Quaternion turn = Quaternion.Slerp(tool.rotation, Facing * Quaternion.Euler(-25f + 6f * shakes.y - 4f * starts, 5f * shakes.x, 0f), much);
        Vector3 goal = Vector3.Lerp(tool.TransformPoint(Mouth), point, much), aim = goal;
        Close(walker, walker.Arms[0].Upper.position, aim + turn * (Handle - Mouth), much);
        // Past the hand, first on one side and then on the other.
        float peeks = Bump(Done, 1.5f, 0.25f) - Bump(Done, 2.4f, 0.28f) + Bump(Done, 3.25f, 0.22f);
        Look(walker, spot, -24f * later, 8f * later, 13f * peeks, much);
        // The wrist gives in a little; the mouth stays on the line all the same.
        for (int i = 0; i < 3; i++)
        {
            Vector3 got = Hand(walker, 1, aim + turn * (Handle - Mouth), turn * Over, 1f, true);
            Quaternion given = walker.Gives(1, turn * Over, true) * turn;
            tool.SetPositionAndRotation(got - given * Handle, given);
            aim += goal - tool.TransformPoint(Mouth);
        }

        float raised = Rise(Done, 0.12f, 0.46f) * (1f - Rise(Done, Dies + 0.1f, Falls + 0.1f)) * much;
        Hand(walker, 0, BeforeFace(walker, spot, 0.2f - 0.05f * later, -0.14f - 0.02f * peeks, -0.02f + 0.03f * later), Facing * Shields, raised, false);
        Burn(tool, spot, delta);
        for (int i = 0; i < 2; i++) Hung.Fall.Bend(i, Quaternion.Euler(0f, 0f, (i == 0 ? 5f : -5f) * Rise(Done, Sags, Falls) * much));
    }

    // So far from his face on the way to a place.
    static Vector3 BeforeFace(Walker walker, Vector3 to, float far, float right, float up)
    {
        Vector3 eyes = Eyes(walker), way = to - eyes;
        way.y *= 0.4f;
        return eyes + way.normalized * (Girth.Head(walker).thick + far) + walker.transform.right * right + Vector3.up * up;
    }

    // The plate falls before his feet: he jumps back, sees that it is good and wipes his forehead.
    protected override void After(Walker walker, float much)
    {
        float t = Since, stands = Stands(walker), size = Size(walker), wipe = Track(wipes, t), jumps = Bump(t, 0.28f, 0.14f), drops = Rise(t, 0.1f, 0.8f);
        Foot left = Left(walker, stands + size * Mathf.Lerp(-0.12f, 0.16f, Rise(t, 0.12f, 0.32f))), right = Right(walker, stands + size * Mathf.Lerp(0.16f, 0.34f, Rise(t, 0.2f, 0.44f)));
        (left.Up, right.Up) = (0.09f * Hop(t, 0.12f, 0.32f), 0.08f * Hop(t, 0.2f, 0.44f));
        Stand(walker, new Trunk { Far = stands + Backs * size, Sinks = Track(sinks, t), Pitch = Track(leans, t), Yaw = 6f * Mathf.Exp(-3f * t), Roll = 4f * Mathf.Sin(t * 7f) * Mathf.Exp(-2f * t) }, left, right, much);
        Look(walker, At(0f, Mathf.Lerp(0.2f, 1.2f, Rise(t, 0.55f, 0.9f)), 0.3f), 0f, 0f, 8f * wipe, much);
        Free(walker, 1, new Vector3(0.16f + 0.3f * jumps, Mathf.Lerp(-0.2f, -0.86f, drops) + 0.35f * jumps, Mathf.Lerp(0.6f, 0.2f, drops)), much);
        Free(walker, 0, new Vector3(0.16f + 0.3f * jumps, -0.86f + 0.7f * jumps, 0.2f + 0.2f * jumps), much);
        if (wipe > 0f) Hand(walker, 0, BeforeFace(walker, LooksAt, 0.045f, Mathf.Lerp(0.05f, -0.12f, Rise(t, 0.62f, 1.05f)), 0.05f), Facing * Wipes, wipe * much, false);
    }

    protected override void Rest(float delta)
    {
        if (flame.gameObject.activeSelf) flame.gameObject.SetActive(false);
        line.Cool(delta);
        smoke.Show(Vector3.zero, false, delta);
    }

    void Burn(Transform tool, Vector3 spot, float delta)
    {
        Vector3 mouth = tool.TransformPoint(Mouth);
        if (Is(Lights)) Mixer.Here.Play("Torch clicks", mouth, 0.8f);
        if (Is(Dies)) Mixer.Here.Play("Torch clicks", mouth, 0.5f);
        if (Is(Sags)) Mixer.Here.Play("Creak", mouth, 0.6f).pitch = 0.6f;
        bool isLit = IsAtWork && Done >= Lights && Done < Dies, isCutting = isLit && Done >= Cuts && Done < Through;
        if (flame.gameObject.activeSelf != isLit) flame.gameObject.SetActive(isLit);
        line.Show(Hung, Done >= Cuts ? Cut : -1f, delta);
        smoke.Show(spot, isCutting, delta);
        Hung.Glow.enabled = isLit;
        if (!isLit) return;
        // It lights with a tongue that is too long, and settles.
        float pops = Mathf.Exp(-(Done - Lights) * 7f), noise = Mathf.PerlinNoise(Time.time * 17f, 3f);
        flame.SetPositionAndRotation(mouth, Quaternion.LookRotation(tool.rotation * Points));
        flame.localScale = new Vector3(1.3f + pops, 1.3f + pops, 1.3f + 3f * pops + 0.2f * noise);
        // A little away from the metal, or that is only white.
        Hung.Glow.transform.position = spot + Lock.forward * 0.26f + Lock.up * 0.1f;
        Hung.Glow.color = new Color(0.72f, 0.84f, 1f);
        Hung.Glow.intensity = (isCutting ? 1f : 0.45f) * (Settings.FewFlashes.IsOn ? Calm : Bright + Flickers * (noise * 2f - 1f));
        Mixer.Here.Keep("Weld hiss", flame, isCutting ? 0.8f : 0.35f, isCutting ? 1f : 1.25f);
        if (!isCutting) return;
        sparks.Ground = Lock;
        sparks.transform.SetPositionAndRotation(spot, Quaternion.LookRotation(Lock.forward + Vector3.down * 0.4f));
        sparks.Fly(delta);
        if (Is(Spits) || Is(SpitsAgain)) sparks.Throw(16);
    }
}
