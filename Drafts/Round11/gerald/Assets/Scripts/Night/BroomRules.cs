using UnityEngine;

// Who is hit by a broom, and how it goes through the air.
public static class BroomRules
{
    const float Reach = 1.9f, Half = 60f;

    // Turn of the one who hits is the way he looks.
    public static bool IsHit(RoomSpot from, RoomSpot who)
    {
        if (from.Room != who.Room || Mathf.Abs(from.At.y - who.At.y) > 1.5f) return false;
        Vector3 to = who.At - from.At;
        to.y = 0f;
        return to.magnitude < Reach && (to.magnitude < 0.4f || Vector3.Angle(Quaternion.Euler(0f, from.Turn, 0f) * Vector3.forward, to) < Half);
    }

    // Degrees, for 0 to 1; negative is up. At rest it stands almost straight.
    public static float Pitch(float swung) => swung < 0.35f ? Mathf.Lerp(-62f, -82f, swung / 0.35f) : swung < 0.6f ? Mathf.Lerp(-82f, 12f, (swung - 0.35f) / 0.25f) : Mathf.Lerp(12f, -62f, Mathf.SmoothStep(0f, 1f, (swung - 0.6f) / 0.4f));

    public static float Aside(float swung) => swung < 0.35f || swung >= 1f ? 0f : Mathf.Sin((swung - 0.35f) / 0.65f * Mathf.PI) * -28f;
}
