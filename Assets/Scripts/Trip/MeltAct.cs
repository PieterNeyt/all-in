using System.Collections.Generic;
using UnityEngine;

// Your friends stand still and are never seen to move. Every time you blink, or look away, they are closer and their faces have run down further.
// Where they stood somebody stays behind, and one of those turns his head.
public class MeltAct : TripAct
{
    const int Most = 3, Left = 4;
    // Seconds: how long the eyes are shut, how long somebody must be out of sight, when the head turns and for how long.
    const float Shut = 0.13f, Falls = 0.09f, Away = 0.35f, Turns = 8.5f, Turning = 2.3f;
    const float Step = 0.6f, Nearest = 1.05f, NearestCalm = 1.7f, Last = 0.8f, LastCalm = 1.3f;

    // When you blink. Faster and faster.
    static readonly float[] Blinks = { 1.3f, 3f, 4.6f, 6f, 7.2f, 8.2f, 11f, 12.2f };
    // After every change: how far gone a face is.
    static readonly float[] Gone = { 0f, 0f, 0.2f, 0.42f, 0.68f, 0.88f, 1f };

    static readonly float[] Fars = { 2.6f, 3.4f, 4.2f };

    // By number of the Speaker.
    public TripCopy[] Bodies;

    class One
    {
        public TripCopy Body;
        public Vector3 Feet;
        public float Turn, Nearer, Seen, Mouth;
        public int Changes;
        public bool IsAway;
    }

    readonly List<One> all = new List<One>();
    readonly List<TripCopy> copies = new List<TripCopy>();
    Transform root;
    float before;
    int blinked, left;
    Quaternion necked;

    public override void Begin(Tripping trip)
    {
        root = new GameObject("Trip friends").transform;
        (before, blinked, left) = (0f, 0, 0);
        all.Clear();
        copies.Clear();
        foreach (TripCopy body in TripCopy.Cast(trip, Bodies, Most, root)) all.Add(new One { Body = body, Feet = body.transform.position, Turn = body.transform.eulerAngles.y });
        // Whoever stays behind is there already, so that nothing has to be made during the trip.
        for (int i = 0; i < Left && all.Count > 0; i++)
        {
            TripCopy copy = Instantiate(Bodies[(int)all[i % all.Count].Body.Who], root);
            copy.HeadPlace = copy.Head.transform.localPosition;
            copy.gameObject.SetActive(false);
            copies.Add(copy);
        }
    }

    public override void End(Tripping trip)
    {
        foreach (One one in all) one.Body.Drop();
        Destroy(root.gameObject);
    }

    static float Lids(float since) => since < -Falls || since > Shut + Falls * 2f ? 0f : since < 0f ? 1f + since / Falls : since < Shut ? 1f : 1f - (since - Shut) / (Falls * 2f);

    public override void Show(Tripping trip, float at, float length)
    {
        float delta = Mathf.Max(0f, at - before);
        before = at;
        float shut = Lids(at - (length - Shut));
        foreach (float blink in Blinks) shut = Mathf.Max(shut, Lids(at - blink));
        TripCopy.Shut(shut);
        // In the middle of a blink, when the lids are surely there.
        bool isBlind = blinked < Blinks.Length && at >= Blinks[blinked] + Shut * 0.6f;
        if (isBlind) blinked++;

        Vector3 eye = trip.View.transform.position;
        for (int i = 0; i < all.Count; i++)
        {
            One one = all[i];
            one.Seen += delta;
            bool isAway = !TripCopy.IsInView(trip.View, one.Body.transform.position, 0.7f);
            if (!isAway) one.IsAway = false;
            else if (!one.IsAway) (one.IsAway, one.Seen) = (true, 0f);
            // Once for every time you look away.
            bool isUnseen = isAway && one.Seen > Away && one.Seen - delta <= Away;
            if (isBlind || isUnseen) Change(trip, one, i, eye);
            Live(one, i, at, delta, eye);
            if (blinked == Blinks.Length && i == 0) one.Body.Head.Open(Mathf.SmoothStep(0f, 1.5f, (at - Blinks[Blinks.Length - 1] - 0.35f) / 1.1f));
        }
        foreach (TripCopy copy in copies)
            if (copy.gameObject.activeSelf && (blinked == Blinks.Length || TripCopy.IsAtDemon(trip.View, copy.transform.position))) copy.gameObject.SetActive(false);
        TurnHead(at, eye);
    }

