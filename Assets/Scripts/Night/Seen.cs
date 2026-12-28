using UnityEngine;

// How somebody looks to the others where his own view is no guide: what he lies on, what he has on his head, and what his hands are at. After Gait.
public static class Seen
{
    static float Side(int i) => i == 0 ? -1f : 1f;

    // The head goes as far with the eyes as a neck goes, and the eyes do some of the rest. For whoever lies: Gait only knows people who stand.
    const float Neck = 55f, EyesAside = 24f, EyesUp = 16f;

    public static void Face(Walker body, Face face, Quaternion view)
    {
        body.Head.rotation = Quaternion.RotateTowards(body.transform.rotation, view, Neck);
        Vector3 to = Quaternion.Inverse(body.Head.rotation) * view * Vector3.forward;
        float aside = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -EyesAside, EyesAside), up = Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -EyesUp, EyesUp);
        for (int i = 0; i < 2; i++) face.Eyes[i].localRotation = Quaternion.Euler(-up, aside, 0f) * face.EyeRest[i];
    }

    // Under the ropes: hips, knees and feet, each in its own time, and hands that flap. Much is from 0 to 1.
    public static void Wriggle(Walker body, float much, float time)
    {
        body.transform.rotation *= Quaternion.Euler(0f, Mathf.Sin(time * 7f) * 2.5f * much, Mathf.Sin(time * 5.3f) * 1f * much);
        for (int i = 0; i < 2; i++)
        {
            float knee = Mathf.Max(0f, Mathf.Sin(time * 9f + i * Mathf.PI)) * much;
            body.Legs[i].Upper.localRotation *= Quaternion.Euler(-3f * knee, 0f, 0f);
            body.Legs[i].Lower.localRotation *= Quaternion.Euler(5f * knee, 0f, 0f);
            // The toes also when he lies still: now and then.
            body.Legs[i].End.localRotation *= Quaternion.Euler(Mathf.Sin(time * 13f + i * 2f) * (22f * much + 5f * Mathf.Max(0f, Mathf.Sin(time * 0.7f + i))), 0f, 0f);

            body.Arms[i].End.localRotation *= Quaternion.Euler(-Mathf.Abs(Mathf.Sin(time * 7.5f + i)) * 35f * much, 0f, 0f);
        }
    }

    // The two lenses of the model, from its middle and above its underside.
    const float Lens = 0.036f, LensHigh = 0.042f, Before = 0.036f;

    public static void Wear(Walker body, Face face, Transform goggles)
    {
        Vector3 left = face.Eyes[0].position, right = face.Eyes[1].position;
        float size = (right - left).magnitude / (2f * Lens);
        goggles.localScale = Vector3.one * size;
        goggles.SetPositionAndRotation((left + right) / 2f + body.Head.rotation * new Vector3(0f, -LensHigh, Before) * size, body.Head.rotation);
    }

    // Both hands at what he looks at, pulling in turn: a rope, a lock.
    public static void Work(Walker body, Vector3 eye, Quaternion view, float time)
    {
        for (int i = 0; i < 2; i++)
        {
            float pull = Mathf.Max(0f, Mathf.Sin(time * 6f + i * Mathf.PI));
            Quaternion hand = Quaternion.LookRotation(new Vector3(-0.15f * Side(i), 0.45f, 1f), new Vector3(0.9f * Side(i), -0.2f, -0.45f));
            Vector3 shoulder = body.Arms[i].Upper.position, way = (eye + view * new Vector3(Side(i) * 0.08f, -0.05f, 1f) - shoulder).normalized;
            body.Has(i, shoulder + way * (body.ArmLength * (1.05f - 0.35f * pull)), view * hand, false);
        }
    }

    // How much shorter he makes himself below a bench: the knees come up.
    public const float Curled = 0.22f;
    // Degrees, through a hole that is narrower than shoulders.
    const float Sideways = 72f;

    public static void Curl(Walker body, Vector3 toFeet)
    {
        foreach (Walker.Limb leg in body.Legs)
        {
            leg.Reach(leg.End.position - toFeet * Curled, Vector3.up, Vector3.up);
            leg.End.rotation = body.transform.rotation;
        }
    }

    // Turned aside and bent at the knees, with the feet where they stand, the arms before the belly and the face still ahead.
    public static void Narrow(Walker body, float much, float down)
    {
        float turn = Sideways * much;
        Quaternion ahead = body.Head.rotation;
        Vector3 forward = Quaternion.AngleAxis(turn, Vector3.up) * body.transform.forward;
        var feet = System.Array.ConvertAll(body.Legs, leg => (leg.End.position, leg.End.rotation));
        body.Body.SetPositionAndRotation(body.Body.position + Vector3.down * (down * much), Quaternion.AngleAxis(turn, Vector3.up) * body.Body.rotation);
        body.Head.rotation = Quaternion.Slerp(body.Head.rotation, ahead, 0.7f);
        for (int i = 0; i < 2; i++)
        {
            Vector3 hangs = body.Arms[i].Upper.position + Vector3.down * (body.ArmLength * 0.86f), middle = body.transform.position;
            hangs = new Vector3(middle.x, hangs.y, middle.z) + body.transform.forward * (i == 0 ? 0.24f : -0.12f);
            body.Arms[i].Reach(Vector3.Lerp(body.Arms[i].End.position, hangs, much), -forward, forward);
            body.Legs[i].Reach(feet[i].position, forward, forward);
            body.Legs[i].End.rotation = feet[i].rotation;
        }
    }

    // In a cupboard the back is against the back: the eyes are at the slit, but the belly would come through the door.
    public static void PutIn(Walker body, Vector3 spot, Vector3 ahead) => body.transform.position = spot - ahead * 0.1f;
}
