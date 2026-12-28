using UnityEngine;

// Her cart: stands where it is told, and everything on it moves along. Measures of MaidThings; +z is the handle.
public class MaidCart
{
    public const float Wheel = 0.15f, AxleZ = -0.4f, CasterZ = 0.5f, SmallWheel = 0.055f, HandleHigh = 0.97f, HandleZ = 0.78f, Long = HandleZ - AxleZ;
    public static readonly Vector3 WaterAt = new Vector3(0f, 0.435f, 0.42f);
    const float Tipped = 52f, CasterTurns = 9f, Swings = 34f, Calms = 2.6f;

    public readonly Transform Root, Tilt, Seat, Lantern;
    public readonly Transform[] Handles;
    readonly Transform[] wheels, casters, smalls;
    readonly Transform water;
    readonly float[] casterTurns = new float[2];
    readonly Vector3[] casterWas = new Vector3[2];
    Vector3 axle, handleWas, speedWas;
    // Of what hangs and of the water: how far, and how fast.
    Vector2 swing, swinging;
    float rolled, hobble;

    // Metres a second that the wheels turn, and degrees that it lies over: 1 is all the way.
    public float Rolls { get; private set; }
    public Vector3 Handle => Root.TransformPoint(0f, 0f, HandleZ);

    public MaidCart(Transform root)
    {
        Root = root;
        Tilt = root.Find("Tilt");
        (Seat, Lantern, water) = (Tilt.Find("Seat"), Tilt.Find("Lantern"), Tilt.Find("Water"));
        Handles = new[] { Tilt.Find("Handle L"), Tilt.Find("Handle R") };
        wheels = new[] { root.Find("Wheel L"), root.Find("Wheel R") };
        casters = new[] { Tilt.Find("Caster L"), Tilt.Find("Caster R") };
        smalls = new[] { casters[0].Find("Small wheel L"), casters[1].Find("Small wheel R") };
    }

    // The floor between the big wheels, and which way the handle is from there.
    public void Begin(Vector3 at, float turn)
    {
        axle = at;
        Put(turn);
        (swing, swinging, handleWas, speedWas) = (Vector2.zero, Vector2.zero, Handle, Vector3.zero);
        for (int k = 0; k < 2; k++) casterWas[k] = casters[k].position;
    }

    public void Carry(Matrix4x4 by)
    {
        axle = by.MultiplyPoint3x4(axle);
        handleWas = by.MultiplyPoint3x4(handleWas);
        speedWas = by.MultiplyVector(speedWas);
        for (int k = 0; k < 2; k++) casterWas[k] = by.MultiplyPoint3x4(casterWas[k]);
    }

    public void Stand(Vector3 at, float turn, float delta)
    {
        Vector3 was = axle;
        axle = at;
        Put(turn);
        if (delta <= 0f) return;
        float metres = Vector3.Dot(axle - was, Root.forward);
        Rolls = Mathf.Lerp(Rolls, (axle - was).magnitude / delta, 1f - Mathf.Exp(-10f * delta));
        rolled += metres;
        for (int k = 0; k < 2; k++)
        {
            wheels[k].localRotation = Quaternion.Euler(rolled / Wheel * Mathf.Rad2Deg, 0f, 0f);
            Vector3 moved = Root.InverseTransformVector(casters[k].position - casterWas[k]);
            casterWas[k] = casters[k].position;
            moved.y = 0f;
            if (moved.magnitude > 0.0004f) casterTurns[k] = Mathf.LerpAngle(casterTurns[k], Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg, 1f - Mathf.Exp(-CasterTurns * moved.magnitude / 0.06f * 0.35f));
            hobble += moved.magnitude;
            // The left one shivers.
            casters[k].localRotation = Quaternion.Euler(0f, casterTurns[k] + (k == 0 ? 13f * Mathf.Sin(hobble * 40f) * Mathf.Clamp01(Rolls * 2f) : 0f), 0f);
            smalls[k].localRotation = Quaternion.Euler(hobble * 0.5f / SmallWheel * Mathf.Rad2Deg, 0f, 0f);
        }
        Sway(Handle, delta);
    }

    void Put(float turn)
    {
        Quaternion way = Quaternion.Euler(0f, turn, 0f);
        Root.SetPositionAndRotation(axle - way * Vector3.forward * AxleZ, way);
    }

    // The lantern and the water stay behind when it starts, and go on when it stops.
    void Sway(Vector3 handle, float delta)
    {
        Vector3 speed = (handle - handleWas) / delta, push = Root.InverseTransformVector(speed - speedWas);
        (handleWas, speedWas) = (handle, Vector3.Lerp(speedWas, speed, 1f - Mathf.Exp(-12f * delta)));
        float jolt = Mathf.Sin(hobble * 40f) * Mathf.Clamp01(Rolls) * 14f;
        swinging += new Vector2(Mathf.Clamp(-push.x, -2f, 2f) * 46f + jolt, Mathf.Clamp(-push.z, -2f, 2f) * 46f) * Mathf.Min(1f, delta * 14f);
        swinging += (-Swings * swing - Calms * swinging) * delta;
        swing = Vector2.ClampMagnitude(swing + swinging * delta, 32f);
        Lantern.rotation = Quaternion.Euler(0f, Root.eulerAngles.y, 0f) * Quaternion.Euler(-swing.y, 0f, swing.x);
        water.localRotation = Quaternion.Euler(swing.y * 0.25f, 0f, -swing.x * 0.25f);
    }

    // From 0 to 1: over its big wheels, until whatever was in it is out.
    public void Tip(float much) => Tilt.localRotation = Quaternion.Euler(-Tipped * much, 0f, 0f);
}
