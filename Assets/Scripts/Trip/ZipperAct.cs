using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Your friend asks if you are okay, turns round, and wears a zipper. Something inside pushes, and is still. Then he bursts, and somebody with your face comes at you. You blink, and he is as he was.
public class ZipperAct : TripAct
{
    public const float Long = 10.5f;
    const float Asks = 0.7f, Turns = 2.2f, Turned = 3.4f, Dies = 3.75f, Tugs = 4.1f, Runs = 4.6f, Down = 5.65f, Opens = 7.1f, Open = 7.9f, Eyes = 7.75f, LooksUp = 7.7f, Bursts = 8.5f, Blinks = 10.35f;
    // He stands this far, and has come this near when he has turned round. In metres.
    const float Near = 1.6f, Far = 2.2f, Close = 1.2f, Pulls = 5f, Bowed = 58f;
    // How far the halves part before he bursts, and how near the face comes, for whoever wants no sudden things not that near.
    const float Parted = 0.26f, Nearest = 0.42f, NearestCalm = 0.75f;
    // In the head: between these two the mouth is pulled out, this far.
    const float UpperLip = 0.086f, LowerLip = 0.058f, Hangs = 0.085f;
    // When, beside which row of the coat, left or right, and how far something pushes from inside.
    static readonly (float at, float row, float side, float far)[] Pushes = { (5.85f, 6.5f, 0f, 0.13f), (6.25f, 8f, 1f, 0.16f), (6.6f, 6f, 0.5f, 0.13f), (6.8f, 8.5f, 0f, 0.19f), (6.88f, 6.5f, 1f, 0.19f) };

    static readonly Lines.Entry words = new Lines.Entry { id = "trip.okay.1", text = "You okay?" };

    TripDouble real, friend, inside;
    ZipSuit suit;
    ZipBurst burst;
    Face face;
    Transform[] shreds;
    readonly List<Vector3> points = new List<Vector3>();
    readonly Vector3[] pushes = new Vector3[Pushes.Length];
    Light lamp;
    Transform[] pupils, lids;
    Quaternion[] pupilRest, lidRest;
    Vector3 feet, start, stop, came;
    Vector2 shaken;
    float small, before;
    bool hasAsked;

