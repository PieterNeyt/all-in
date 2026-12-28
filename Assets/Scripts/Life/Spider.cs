using UnityEngine;

// One spider on a thread in the room where you are. She comes down where you do not look, and goes back when you do or when you come close.
public class Spider
{
    enum Is { Away, Falls, Hangs, Climbs }

    const float Down = 0.42f, Up = 1.5f, SeenAt = 8f, Bothers = 1.5f, Bears = 0.45f, SoonestFrom = 2.2f, FarFrom = 7.5f;
    LifePlaces.Drop drop;
    Is state;
    float waits = 8f, length, seen, wanted, stops, speed;

    public bool IsThere => state != Is.Away;

    // Eye and ahead in the room itself.
    public void Move(LifePlaces places, Vector3 eye, Vector3 ahead, float delta)
    {
        switch (state)
        {
            case Is.Away:
                waits -= delta;
                if (waits > 0f || places.Drops.Length == 0) return;
                waits = 1f;
                LifePlaces.Drop one = places.Drops[Random.Range(0, places.Drops.Length)];
                Vector3 to = one.Top + Vector3.down * one.Length - eye;
                float far = to.magnitude, off = Vector3.Angle(ahead, to);
                if (far < SoonestFrom || far > FarFrom || off < 28f || off > 100f) return;
                (drop, state, length, wanted, seen, speed) = (one, Is.Falls, 0.05f, one.Length * 0.35f, 0f, 0f);
                return;
            case Is.Falls:
                // In jerks, with a rest in between.
                stops -= delta;
                speed = Mathf.MoveTowards(speed, stops > 0f || length >= wanted ? 0f : Down, delta * 3f);
                length = Mathf.Min(length + speed * delta, wanted);
                if (length >= wanted && wanted >= drop.Length) (state, waits) = (Is.Hangs, Random.Range(14f, 40f));
                else if (length >= wanted && stops <= 0f) (wanted, stops) = (Mathf.Min(drop.Length, wanted + Random.Range(0.25f, 0.8f)), Random.Range(0.2f, 1.1f));
                break;
            case Is.Hangs:
                waits -= delta;
                if (waits <= 0f) state = Is.Climbs;
                break;
            case Is.Climbs:
                speed = Mathf.Max(0f, Up * (0.75f + 0.5f * Mathf.Sin(Time.time * 17f)));
                length -= speed * delta;
                if (length <= 0f) (state, waits) = (Is.Away, Random.Range(18f, 55f));
                return;
        }
        Vector3 at = drop.Top + Vector3.down * length - eye;
        bool isSeen = at.sqrMagnitude < SeenAt * SeenAt && Vector3.Angle(ahead, at) < 11f;
        seen = isSeen ? seen + delta : Mathf.Max(0f, seen - delta);
        if (seen > Bears || at.sqrMagnitude < Bothers * Bothers) state = Is.Climbs;
    }

    public void Clear() => (state, waits) = (Is.Away, Random.Range(6f, 20f));

    // Straight to its end, for whoever makes a picture.
    public void HangAt(LifePlaces.Drop there) => (drop, state, length, waits, seen) = (there, Is.Hangs, there.Length, 30f, -30f);

    public void Fill(Matrix4x4 room, out Matrix4x4 body, out Matrix4x4 legs, out Matrix4x4 thread)
    {
        float now = Time.time, lean = 0.6f / Mathf.Max(0.6f, length), work = state == Is.Climbs ? 1f : 0f;
        Quaternion swing = Quaternion.Euler(1.6f * lean * Mathf.Sin(now * 1.5f), 0f, 1.3f * lean * Mathf.Sin(now * 1.13f + 1f));
        Vector3 at = drop.Top + swing * Vector3.down * length;
        // She hangs head down and turns with the thread.
        Quaternion turn = swing * Quaternion.Euler(0f, 40f * Mathf.Sin(now * 0.31f) + 25f * Mathf.Sin(now * 0.83f), 0f);
        float fold = 0.8f + 0.09f * Mathf.Sin(now * 1.3f) + work * 0.16f * Mathf.Sin(now * 34f);
        body = room * Matrix4x4.TRS(at, turn, Vector3.one);
        legs = room * Matrix4x4.TRS(at, turn, new Vector3(fold, 1.6f - fold * 0.7f, fold));
        thread = room * Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.up, drop.Top - at), new Vector3(1f, length, 1f));
    }
}