    // Nobody sees this.
    void Change(Tripping trip, One one, int number, Vector3 eye)
    {
        TripCopy body = one.Body;
        int now = ++one.Changes;
        // The last time you look there is only one.
        bool isLast = blinked == Blinks.Length;
        body.gameObject.SetActive(body.IsThere && (!isLast || number == 0));
        if (!body.gameObject.activeSelf) return;
        if (now >= 2 && (now + number) % 2 == 0 && left < copies.Count) Leave(trip, body);

        if (body.Friend != null)
        {
            body.Follow();
            (one.Feet, one.Turn) = (body.transform.position, body.transform.eulerAngles.y);
        }
        // Wherever you look, there he is.
        if (isLast && TripCopy.Floor(trip, 0f, trip.IsCalm ? LastCalm : Last, out Vector3 ahead)) one.Feet = ahead;
        Vector3 way = Vector3.ProjectOnPlane(eye - one.Feet, Vector3.up);
        float nearest = (trip.IsCalm ? NearestCalm : Nearest) + 0.45f * number, room = Mathf.Max(0f, way.magnitude - nearest);
        if (now >= 2) one.Nearer = Mathf.Min(one.Nearer + Step * (trip.IsCalm ? 0.4f : 1f), room);
        if (isLast) one.Nearer = room = Mathf.Max(0f, way.magnitude - (trip.IsCalm ? LastCalm : Last));
        Vector3 feet = one.Feet + way.normalized * Mathf.Min(one.Nearer, room);
        if (TripCopy.IsAtDemon(trip.View, feet)) feet = one.Feet;
        float gone = Gone[Mathf.Min(now, Gone.Length - 1)];
        Quaternion heading = Quaternion.Slerp(Quaternion.Euler(0f, one.Turn, 0f), Quaternion.LookRotation(way), Mathf.Clamp01(now * 0.4f));
        if (body.Friend == null || now >= 2) Pose(body, feet, heading, gone, now, number, eye);
        else body.transform.position = feet;
        body.Melt(gone);
        if (isLast) Swallow(body, eye, way.normalized);
    }

