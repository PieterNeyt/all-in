using UnityEngine;

// Sits one body down and lets it stand up again, over what Gait has shown. Asked every frame, on every computer by itself.
public class Sitter
{
    const float DownTime = 0.85f, UpTime = 0.7f, Before = 0.2f, Bends = 24f;

    readonly Seating.Shape stood = new Seating.Shape(), sits = new Seating.Shape(), shown = new Seating.Shape();
    SeatKind kind;
    Vector3 place;
    Quaternion heading;
    bool isSitting, wasShown;
    float down;

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // The seat may move along with whoever sits on it.
    public void Sit(SeatKind on, Vector3 at, Quaternion facing)
    {
        (kind, place, heading, isSitting) = (on, at, facing, true);
        // Whoever was never seen on their feet did not come from anywhere.
        if (!wasShown) down = 1f;
    }

    public void Stand() => isSitting = false;

    // Look is to the right and up, in degrees from the way the seat faces.
    public void Show(Walker walker, Vector2 look, float delta)
    {
        down = Mathf.MoveTowards(down, isSitting ? 1f : 0f, delta / (isSitting ? DownTime : UpTime));
        // Sitting down starts where they stood; getting up ends where Gait has them by now.
        if (!isSitting || down <= 0f || !wasShown) stood.Read(walker);
        wasShown = true;
        if (down <= 0f) return;
        Seating.Work(sits, walker, kind, place, heading, look, Time.time);
        if (down >= 1f)
        {
            sits.Put(walker);
            return;
        }
        Vector3 up = heading * Vector3.up, bend = Vector3.Lerp(stood.Turn * Vector3.right, heading * Vector3.right, Ease(down / 0.4f)).normalized;
        shown.Hips = Between(stood.Hips, sits.Hips);
        shown.Turn = Quaternion.AngleAxis(Bends * Mathf.Sin(Mathf.Clamp01((down - 0.2f) / 0.8f) * Mathf.PI), bend) * Quaternion.Slerp(stood.Turn, sits.Turn, Ease(down / 0.55f));
        shown.Head = Quaternion.Slerp(stood.Head, sits.Head, Ease(down / 0.6f));
        float hands = Ease((down - 0.4f) / 0.6f), floor = Vector3.Dot(stood.Ankles[0], up);
        for (int i = 0; i < 2; i++)
        {
            // One foot after the other to just before the seat, and what does not reach the floor comes up last.
            float step = Ease((down - 0.17f * i) / 0.42f), lift = Ease((down - 0.62f) / 0.38f);
            Vector3 end = sits.Ankles[i], on = end + up * (Mathf.Min(floor, Vector3.Dot(end, up)) - Vector3.Dot(end, up));
            shown.Ankles[i] = Vector3.Lerp(Vector3.Lerp(stood.Ankles[i], on, step) + up * 0.07f * Mathf.Sin(step * Mathf.PI), end, lift);
            shown.Feet[i] = Quaternion.Slerp(stood.Feet[i], sits.Feet[i], step);
            shown.Knees[i] = Vector3.Slerp(stood.Knees[i], sits.Knees[i], step);
            shown.Hands[i] = Vector3.Lerp(Carried(stood.Hands[i]), sits.Hands[i], hands);
            shown.Palms[i] = Quaternion.Slerp(stood.Palms[i], sits.Palms[i], hands);
            shown.Elbows[i] = Vector3.Slerp(stood.Elbows[i], sits.Elbows[i], hands);
        }
        shown.Put(walker);

        // The arms hang along with the body that turns and goes down.
        Vector3 Carried(Vector3 hand) => shown.Hips + shown.Turn * (Quaternion.Inverse(stood.Turn) * (hand - stood.Hips));
    }

    // First in front of the seat, then back and down on it.
    Vector3 Between(Vector3 from, Vector3 to)
    {
        Vector3 up = heading * Vector3.up, front = to + heading * Vector3.forward * Before;
        float t = Ease(down / 0.9f), lower = Ease((down - 0.3f) / 0.7f);
        Vector3 along = Vector3.Lerp(Vector3.Lerp(from, front, t), Vector3.Lerp(front, to, t), t);
        return along + up * (Mathf.Lerp(Vector3.Dot(from, up), Vector3.Dot(to, up), lower) - Vector3.Dot(along, up));
    }
}
