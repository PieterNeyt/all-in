using UnityEngine;

// A friend turns sideways and is as flat as a card. Then he folds, crease by crease, into a spider that keeps his face outside, and goes up the wall and over the ceiling above you, and lets himself down.
public class PaperAct : TripAct
{
    public const float Long = 11f;
    const float Flat = 0.75f, Sideways = 1.1f, Folds = 2.9f, Drops = 4.95f, Lands = 5.25f, Runs = 5.4f, Stops = 7.9f, Falls = 8.35f, Rolls = 9.1f, Unfolds = 10.3f;
    const float Fold = 0.24f, Stride = 0.6f, Most = 20f, Climbs = 3.4f, Reached = 5.2f, Before = 0.95f, Grows = 1.2f, Nearest = 1.6f;
    const int Links = 12;

    TripDouble friend;
    PaperSpider spider;
    PaperWay way;
    Light lamp;
    Vector3 feet, toYou;
    float size, off, reach, beside;
    readonly Matrix4x4[] thread = new Matrix4x4[Links];

    // Everything that takes long. Shows nothing.
    public override void Prepare()
    {
        for (int i = 0; i < Crew.Most; i++) TripCast.Remove(new PaperSpider((Speaker)i, transform).Root);
    }

    public override void Begin(Tripping trip)
    {
        Transform eye = trip.View.transform;
        friend = TripCast.Choose(trip, 1)[0];
        // Where a wall is behind him that he can climb: near, wide, and nothing before it.
        float best = float.MaxValue, aside = 0f;
        for (int i = -4; i <= 4; i++)
        {
            Vector3 ahead = Quaternion.Euler(0f, i * 8f, 0f) * TripPlace.Flat(eye.forward), side = Vector3.Cross(Vector3.up, ahead) * 0.45f, low = new Vector3(eye.position.x, TripPlace.You(trip).transform.position.y + 0.45f, eye.position.z);
            float free = TripPlace.Free(low, ahead, 30f), cost = Mathf.Abs(free - 5.2f) + Mathf.Abs(i) * 0.5f;
            foreach (Vector3 from in new[] { low + side, low - side, low + Vector3.up * 0.6f, eye.position + Vector3.up * 0.6f }) cost += Mathf.Min(3f, Mathf.Abs(TripPlace.Free(from, ahead, 30f) - free));
            if (cost < best) (best, aside) = (cost, i * 8f);
        }
        feet = friend.Real != null ? TripPlace.From(eye, friend.Root.transform.position, Nearest) : TripPlace.Stand(trip, aside, 2.1f, 3.6f);
        toYou = TripPlace.Flat(eye.position - feet);
        spider = new PaperSpider(friend.Who, transform);
        size = spider.Tall / 1.75f;
        (off, reach) = (0.27f * size, 0.66f * size);
        // Where the ceiling is too high or cannot be touched, he jumps at you from the wall.
        Vector3 chest = feet + Vector3.up;
        float toWall = TripPlace.Free(chest, -toYou, 30f), high = 1f + TripPlace.Free(chest - toYou * Mathf.Max(0f, toWall - 0.5f), Vector3.up, 30f), you = Vector3.ProjectOnPlane(eye.position - feet, Vector3.up).magnitude;
        way = new PaperWay(feet, -toYou, toWall, high, toWall + you - Before, trip.IsCalm ? 6f : high > Reached ? toWall + Climbs : Most);
        // The lamp on the side where there is room for it.
        Vector3 right = Vector3.Cross(Vector3.up, toYou);
        float one = TripPlace.Free(eye.position, right, 1.4f), other = TripPlace.Free(eye.position, -right, 1.4f);
        beside = one >= other ? one - 0.3f : 0.3f - other;
        lamp = TripCast.Lamp(transform, new Color(1f, 0.93f, 0.8f), 6f);
    }

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Long / length;
        Transform eye = trip.View.transform;
        trip.Look.Color = Mathf.Max(trip.Look.Color, 0.25f * TripCast.Ease(t, 0f, 2f) * TripCast.Ease(t, Long, Long - 1f));
        bool isFlesh = t < Flat;
        if (isFlesh) Press(t, eye);
        friend.Root.SetActive(isFlesh);
        if (!isFlesh) friend.Follow();
        spider.Show(!isFlesh);
        if (!isFlesh) Paper(t, trip);
        Vector3 him = isFlesh ? feet + Vector3.up * 1.2f : spider.Root.transform.position;
        float crawls = TripCast.Ease(t, Runs, Runs + 0.8f) * (1f - TripCast.Ease(t, Falls, Falls + 0.5f));
        // A little beside you, or card has no shape.
        lamp.transform.position = Vector3.Lerp(him, eye.position + Vector3.Cross(Vector3.up, toYou) * beside, 0.5f - 0.28f * crawls) + Vector3.up * 0.25f;
        lamp.intensity = Mathf.Lerp(2.2f + 1.6f * crawls, 1f, TripCast.Ease(t, Falls - 0.15f, Falls + 0.2f)) * TripCast.Ease(t, 0f, 0.8f) * TripCast.Ease(t, Long, Long - 0.4f);
    }

    // He stands stiff with his arms wide, and the depth goes out of him.
    void Press(float t, Transform eye)
    {
        friend.Follow();
        if (friend.Real != null) friend.Root.transform.position = Vector3.Lerp(friend.Root.transform.position, feet, TripCast.Ease(t, 0f, Flat));
        else friend.Walk(TripPlace.AwayFromHim(feet), toYou, 0f, t);
        friend.Root.transform.localScale = Vector3.one;
        friend.LookAt(eye.position, 1f - TripCast.Ease(t, 0.1f, 0.4f));
        friend.Spread(TripCast.Ease(t, 0.05f, 0.5f));
        Transform root = friend.Root.transform;
        root.rotation = Quaternion.Slerp(root.rotation, Quaternion.LookRotation(toYou), TripCast.Ease(t, 0f, 0.5f));
        root.localScale = new Vector3(1f, 1f, Mathf.Lerp(1f, 0.012f, TripCast.Ease(t, 0.42f, Flat)));
    }

    // How many steps of all legs he has made.
    float Clock(float t)
    {
        float walked = 0.3f * TripCast.Ease(t, Runs, Runs + 0.55f) + 0.42f * TripCast.Ease(t, Runs + 0.75f, Runs + 1.45f) + 0.28f * TripCast.Ease(t, Runs + 1.65f, Stops);
        return way.Length / Stride * walked;
    }

    // Where leg i stands after so many steps.
    Vector3 Home(int i, float clock)
    {
        Vector2 out1 = PaperSpider.Out(i) * reach;
        return way.On(Mathf.Clamp(clock * Stride, 0f, way.Length) + out1.y, out _, out _) + way.Across * out1.x;
    }

    void Paper(float t, Tripping trip)
    {
        Transform eye = trip.View.transform;
        // A card that turns: its side, its empty back, and round again.
        float round = 90f * TripCast.Ease(t, Sideways - 0.25f, Sideways + 0.55f) + 90f * TripCast.Ease(t, Sideways + 0.85f, Sideways + 1.2f) + 180f * TripCast.Snap(t, Sideways + 1.4f, 0.75f);
        // First the legs, two by two, then the trunk in three behind the face.
        for (int i = 0; i < PaperSpider.Legs; i++) spider.Leg[i] = Creased(t, Folds + 0.55f + (7 - i) / 2 * 0.2f + i % 2 * 0.07f) * (1f - Creased(t, Unfolds + i * 0.02f));
        for (int i = 0; i < 3; i++) spider.Trunk[i] = Creased(t, Folds + (2 - i) * 0.24f) * (1f - Creased(t, Unfolds + 0.1f + i * 0.05f));
        spider.Gapes = Mathf.Max(0.5f * Mathf.Exp(-6f * Mathf.Abs(t - Lands - 0.2f)), TripCast.Snap(t, Rolls + 0.55f, 0.35f)) * (1f - TripCast.Ease(t, Unfolds, Unfolds + 0.2f));

        // Upright, facing you, sinking to where his legs are long enough.
        float sinks = TripCast.Ease(t, Folds + 0.5f, Folds + 1.7f), drops = Mathf.Pow(Mathf.Clamp01((t - Drops) / (Lands - Drops)), 2f);
        Vector3 stands = feet + Vector3.up * Mathf.Lerp(spider.FaceHigh, 0.78f * size + 0.35f, sinks) + toYou * (0.1f * sinks);
        Quaternion upright = Quaternion.AngleAxis(round, Vector3.up) * Quaternion.LookRotation(toYou);
        float shiver = trip.IsCalm ? 0f : 3f * Mathf.Sin(t * 31f) * Mathf.Exp(-9f * Mathf.Repeat(t - Folds, 0.2f)) * (t > Folds && t < Drops ? 1f : 0f);
        upright *= Quaternion.Euler(-6f * sinks, 0f, shiver);

        // The farther away, the bigger: he never gets less.
        spider.Size = 1f + Grows * TripCast.Ease(t, Runs, Stops) * (1f - TripCast.Ease(t, Falls, Falls + 0.25f));
        (off, reach) = (0.27f * size * spider.Size, 0.66f * size * spider.Size);
        float clock = Clock(t);
        Vector3 body = way.Body(clock * Stride, off, out Vector3 away, out Vector3 along);
        // He knocks flat on the floor and comes up again.
        body -= away * (off * 0.55f * Mathf.Exp(-7f * Mathf.Max(0f, t - Lands)) * drops);
        Vector3 face = Vector3.Lerp(stands, body, drops);
        Quaternion turn = Quaternion.Slerp(upright, Quaternion.LookRotation(away, along), drops);
        // On a thread, upside down, until he hangs before your face. Then he comes round.
        float falls = TripCast.Snap(t, Falls, 0.7f), lets = Mathf.Clamp01((t - Falls) / 0.25f);
        Vector3 level = TripPlace.Flat(body - eye.position), ends = eye.position + level * Before + Vector3.up * 0.12f;
        if (t > Falls)
        {
            face = Vector3.Lerp(body, ends, falls) + Vector3.down * Mathf.Max(0f, falls - 1f);
            Quaternion facing = Quaternion.LookRotation(eye.position - face);
            turn = Quaternion.Slerp(turn, facing * Quaternion.Euler(0f, 0f, 180f - 180f * TripCast.Ease(t, Rolls, Rolls + 0.75f)), lets);
        }
        // Flat again, and then only a line.
        float gone = TripCast.Ease(t, Unfolds + 0.2f, Long - 0.05f);
        turn *= Quaternion.Euler(0f, 90f * gone, 0f);
        Hang(trip, body, face - turn * Vector3.forward * (0.03f * size), t > Falls ? 1f - gone : 0f);
        spider.Away = Vector3.Slerp(turn * Vector3.forward, away, t < Falls ? drops : 1f - lets).normalized;

        for (int i = 0; i < PaperSpider.Legs; i++)
        {
            Vector2 out1 = PaperSpider.Out(i) * reach;
            Vector3 hangs = face + turn * new Vector3(out1.x * 1.3f, out1.y * 1.3f + 0.03f * Mathf.Sin(t * 5f + i * 2f), -off * (1f - 0.8f * lets));
            // Four are always on the ground.
            float phase = clock + (i % 2 == i / 2 % 2 ? 0f : 0.5f), n = Mathf.Floor(phase), f = Mathf.Clamp01((phase - n) / 0.5f), first = n - phase + clock;
            Vector3 stood = Vector3.Lerp(Home(i, Mathf.Max(0f, first - 0.25f)), Home(i, first + 0.75f), Mathf.SmoothStep(0f, 1f, f)) + away * (Mathf.Sin(f * Mathf.PI) * 0.13f * size);
            if (clock <= 0f) stood = Home(i, 0f);
            spider.Feet[i] = Vector3.Lerp(hangs, stood, drops * (1f - lets));
        }
        spider.Pose(TripPlace.AwayFromHim(face), turn);
    }

    void Hang(Tripping trip, Vector3 from, Vector3 to, float share)
    {
        Vector3 top = from + Vector3.up * off, step = (Vector3.Lerp(top, to, share) - top) / Links;
        if (step.sqrMagnitude < 1e-6f) return;
        for (int i = 0; i < Links; i++) thread[i] = Matrix4x4.TRS(top + step * i, Quaternion.LookRotation(step, Vector3.forward), new Vector3(0.6f, 0.6f, step.magnitude));
        Graphics.RenderMeshInstanced(new RenderParams(TripSkins.Now.Clay) { camera = trip.View, receiveShadows = true, worldBounds = new Bounds(to, Vector3.one * 14f) }, TripSkins.Now.Cord, 0, thread);
    }

    // Quick, a hair too far, and still.
    static float Creased(float t, float from) => TripCast.Snap(t, from, Fold * 1.6f);

    public override void End(Tripping trip)
    {
        friend.Gone();
        TripCast.Remove(spider.Root);
        TripCast.Remove(lamp.gameObject);
    }
}
