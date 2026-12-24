using UnityEngine;

// Flat on the bed: the back, the heels and the hands lie on the mattress. The ropes of BedroomNight are laid over exactly this.
public static class TiedBody
{
    const float Sinks = 0.012f, Heel = 0.06f, Wrist = 0.035f, BesideHips = 0.075f, Apart = 0.05f, ToesDown = 24f, ToesOut = 14f;

    // Head is where it lies on the mattress, looking at the feet. Tall is from the feet to the eyes. After Gait, that lets him stand.
    public static void Lie(Walker body, Transform head, float tall)
    {
        Vector3 toFeet = head.forward, on = head.position - Vector3.up * Sinks;
        Quaternion lies = head.rotation * Quaternion.Euler(-90f, 0f, 0f);
        body.transform.SetPositionAndRotation(on + Vector3.up * Girth.Back(body) + toFeet * tall, lies);
        body.Body.localRotation = Quaternion.identity;
        for (int i = 0; i < 2; i++)
        {
            Vector3 aside = body.transform.right * (i == 0 ? -1f : 1f);
            Walker.Limb leg = body.Legs[i], arm = body.Arms[i];
            leg.Reach(Down(leg, 0.99f) + aside * Apart + Vector3.up * Heel, Vector3.up, Vector3.up);
            leg.End.rotation = lies * Quaternion.Euler(ToesDown, i == 0 ? -ToesOut : ToesOut, 0f);
            Vector3 wrist = Down(arm, 0.93f);
            wrist += aside * (Mathf.Max(Girth.Hips(body) + BesideHips, Mathf.Abs(arm.Upper.localPosition.x) + 0.02f) - Vector3.Dot(wrist - body.transform.position, aside)) + Vector3.up * Wrist;
            arm.Reach(wrist, aside, Vector3.up);
            arm.End.rotation = lies;
        }

        Vector3 Down(Walker.Limb limb, float much)
        {
            Vector3 at = limb.Upper.position + toFeet * (much * (limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude));
            at.y = on.y;
            return at;
        }
    }
}