    // His neck is as long as it needs to be: the mouth is right before your eyes.
    static void Swallow(TripCopy body, Vector3 eye, Vector3 way)
    {
        Transform head = body.Head.transform;
        Quaternion turn = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, 7f);
        Vector3 mouth = body.transform.position + way * 0.12f;
        head.SetPositionAndRotation(new Vector3(mouth.x, eye.y + 0.03f, mouth.z), turn);
    }

    // Stiff, and a little more wrong every time.
    static void Pose(TripCopy body, Vector3 feet, Quaternion heading, float gone, int now, int number, Vector3 eye)
    {
        body.Head.transform.localRotation = Quaternion.identity;
        body.Stretch(Vector3.zero);
        body.Stand(feet, heading, 9f * gone);
        float scale = body.transform.localScale.y, side = (now + number) % 2 == 0 ? 1f : -1f;
        // The arms come up as if they forgot what for.
        if (gone > 0.5f)
            for (int i = 0; i < 2; i++)
            {
                bool isUp = i == (side > 0f ? 1 : 0) || gone >= 1f;
                Vector3 hand = body.Walker.Hanging(i);
                if (isUp) hand = Vector3.Lerp(hand, body.Walker.Chest + heading * new Vector3((i == 0 ? -0.2f : 0.2f), -0.1f, 0.22f) * scale, 0.75f * gone);
                body.Walker.Hand(i, hand, 0.5f);
                body.Walker.Arms[i].End.localRotation = Quaternion.Euler(isUp ? -52f * gone : -6f, i == 0 ? 14f : -14f, 0f);
            }
        // The neck comes out of the collar, towards you.
        body.Stretch(new Vector3(0.025f * side, 0.03f + 0.2f * gone, 0.05f + 0.1f * gone) * (gone > 0f ? 1f : 0f));
        Transform head = body.Head.transform;
        head.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(eye - head.position, Vector3.up).normalized + Vector3.up * -0.1f * gone) * Quaternion.Euler(0f, 0f, side * (4f + 17f * gone));
    }

    // Only the mouth and the eyes, and they hardly.
    static void Live(One one, int number, float at, float delta, Vector3 eye)
    {
        float voice = one.Body.Voice, wanted = one.Body.IsMelted ? Mathf.Max(voice, 0.12f + 0.12f * Mathf.Sin(at * 1.3f + number * 2f)) : voice;
        one.Mouth = Mathf.MoveTowards(one.Mouth, wanted, delta * (wanted > one.Mouth ? 12f : 6f));
        one.Body.Head.Open(one.Mouth);
        one.Body.Head.LookAt(eye);
    }

    // Where he stood, or where you can see him between the others. The one who will turn his head stands with his back to you.
    void Leave(Tripping trip, TripCopy body)
    {
        TripCopy copy = copies.Find(c => !c.gameObject.activeSelf && c.Who == body.Who);
        if (copy == null) return;
        left++;
        copy.gameObject.SetActive(true);
        copy.Follow(body);
        Vector3 eye = trip.View.transform.position, feet = body.transform.position;
        float widest = 0f;
        foreach (float far in Fars)
            for (float degrees = -40f; degrees <= 40f; degrees += 5f)
            {
                if (!TripCopy.Floor(trip, degrees, far, out Vector3 place)) continue;
                float apart = 40f;
                foreach (One one in all) apart = Mathf.Min(apart, Vector3.Angle(Flat(one.Body.transform.position - eye), Flat(place - eye)));
                foreach (TripCopy other in copies) if (other != copy && other.gameObject.activeSelf) apart = Mathf.Min(apart, Vector3.Angle(Flat(other.transform.position - eye), Flat(place - eye)) * 1.4f);
                // What is straight ahead is seen first.
                apart -= Mathf.Abs(degrees) * 0.12f;
                if (apart > widest) (widest, feet) = (apart, place);
            }
        float turn = copy == copies[0] ? 155f : (left * 47f) % 80f - 40f;
        copy.Head.transform.localRotation = Quaternion.identity;
        copy.Stretch(Vector3.zero);
        copy.Stand(feet, Quaternion.LookRotation(Flat(eye - feet)) * Quaternion.Euler(0f, turn, 0f));
        if (copy == copies[0]) copy.Melt(0f);
    }

    static Vector3 Flat(Vector3 way) => Vector3.ProjectOnPlane(way, Vector3.up);

    // The first who stayed behind is still himself. Slowly he looks at you.
    void TurnHead(float at, Vector3 eye)
    {
        if (copies.Count == 0 || !copies[0].gameObject.activeSelf) return;
        TripHead head = copies[0].Head;
        if (at < Turns)
        {
            necked = head.transform.localRotation;
            return;
        }
        Quaternion to = Quaternion.LookRotation(eye - head.transform.position) * Quaternion.Euler(0f, 0f, 14f);
        // In small jerks, as something that was never oiled.
        float far = Mathf.Clamp01((at - Turns) / Turning), jerky = (Mathf.Floor(far * 9f) + Mathf.SmoothStep(0f, 1f, Mathf.Repeat(far * 9f, 1f) * 2.5f)) / 9f;
        head.transform.rotation = Quaternion.Slerp(head.transform.parent.rotation * necked, to, far >= 1f ? 1f : jerky);
        head.LookAt(eye);
        head.Scream(Mathf.SmoothStep(0f, 1f, (at - Turns - Turning) / 0.5f));
    }
}
