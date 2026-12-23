using System;
using System.Collections.Generic;
using UnityEngine;

// Small things in the hall that are only different when you look again. Sits on the hall itself: origin on the floor in the front door.
public class Unease : MonoBehaviour
{
    const float Margin = 0.5f, Core = -0.1f;
    const float EyeRange = 0.012f, EyeSpeed = 0.004f, StraightAt = 12f;
    static float FigureTime = 1.5f, TurnRest = 6f, MostTurned = 35f, CreakShort = 40f, CreakLong = 90f;
    const float ClockStands = 23f * 60f + 40f, ClockSpeed = 1f / 3f, ClockNear = 6f;

    // Something that can be looked at, with everything of it that is drawn.
    class Thing
    {
        public readonly Transform Root;
        readonly Renderer[] Parts;

        public Thing(Transform root) => (Root, Parts) = (root, root.GetComponentsInChildren<Renderer>());

        public Bounds Bounds
        {
            get
            {
                Bounds all = Parts[0].bounds;
                foreach (Renderer part in Parts) all.Encapsulate(part.bounds);
                return all;
            }
        }
    }

    // The middle of the walkway, from the front left around to the front right.
    static readonly Vector3[] Gallery =
    {
        new Vector3(-11.7f, 5.4f, 1.5f), new Vector3(-11.7f, 5.4f, 18.6f), new Vector3(-7.5f, 5.4f, 25.3f),
        new Vector3(7.5f, 5.4f, 25.3f), new Vector3(11.7f, 5.4f, 18.6f), new Vector3(11.7f, 5.4f, 1.5f),
    };

    public List<Camera> Viewers = new List<Camera>();
    public int Seed = 2340;

    public Transform[] Eyes;
    public GameObject Figure;
    public Transform[] Turners;
    public Transform Clock, HourHand, MinuteHand;
    public AudioSource Voice;
    public AudioClip[] Creaks;

    readonly Plane[] View = new Plane[6];
    readonly Dictionary<Camera, float> Watched = new Dictionary<Camera, float>();
    readonly List<int> Ready = new List<int>();
    System.Random Chance;
    Vector3[] EyesAhead;
    Thing FigureThing, ClockThing;
    Thing[] Chairs;
    float[] Unseen, Turned;
    bool IsNoticed;
    float Minutes = ClockStands, NextCreak;

    void Awake()
    {
        Chance = new System.Random(Seed);
        EyesAhead = Array.ConvertAll(Eyes, e => e.localPosition);
        (FigureThing, ClockThing) = (new Thing(Figure.transform), new Thing(Clock));
        Chairs = Array.ConvertAll(Turners, t => new Thing(t));
        (Unseen, Turned) = (new float[Chairs.Length], new float[Chairs.Length]);
        Tune.Slider("Host/In the hall/Figure goes after (s)", () => FigureTime, v => FigureTime = v, 0f, 10f);
        Tune.Slider("Host/In the hall/Chairs turn after (s)", () => TurnRest, v => TurnRest = v, 0.5f, 60f);
        Tune.Slider("Host/In the hall/Chairs turn at most", () => MostTurned, v => MostTurned = v, 0f, 180f);
        Tune.Slider("Host/In the hall/Creak behind you after (s)", () => CreakShort, v => CreakShort = v, 2f, 300f);
        Tune.Slider("Host/In the hall/or at most after (s)", () => CreakLong, v => CreakLong = v, 2f, 300f);
        NextCreak = Between(CreakShort, CreakLong);
    }

    // After everybody has moved, so that nothing changes in the frame in which somebody turns around.
    void LateUpdate()
    {
        if (Viewers.Count == 0) return;
        MoveEyes();
        LoseFigure();
        TurnChairs();
        RunClock();
        CreakBehind();
    }

    void MoveEyes()
    {
        for (int i = 0; i < Eyes.Length; i++)
        {
            Transform eyes = Eyes[i], viewer = Nearest(eyes.position);
            if (Vector3.Angle(viewer.forward, eyes.position - viewer.position) < StraightAt) continue;
            Vector3 way = (eyes.parent.InverseTransformPoint(viewer.position) - EyesAhead[i]).normalized;
            eyes.localPosition = Vector3.MoveTowards(eyes.localPosition, EyesAhead[i] + new Vector3(way.x, way.y, 0f) * EyeRange, EyeSpeed * Time.deltaTime);
        }
    }

    void LoseFigure()
    {
        if (!Figure.activeSelf) return;
        foreach (Camera viewer in Viewers)
        {
            Watched.TryGetValue(viewer, out float time);
            if (Sees(viewer, FigureThing, Core)) time += Time.deltaTime;
            else if (!Sees(viewer, FigureThing, Margin)) time = 0f;
            Watched[viewer] = time;
            IsNoticed |= time >= FigureTime;
        }
        if (!IsNoticed || IsSeen(FigureThing)) return;
        Figure.SetActive(false);
        Creak(Figure.transform.position);
    }

