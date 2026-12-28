using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class MouseRun
{
    public int Id, Room;
    // Where it drives in its room, every Step metres.
    public List<Vector3> Way = new List<Vector3>();
    // Seconds since it was put down.
    public float Gone;
}

[Serializable]
public class WindUpState
{
    public List<MouseRun> Runs = new List<MouseRun>();
    public int Last;
}

[Serializable]
public struct MouseAsk
{
    public int None;
}

// A tin mouse that drives around and rattles until its spring is empty, and he comes to look. It turns where something stands, so it can come back to you.
[DefaultExecutionOrder(28)]
public class WindUpMouse : Post<WindUpState, MouseAsk>
{
    public const float Drives = 10f, Carries = 16f;
    const float Step = 0.25f, Speed = 1.1f, Before = 0.5f, NoiseEvery = 2f, Clear = 0.15f, Climbs = 0.15f, Swerves = 14f, KeyTurns = 500f;

    public static WindUpMouse Now { get; private set; }

    // A prefab, with a part Key that turns around x.
    public GameObject Model;

    class Shown
    {
        public Transform Body, Key;
        public bool IsStill;
    }

    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    float untilNoise;

    protected override string Line => "mouse";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    protected override void Judge(MouseAsk ask, int body)
    {
        if (OneUse.IsHome || !Tools.CanUse(body) || Bags.Now.Held(body) != Good.Mouse) return;
        Bags.Now.Spend(body);
        RoomSpot from = OneUse.Before(body, Before);
        State.Runs.Add(new MouseRun { Id = ++State.Last, Room = from.Room, Way = Drive(House.Now.Ground(from.Room), from) });
        untilNoise = 0f;
        Changed();
    }

    // Straight on with a little swerve, and another way where it cannot go on.
    static List<Vector3> Drive(NpcGround ground, RoomSpot from)
    {
        var way = new List<Vector3> { from.At };
        float turn = from.Turn;
        for (int i = 0; i < Speed * Drives / Step; i++)
        {
            turn += UnityEngine.Random.Range(-Swerves, Swerves);
            for (int k = 0; k < 12; k++)
            {
                Vector3 at = way[way.Count - 1];
                if (ground.Stands(at + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * Step, Clear, out Vector3 floor) && Mathf.Abs(floor.y - at.y) < Climbs)
                {
                    way.Add(new Vector3(Mathf.Round(floor.x * 100f) / 100f, Mathf.Round(floor.y * 100f) / 100f, Mathf.Round(floor.z * 100f) / 100f));
                    break;
                }
                turn += UnityEngine.Random.Range(70f, 200f);
            }
        }
        return way;
    }

    // Slower as its spring runs out.
    static Vector3 PlaceOf(MouseRun run, out float turn)
    {
        float left = 1f - Mathf.Clamp01(run.Gone / Drives), at = (1f - left * Mathf.Sqrt(left)) * (run.Way.Count - 1);
        int i = Mathf.Clamp((int)at, 0, Mathf.Max(0, run.Way.Count - 2)), next = Mathf.Min(i + 1, run.Way.Count - 1);
        Vector3 way = run.Way[next] - run.Way[i];
        turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        return Vector3.Lerp(run.Way[i], run.Way[next], at - i);
    }

    protected override void Update()
    {
        base.Update();
        foreach (MouseRun run in State.Runs) run.Gone += Time.deltaTime;
        if (Decides) Decide();
        if (OneUse.IsPressed(Good.Mouse, OneUse.IsHome ? "Keep it for the night" : "Wind it up and let it go") && !OneUse.IsHome) Ask(default);
        Show();
    }

    void Decide()
    {
        if (State.Runs.Count == 0) return;
        if (Night.Now.State.Phase == NightPhase.Home)
        {
            State.Runs.Clear();
            Changed();
            return;
        }
        if ((untilNoise -= Time.deltaTime) > 0f) return;
        untilNoise = NoiseEvery;
        foreach (MouseRun run in State.Runs) if (run.Gone < Drives) Hunter.Now.Noise(new RoomSpot(run.Room, PlaceOf(run, out _)), Carries);
    }

    void Show()
    {
        foreach (MouseRun run in State.Runs)
        {
            if (!shown.TryGetValue(run.Id, out Shown mouse))
            {
                Transform body = Instantiate(Model).transform;
                OneUse.Put(body, run.Room);
                shown.Add(run.Id, mouse = new Shown { Body = body, Key = body.Find("Key"), IsStill = run.Gone > Drives });
                body.localPosition = PlaceOf(run, out float first);
                body.localRotation = Quaternion.Euler(0f, first, 0f);
                if (!mouse.IsStill) FarSound.Play("Mouse wound", new RoomSpot(run.Room, body.localPosition), 0.5f);
            }
            if (mouse.IsStill) continue;
            Vector3 at = PlaceOf(run, out float turn);
            float left = 1f - Mathf.Clamp01(run.Gone / Drives);
            mouse.Body.localPosition = at;
            mouse.Body.localRotation = Quaternion.Slerp(mouse.Body.localRotation, Quaternion.Euler(0f, turn, 0f), 12f * Time.deltaTime) * Quaternion.Euler(0f, Mathf.Sin(Time.time * 60f) * 1.5f, 0f);
            mouse.Key.Rotate(KeyTurns * left * Time.deltaTime, 0f, 0f);
            Mixer.Here.Keep("Mouse rattles", mouse.Body, 0.9f, 0.65f + 0.45f * left);
            mouse.IsStill = run.Gone > Drives;
        }
        if (shown.Count == State.Runs.Count) return;
        foreach (int id in new List<int>(shown.Keys))
        {
            if (State.Runs.Exists(r => r.Id == id)) continue;
            Destroy(shown[id].Body.gameObject);
            shown.Remove(id);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => Now = null;
}