    // Everything that takes long. Shows nothing.
    public override void Prepare()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            var one = new TripDouble((Speaker)i);
            _ = new ZipSuit(one);
            ZipBurst.Dress(one, false);
            one.Gone();
        }
    }

    public override void Begin(Tripping trip)
    {
        Transform eye = trip.View.transform;
        TripDouble cast = TripCast.Choose(trip, 1)[0];
        // The real one is not to be seen as long as this one is.
        (real, friend) = cast.Real != null ? (cast, new TripDouble(cast.Who)) : (null, cast);
        if (real != null) real.Root.SetActive(false);
        suit = new ZipSuit(friend);
        shreds = ZipBurst.Dress(friend, false);
        Torn(friend, false);
        burst = null;
        inside = new TripDouble(TripCast.Me(trip));
        face = inside.Root.AddComponent<Face>();
        face.Find();
        face.Show(0f, 0f, 0f, Vector2.zero, 0f);
        ZipBurst.Dress(inside, true);
        Torn(inside, false);
        inside.Root.SetActive(false);
        feet = start = stop = TripPlace.Stand(trip, 0f, Near, Far);
        Vector3 floor = new Vector3(eye.position.x, start.y, eye.position.z), way = TripPlace.Flat(start - floor);
        float off = Vector3.Distance(start, floor);
        while (off - 0.1f > Close && TripPlace.IsFree(floor + way * (off - 0.1f))) off -= 0.1f;
        stop = floor + way * Mathf.Min(off, Vector3.Distance(start, floor));
        (before, shaken) = (0f, Vector2.zero);
        // He has to fit in.
        small = Mathf.Min(1.05f, 0.84f * friend.Head.lossyScale.x / inside.Head.lossyScale.x, 0.95f * Shoulders(friend) / Shoulders(inside));
        inside.Root.transform.localScale = Vector3.one * small;
        foreach (Walker.Limb limb in inside.Walker.Legs.Concat(inside.Walker.Arms)) limb.Upper.gameObject.SetActive(false);
        (pupils, lids) = (new Transform[2], new Transform[2]);
        for (int i = 0; i < 2; i++)
        {
            Transform socket = inside.Head.Find(i == 0 ? "Eye L" : "Eye R");
            (pupils[i], lids[i]) = (socket.Find("Ball"), socket.Find(i == 0 ? "Lid L" : "Lid R"));
        }
        (pupilRest, lidRest) = (System.Array.ConvertAll(pupils, p => p.localRotation), System.Array.ConvertAll(lids, l => l.localRotation));
        lamp = TripCast.Lamp(transform, new Color(1f, 0.85f, 0.68f), 4f);
        hasAsked = false;
    }

    static float Shoulders(TripDouble who) => Vector3.Distance(who.Walker.Arms[0].Upper.position, who.Walker.Arms[1].Upper.position);

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Long / length;
        Transform eye = trip.View.transform;
        if (real != null) real.Follow();
        friend.Follow();
        if (at < 1f || t > Eyes && t < Bursts) Pull(trip, Mathf.Max(0f, at - before));
        before = at;
        if (t >= Asks && !hasAsked) Ask();
        TripCopy.Shut(TripCast.Ease(t, Blinks, Long - 0.06f));
        Vector3 toYou = TripPlace.Flat(eye.position - start);
        if (t >= Bursts)
        {
            Burst(trip, t - Bursts, toYou);
            return;
        }
        Stand(t, eye, toYou);

        // One tug, as if somebody tries it. Then all the way.
        float last = suit.Teeth - 1f, run = Mathf.Clamp01((t - Runs) / (Down - Runs)), slid = last * (0.1f * TripCast.Snap(t, Tugs, 0.3f) + 0.9f * run * run * (2.2f - 1.2f * run)), wide = Parted * TripCast.Ease(t, Opens, Open);
        suit.Open(slid, wide);
        // In at once, and slowly back.
        for (int i = 0; i < Pushes.Length; i++) pushes[i] = new Vector3(Pushes[i].row, Pushes[i].side, Pushes[i].far * Mathf.Clamp01((t - Pushes[i].at) / 0.05f) * Mathf.Exp(-4.5f * Mathf.Max(0f, t - Pushes[i].at - 0.05f)));
        suit.Push(pushes);
        var look = new RenderParams(TripSkins.Now.Clay) { camera = trip.View, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(feet + Vector3.up, Vector3.one * 4f) };
        if (t > Turns) suit.Draw(look, slid, 38f * Mathf.Exp(-3f * Mathf.Max(0f, t - Turned)) * Mathf.Sin(t * 11f) + 24f * Mathf.Exp(-3f * Mathf.Max(0f, t - Down)) * Mathf.Sin(t * 14f) * (t > Tugs ? 1f : 0f));

        bool isThere = t > Runs + 0.25f;
        if (inside.Root.activeSelf != isThere) inside.Root.SetActive(isThere);
        if (isThere) Wear(t, eye, toYou, wide);

        // First light from your side; when he looks up it comes from below.
        float under = TripCast.Ease(t, Open, LooksUp + 0.8f);
        Vector3 right = Vector3.Cross(Vector3.up, toYou);
        lamp.transform.position = Vector3.Lerp(feet + toYou * 0.95f - right * 0.55f + Vector3.up * 2f, inside.Head.position + toYou * 0.72f + right * 0.16f - Vector3.up * 0.16f, under);
        lamp.intensity = Mathf.Lerp(1.5f, 0.8f, under) * TripCast.Ease(t, 0f, 0.6f);
    }

    // Softly to his face, as somebody who hears his name.
    void Pull(Tripping trip, float delta)
    {
        Transform eye = trip.View.transform;
        Vector3 way = friend.Head.TransformPoint(0f, 0.17f, 0f) - eye.position, flat = TripPlace.Flat(way);
        float aside = Vector3.SignedAngle(TripPlace.Flat(eye.forward), flat, Vector3.up), up = Mathf.Asin(way.normalized.y) * Mathf.Rad2Deg - Mathf.Asin(eye.forward.y) * Mathf.Rad2Deg;
        TripPlace.You(trip).Look(new Vector2(aside, up) * (1f - Mathf.Exp(-Pulls * delta)));
    }

    void Ask()
    {
        hasAsked = true;
        words.speaker = friend.Who.ToString();
        if (NightWords.Now != null) NightWords.Now.Read(words, 0);
    }

    // Four steps on the spot, the head first. When the zipper begins nobody is left in him.
    void Stand(float t, Transform eye, Vector3 toYou)
    {
        float Round(float from, float to) => 180f * TripCast.Ease(t, Mathf.Lerp(Turns, Turned, from), Mathf.Lerp(Turns, Turned, to));
        Quaternion faces = Quaternion.LookRotation(toYou);
        feet = Vector3.Lerp(start, stop, Round(0.1f, 0.95f) / 180f);
        // Every step is a little nearer, backwards at the end.
        Vector3 Foot(int i, float turned, float up) => Vector3.Lerp(start, stop, turned / 180f) + faces * Quaternion.Euler(0f, turned, 0f) * new Vector3(friend.Walker.Apart(i), 0f, 0.03f) + Vector3.up * up;
        float left = (Round(0.12f, 0.36f) + Round(0.6f, 0.82f)) / 2f, other = (Round(0.36f, 0.6f) + Round(0.8f, 1f)) / 2f, dead = TripCast.Ease(t, Dies, Dies + 0.35f), jerk = 0f, swing = 0f, pulled = TripCast.Ease(t, Opens, Open);
        foreach ((float when, _, float side, float far) in Pushes)
        {
            float hit = far * 45f * Mathf.Clamp01((t - when) / 0.05f) * Mathf.Exp(-6f * Mathf.Max(0f, t - when - 0.05f));
            (jerk, swing) = (jerk + hit, swing + hit * (0.5f - side));
        }
        float Up(float from, float to) => 0.05f * Mathf.Sin(Mathf.Clamp01(Mathf.InverseLerp(Mathf.Lerp(Turns, Turned, from), Mathf.Lerp(Turns, Turned, to), t)) * Mathf.PI);
        float heading = Round(0.1f, 0.95f), breath = Mathf.Sin(t * 1.9f) * (1f - dead);
        friend.Walker.Stand(feet, faces * Quaternion.Euler(0f, heading, 0f), Foot(0, left, Up(0.12f, 0.36f) + Up(0.6f, 0.82f)), Foot(1, other, Up(0.36f, 0.6f) + Up(0.8f, 1f)), Quaternion.Euler(1f + breath * 0.6f + 5f * dead + 4f * pulled - jerk, swing * 1.5f, 2f * dead + swing), breath * 0.002f - 0.035f * dead);
        for (int i = 0; i < 2; i++)
        {
            friend.Walker.Open(i);
            friend.Walker.Hand(i, friend.Walker.Hanging(i) + friend.Root.transform.forward * (0.05f * dead) + friend.Root.transform.right * ((i * 2 - 1) * 0.012f * jerk));
        }
        Quaternion straight = friend.Body.rotation;
        friend.LookAt(eye.position, 1f, 7f * TripCast.Ease(t, Asks, Asks + 0.5f));
        Quaternion ahead = straight * Quaternion.Euler(0f, 32f * TripCast.Ease(t, Turns - 0.2f, Turns + 0.3f) * (1f - TripCast.Ease(t, Turned - 0.5f, Turned)), 0f);
        friend.Head.rotation = Quaternion.Slerp(Quaternion.Slerp(friend.Head.rotation, ahead, TripCast.Ease(t, Turns - 0.2f, Turns + 0.35f)), straight * Quaternion.Euler(14f + 16f * pulled, 0f, 5f), dead);
    }

    // Inside stands somebody who looks at you, with his chin on his chest. First only the eyes come up.
    void Wear(float t, Transform eye, Vector3 toYou, float wide)
    {
        float looks = TripCast.Ease(t, LooksUp, Bursts), stares = TripCast.Ease(t, Eyes, Eyes + 0.18f), nears = Mathf.Lerp(-0.14f, 0.12f, wide);
        Transform root = inside.Root.transform;
        root.localScale = Vector3.one * small;
        inside.Walker.Body.localRotation = Quaternion.Euler(12f - 8f * looks, 0f, 0f);
        root.rotation = Quaternion.LookRotation(toYou);
        root.position += Vector3.Lerp(friend.Head.position, feet + Vector3.up * (friend.Head.position.y - feet.y), 0.7f) + toYou * nears - Vector3.up * 0.015f - inside.Head.position;
        // He breathes in.
        face.Show(0.4f * TripCast.Ease(t, Bursts - 0.35f, Bursts), 0f, 0f, Vector2.zero, 0f);
        Quaternion faces = Quaternion.LookRotation(eye.position - inside.Head.TransformPoint(0f, 0.18f, 0f));
        inside.Head.rotation = Quaternion.Slerp(Quaternion.LookRotation(toYou) * Quaternion.Euler(Bowed, 0f, 0f), faces * Quaternion.Euler(0f, 0f, 9f * looks), looks);
        for (int i = 0; i < 2; i++)
        {
            Quaternion straight = pupils[i].parent.rotation * pupilRest[i];
            pupils[i].rotation = Quaternion.Slerp(straight * Quaternion.Euler(16f, 0f, 0f), Quaternion.RotateTowards(straight, Quaternion.LookRotation(eye.position - pupils[i].position), 38f), stares);
            lids[i].localRotation = lidRest[i] * Quaternion.Euler(Mathf.Lerp(26f, -20f, stares), 0f, 0f);
        }
    }

    static void Torn(TripDouble who, bool isShown)
    {
        foreach (SkinnedMeshRenderer part in who.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (part.name == "Torn") part.enabled = isShown;
    }

    // The worst moment of the trip: he is everywhere, and what was in him is before your eyes, screaming, until you blink.
    void Burst(Tripping trip, float since, Vector3 toYou)
    {
        Transform eye = trip.View.transform;
        if (burst == null)
        {
            burst = new ZipBurst(friend, shreds, toYou);
            suit.Hide();
            Torn(friend, true);
            Torn(inside, true);
            came = inside.Head.TransformPoint(0f, 0.17f, 0f);
            float loud = Settings.JumpScares.IsOn ? 1f : 0.35f;
            TripSounds.Now.Play("Turn tear", loud);
            TripSounds.Now.Play("Wet slap", loud, 0.7f);
            TripSounds.Now.Play("Wet slap", loud * 0.7f, 0.9f, 0.6f);
            TripSounds.Now.Play("Turn scream", loud, 1.08f);
        }
        // Nothing flows any more: this is as clear as day, and the blood is red.
        trip.Look = default;
        Shake(trip, since);
        bool isCalm = trip.IsCalm || !Settings.JumpScares.IsOn;
        float comes = 1f - Mathf.Exp((isCalm ? -4f : -13f) * Mathf.Max(0f, since - 0.05f)), shakes = isCalm ? 0f : Mathf.Exp(-0.8f * since);
        Transform root = inside.Root.transform;
        root.localScale = Vector3.one * Mathf.Lerp(small, 1f, comes);
        root.rotation = Quaternion.LookRotation(-TripPlace.Flat(eye.forward));
        inside.Walker.Body.localRotation = Quaternion.Euler(18f * comes, 0f, 0f);
        inside.Head.rotation = Quaternion.LookRotation(-eye.forward, eye.up) * Quaternion.Euler(-6f + 3f * shakes * Mathf.Sin(since * 71f), 5f * shakes * Mathf.Sin(since * 53f), 11f + 6f * shakes * Mathf.Sin(since * 61f));
        Vector3 place = Vector3.Lerp(came, eye.position + eye.forward * ((isCalm ? NearestCalm : Nearest) - 0.07f * since) - eye.up * 0.01f, comes);
        root.position += place - inside.Head.TransformPoint(0f, 0.17f - 0.06f * comes, 0f);
        float open = TripCast.Snap(since, 0.02f, 0.3f);
        face.Show(Mathf.Min(1f, open), 0f, 1f, Vector2.zero, 0f);
        Gape(face.Skin.Filter.sharedMesh, open, 0f);
        Gape(face.Mouth.Filter.sharedMesh, open, 0.012f);
        for (int i = 0; i < 2; i++)
        {
            inside.Walker.Arms[i].Upper.gameObject.SetActive(true);
            pupils[i].rotation = Quaternion.RotateTowards(pupils[i].parent.rotation * pupilRest[i], Quaternion.LookRotation(eye.position - pupils[i].position), 38f);
            lids[i].localRotation = lidRest[i] * Quaternion.Euler(-34f, 0f, 0f);
            inside.Walker.Open(i);
            inside.Walker.Hand(i, eye.position + eye.right * ((i == 0 ? 0.24f : -0.24f) * (1f + 0.1f * Mathf.Sin(since * 37f + i))) + eye.forward * 0.16f - eye.up * 0.07f);
        }
        burst.Show(trip.View, since);
        lamp.transform.position = Vector3.Lerp(eye.position, place, 0.35f) + eye.right * 0.05f - eye.up * 0.22f;
        lamp.intensity = 0.4f + 2f * Mathf.Exp(-9f * since);
    }

    // Further than a jaw goes: all below the upper lip hangs down. The mouth comes a little forward, or the chin grows through it.
    void Gape(Mesh mesh, float open, float forward)
    {
        mesh.GetVertices(points);
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 p = points[i];
            points[i] = p + new Vector3(0f, -Hangs, forward) * (open * TripCast.Ease(p.y, UpperLip, LowerLip) * TripCast.Ease(p.z, -0.03f, 0.06f));
        }
        mesh.SetVertices(points);
    }

    // Away and back by itself, whatever he does with the mouse.
    void Shake(Tripping trip, float since)
    {
        float much = trip.IsCalm ? 0f : 3.2f * Mathf.Exp(-3.2f * since);
        var now = new Vector2(Mathf.Sin(since * 47f), -Mathf.Sin(since * 39f + 1f)) * much;
        TripPlace.You(trip).Look(now - shaken);
        shaken = now;
    }

    public override void End(Tripping trip)
    {
        TripPlace.You(trip).Look(-shaken);
        // Face made these for itself.
        TripCast.Remove(face.Skin.Filter.sharedMesh);
        TripCast.Remove(face.Mouth.Filter.sharedMesh);
        if (real != null) real.Gone();
        friend.Gone();
        inside.Gone();
        TripCast.Remove(lamp.gameObject);
    }
}
