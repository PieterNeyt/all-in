using System;
using UnityEngine;

// The head of whoever is in the finale. The mouse and the stick keep turning it; the film only pulls, and harder the further the thing that matters is out of sight.
public class FinaleLook
{
    // What matters from a moment on, and how long the eyes take to get there. Within the leash, in degrees, nothing pulls hard.
    public struct Aim
    {
        public float At, Lasts, Leash;
        public Func<Vector3> Where;
    }

    const float Steepest = 84f, Rests = 1.3f, Gently = 2.6f, Firmly = 6f;

    readonly Aim[] aims;
    float yaw, pitch, untilPull;

    public FinaleLook(Quaternion turn, params Aim[] aims)
    {
        this.aims = aims;
        (yaw, pitch) = Of(turn * Vector3.forward);
    }

    public Quaternion Turn => Quaternion.Euler(-pitch, yaw, 0f);

    static (float yaw, float pitch) Of(Vector3 way) => (Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Mathf.Clamp(Mathf.Asin(Mathf.Clamp(way.normalized.y, -1f, 1f)) * Mathf.Rad2Deg, -Steepest, Steepest));

    // Turned: how far the player turned the head now, in degrees. Pull: 1, or less for whoever wants it calm.
    public void Show(float t, float delta, Vector3 eye, Vector2 turned, float pull)
    {
        yaw += turned.x;
        pitch = Mathf.Clamp(pitch + turned.y, -Steepest, Steepest);
        untilPull = turned.sqrMagnitude > 0.0001f ? Rests : untilPull - delta;
        if (t < aims[0].At) return;
        (float toYaw, float toPitch) = Of(aims[0].Where() - eye);
        float leash = aims[0].Leash, comes = Mathf.Clamp01((t - aims[0].At) / aims[0].Lasts);
        for (int i = 1; i < aims.Length && t > aims[i].At; i++)
        {
            float share = Mathf.SmoothStep(0f, 1f, (t - aims[i].At) / aims[i].Lasts);
            (float nextYaw, float nextPitch) = Of(aims[i].Where() - eye);
            (toYaw, toPitch, leash) = (Mathf.LerpAngle(toYaw, nextYaw, share), Mathf.Lerp(toPitch, nextPitch, share), Mathf.Lerp(leash, aims[i].Leash, share));
        }
        float offYaw = Mathf.DeltaAngle(yaw, toYaw), offPitch = toPitch - pitch;
        // Sideways counts less when it is steeply above or below you.
        float off = new Vector2(offYaw * Mathf.Cos(toPitch * Mathf.Deg2Rad), offPitch).magnitude;
        float gentle = Gently * Mathf.Clamp01(1f - untilPull), firm = Firmly * Mathf.Clamp01((off - leash) / leash);
        float went = (1f - Mathf.Exp(-(gentle + firm) * pull * delta)) * comes;
        yaw += offYaw * went;
        pitch += offPitch * went;
    }
}