    void TurnChairs()
    {
        Ready.Clear();
        for (int i = 0; i < Chairs.Length; i++)
        {
            Unseen[i] = IsSeen(Chairs[i]) ? 0f : Unseen[i] + Time.deltaTime;
            if (Unseen[i] >= TurnRest && Turned[i] < MostTurned && Mathf.Abs(ToDoor(Turners[i])) > 1f) Ready.Add(i);
        }
        if (Ready.Count == 0) return;
        int chair = Ready[Chance.Next(Ready.Count)];
        float most = Mathf.Min(Between(3f, 8f), MostTurned - Turned[chair]), turn = Mathf.Clamp(ToDoor(Turners[chair]), -most, most);
        Turners[chair].Rotate(0f, turn, 0f, Space.World);
        Turned[chair] += Mathf.Abs(turn);
        // All chairs wait again, otherwise they turn together.
        Array.Clear(Unseen, 0, Unseen.Length);
    }

    float ToDoor(Transform chair) => Vector3.SignedAngle(Vector3.ProjectOnPlane(chair.forward, Vector3.up), Vector3.ProjectOnPlane(transform.position - chair.position, Vector3.up), Vector3.up);

    // Seen, the clock stands still. Unseen it runs backwards, unless somebody is close: then it stands at 23:40 again.
    void RunClock()
    {
        if (IsSeen(ClockThing)) return;
        bool isClose = Viewers.Exists(v => Vector3.Distance(v.transform.position, MinuteHand.position) < ClockNear);
        Minutes = isClose ? ClockStands : Mathf.Repeat(Minutes - ClockSpeed * Time.deltaTime, 24f * 60f);
        HourHand.localRotation = Quaternion.Euler(0f, 0f, Minutes * 0.5f);
        MinuteHand.localRotation = Quaternion.Euler(0f, 0f, Minutes * 6f);
    }

    void CreakBehind()
    {
        NextCreak -= Time.deltaTime;
        if (NextCreak > 0f) return;
        NextCreak = Between(CreakShort, CreakLong);
        Transform viewer = Viewers[Chance.Next(Viewers.Count)].transform;
        Vector3 best = Vector3.zero;
        float ahead = 2f;
        // The one furthest behind out of eight: from the front door nothing is really behind you.
        for (int i = 0; i < 8; i++)
        {
            Vector3 place = OnGallery();
            float now = Vector3.Dot(viewer.forward, (place - viewer.position).normalized);
            if (now < ahead) (best, ahead) = (place, now);
        }
        Creak(best);
    }

    Vector3 OnGallery()
    {
        float length = 0f;
        for (int i = 1; i < Gallery.Length; i++) length += Vector3.Distance(Gallery[i - 1], Gallery[i]);
        float left = Between(0f, length);
        int to = 1;
        while (to < Gallery.Length - 1 && left > Vector3.Distance(Gallery[to - 1], Gallery[to])) left -= Vector3.Distance(Gallery[to - 1], Gallery[to++]);
        return transform.TransformPoint(Vector3.MoveTowards(Gallery[to - 1], Gallery[to], left));
    }

    void Creak(Vector3 place)
    {
        Voice.transform.position = place;
        Voice.clip = Creaks[Chance.Next(Creaks.Length)];
        Voice.pitch = Between(0.9f, 1.1f);
        Voice.Play();
    }

    Transform Nearest(Vector3 place)
    {
        Transform nearest = Viewers[0].transform;
        foreach (Camera viewer in Viewers)
            if ((viewer.transform.position - place).sqrMagnitude < (nearest.position - place).sqrMagnitude) nearest = viewer.transform;
        return nearest;
    }

    bool IsSeen(Thing thing)
    {
        foreach (Camera viewer in Viewers)
            if (Sees(viewer, thing, Margin)) return true;
        return false;
    }

    // Inside the view, and at least the middle or one corner is not hidden behind something else.
    bool Sees(Camera viewer, Thing thing, float margin)
    {
        Bounds bounds = thing.Bounds, wide = bounds;
        wide.Expand(margin * 2f);
        GeometryUtility.CalculateFrustumPlanes(viewer, View);
        if (!GeometryUtility.TestPlanesAABB(View, wide)) return false;
        Vector3 from = viewer.transform.position, e = bounds.extents * 0.8f;
        if (IsClear(from, bounds.center, thing)) return true;
        for (int i = 0; i < 8; i++)
            if (IsClear(from, bounds.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z), thing)) return true;
        return false;
    }

    static bool IsClear(Vector3 from, Vector3 to, Thing thing) =>
        !Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(thing.Root);

    float Between(float least, float most) => Mathf.Lerp(least, most, (float)Chance.NextDouble());
}
