using UnityEngine;

// A body on hands and knees in a duct, seen by others and by himself. After Gait, that only knows people who stand.
public class CrawlPose
{
    // Metres: how high the hips are, how far they come behind the eyes, a stroke, and what lies on the floor. Degrees: how flat the back lies.
    const float Hips = 0.4f, Stroke = 0.42f, Palm = 0.035f, Knee = 0.07f, Ankle = 0.075f, Flat = 76f, Follows = 0.35f, Every = 0.55f;

    readonly Player who;
    readonly Walker walker;
    readonly Face face;
    float much, heading, headingSpeed, went, sounded;
    Vector3 last;

    public CrawlPose(Player who)
    {
        this.who = who;
        (walker, face) = (who.GetComponentInChildren<Walker>(true), who.GetComponentInChildren<Face>(true));
    }

    static float Side(int i) => i == 0 ? -1f : 1f;

    public void Step(bool isIn, Transform duct, float delta)
    {
        if (!isIn && much == 0f) return;
        Vector3 place = who.transform.position;
        float view = who.transform.eulerAngles.y;
        if (much == 0f) (heading, headingSpeed, last, sounded) = (view, 0f, place, 0f);
        much = Mathf.MoveTowards(much, isIn ? 1f : 0f, delta * 4f);
        if (!who.gameObject.activeSelf || delta <= 0f) return;
        // Along the duct, whichever way he looks: across it he does not fit.
        float along = duct.eulerAngles.y, wanted = along + Mathf.Round(Mathf.DeltaAngle(along, view) / 90f) * 90f;
        Vector3 into = duct.InverseTransformPoint(place);
        bool isAcross = into.z > DuctShape.Leg - DuctShape.Low.Half && into.x > 0.25f && into.x < DuctShape.Wide - 0.25f, isStraight = into.z < DuctShape.Leg - DuctShape.Low.Half || into.z > DuctShape.Leg + DuctShape.Low.Half;
        if (isAcross) wanted = along + (Mathf.DeltaAngle(along, view) >= 0f ? 90f : -90f);
        else if (isStraight) wanted = along + (Mathf.Abs(Mathf.DeltaAngle(along, view)) < 90f ? 0f : 180f);
        if (isIn) heading = Mathf.SmoothDampAngle(heading, wanted, ref headingSpeed, Follows, 720f, delta);
        float moved = (place - last).magnitude;
        last = place;
        if (moved < 0.5f) went += moved;
        if (isIn && went - sounded > Every)
        {
            sounded = went;
            Mixer.Here.Play("Crawl", place, 0.45f).pitch = who.Physique.Pitch;
        }
        float share = Mathf.SmoothStep(0f, 1f, much), beat = went / Stroke * Mathf.PI, size = who.Physique.Eye / Physique.Thin.Eye;
        Quaternion ahead = Quaternion.Euler(0f, heading, 0f);
        // Where Gait has the hands and feet now, from where they go down.
        var hands = new Vector3[2];
        var feet = new Vector3[2];
        for (int i = 0; i < 2; i++) (hands[i], feet[i]) = (walker.Arms[i].End.position, walker.Legs[i].End.position);
        Transform back = walker.Body;
        float torso = Vector3.Distance(back.position, (walker.Arms[0].Upper.position + walker.Arms[1].Upper.position) / 2f);
        Vector3 hips = place + ahead * new Vector3(0.025f * Mathf.Sin(beat), Mathf.Max(Hips * size, 0.33f) + 0.012f * Mathf.Sin(2f * beat), -torso * 0.9f - 0.08f);
        back.SetPositionAndRotation(Vector3.Lerp(back.position, hips, share), Quaternion.Slerp(back.rotation, ahead * Quaternion.Euler(Flat, 0f, 0f) * Quaternion.Euler(0f, 4f * Mathf.Sin(beat), 0f), share));
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb leg = walker.Legs[i], arm = walker.Arms[i];
            // An arm goes with the knee of the other side.
            float swing = Mathf.Sin(beat + i * Mathf.PI), lifts = Mathf.Max(0f, Mathf.Cos(beat + i * Mathf.PI));
            float thigh = leg.Lower.localPosition.magnitude, shin = leg.End.localPosition.magnitude;
            Vector3 hip = leg.Upper.position;
            var knee = new Vector3(hip.x, place.y + Knee + 0.03f * lifts, hip.z);
            float down = hip.y - knee.y, forward = Mathf.Sqrt(Mathf.Max(0f, thigh * thigh - down * down));
            knee += ahead * Vector3.forward * Mathf.Clamp(-0.12f * swing, -forward, forward);
            Vector3 foot = knee - ahead * Vector3.forward * (shin * 0.98f);
            foot.y = place.y + Ankle + 0.02f * lifts;
            leg.Reach(Vector3.Lerp(feet[i], foot, share), Vector3.down + ahead * Vector3.forward * 0.6f, ahead * Vector3.forward);
            leg.End.rotation = Quaternion.Slerp(leg.End.rotation, ahead * Quaternion.Euler(78f, 0f, 0f), share);
            Vector3 hand = arm.Upper.position + ahead * new Vector3(Side(i) * -0.05f, 0f, 0.1f + 0.13f * swing);
            hand.y = place.y + Palm + 0.05f * Mathf.Max(0f, Mathf.Cos(beat + i * Mathf.PI));
            // The wrist is above the palm that lies flat.
            arm.Reach(Vector3.Lerp(hands[i], hand + Vector3.up * 0.05f - ahead * Vector3.forward * 0.05f, share), ahead * new Vector3(Side(i) * 0.1f, 0.2f, -1f), ahead * Vector3.forward);
            arm.End.rotation = Quaternion.Slerp(arm.End.rotation, ahead * Quaternion.Euler(-82f, Side(i) * -8f, 0f), share);
        }
        if (share > 0.5f) LooksAhead(ahead);
    }

    void LooksAhead(Quaternion ahead)
    {
        walker.Head.rotation = Quaternion.RotateTowards(ahead, who.Eye.rotation, 70f);
        for (int i = 0; i < 2; i++) face.Eyes[i].localRotation = face.EyeRest[i];
    }
}
