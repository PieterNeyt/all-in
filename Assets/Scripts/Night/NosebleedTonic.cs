using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class TonicState
{
    // By body: seconds that his nose still bleeds, and how often he drank, which only goes up.
    public float[] Left = new float[Crew.Most];
    public int[] Drinks = new int[Crew.Most];
}

[Serializable]
public struct TonicAsk
{
    public int None;
}

// Whoever drinks it bleeds from his nose, and the drops crawl over the floor to the nearest task that is not done. Only he sees them, and the demon smells him a little better.
[DefaultExecutionOrder(28)]
public class NosebleedTonic : Post<TonicState, TonicAsk>
{
    public const float Lasts = 40f, Smelled = 7f;
    // In metres and metres per second: between two drops, how fast they crawl, how far they stay ahead of him, and from where on he has passed one.
    const float Apart = 0.5f, Crawls = 4.5f, Ahead = 12f, Passed = 2f;
    const float SmellsEvery = 3f, Fades = 2f, Lift = 0.007f, DripsEvery = 2.6f;
    const int Most = 40;

    public static NosebleedTonic Now { get; private set; }

    readonly Transform[] drops = new Transform[Most];
    readonly int[] shows = new int[Most];
    readonly int[] drunk = new int[Crew.Most];
    List<RoomSpot> way = new List<RoomSpot>();
    int task = -1, reached;
    float head, untilSmells, untilDrip;

    protected override string Line => "tonic";

    void Awake()
    {
        Now = this;
        for (int i = 0; i < Most; i++) shows[i] = -1;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // -1 when there is none that can be reached.
    public static int Nearest(RoomSpot from)
    {
        ChoreDeal[] open = Chores.Now.State.Tonight.Where(d => !d.IsDone && !float.IsInfinity(Stretch.Between(from, SpotOf(d.Task)))).ToArray();
        return open.Length == 0 ? -1 : open.OrderBy(d => Stretch.Between(from, SpotOf(d.Task))).First().Task;
    }

    public static RoomSpot SpotOf(int task)
    {
        Chore chore = Chores.Now.ChoreOf(task);
        return new RoomSpot(chore.Room, House.Now.Rooms[chore.Room].transform.InverseTransformPoint(chore.transform.position));
    }

    protected override void Judge(TonicAsk ask, int body)
    {
        if (OneUse.IsHome || !Tools.CanUse(body) || Bags.Now.Held(body) != Good.Tonic || State.Left[body] > 0f || Nearest(Crew.Now.At(body)) < 0) return;
        Bags.Now.Spend(body);
        (State.Left[body], State.Drinks[body]) = (Lasts, State.Drinks[body] + 1);
        Changed();
    }

    protected override void Heard(TonicState before)
    {
        if (before == null) State.Drinks.CopyTo(drunk, 0);
    }

    protected override void Update()
    {
        base.Update();
        for (int body = 0; body < Crew.Most; body++)
        {
            State.Left[body] = Mathf.Max(0f, State.Left[body] - Time.deltaTime);
            if (drunk[body] == State.Drinks[body]) continue;
            drunk[body] = State.Drinks[body];
            if (House.Now.IsPlaced(Crew.Now.At(body).Room)) Mixer.Here.Play("Tonic drunk", Crew.Now.Bodies[body].Eye.position, 0.6f);
        }
        if (Decides) Decide();
        Press();
        Crawl(State.Left[Me], Time.deltaTime);
    }

    void Decide()
    {
        bool hasDead = false;
        for (int body = 0; body < Crew.Most; body++) if (State.Left[body] > 0f && (Night.Now.IsDead(body) || Night.Now.State.Phase == NightPhase.Home)) (State.Left[body], hasDead) = (0f, true);
        if (hasDead) Changed();
        if ((untilSmells -= Time.deltaTime) > 0f) return;
        untilSmells = SmellsEvery;
        foreach (int body in Crew.Now.Playing) if (State.Left[body] > 0f && !Hunter.Now.IsHidden(body)) Hunter.Now.Noise(Crew.Now.At(body), Smelled);
    }

    void Press()
    {
        if (Bags.Now.Held(Me) != Good.Tonic || State.Left[Me] > 0f || !OneUse.CanPress(Good.Tonic, OneUse.IsHome ? "Keep it for the night" : "Drink, and follow your blood to a task") || OneUse.IsHome || !Keys.Down(Do.Tool)) return;
        if (Nearest(Crew.Now.At(Me)) >= 0) Ask(default);
        else Tell("There is no task it can smell", 2.5f);
    }

    // ---- Only for whoever drank it

    void Crawl(float left, float delta)
    {
        if (left <= 0f)
        {
            if (way.Count == 0) return;
            way.Clear();
            task = -1;
            for (int i = 0; i < Most; i++) Hide(i);
            return;
        }
        RoomSpot me = Crew.Now.At(Me);
        if (task < 0 || Chores.Now.IsDone(task) || !way.Exists(s => s.Room == me.Room)) Find(me);
        for (int i = reached; i < way.Count && i < reached + Ahead / Apart; i++) if (way[i].Room == me.Room && (way[i].At - me.At).magnitude < Passed) reached = i;
        head = Mathf.Min(head + Crawls / Apart * delta, Mathf.Min(way.Count, reached + Ahead / Apart));
        for (int number = Mathf.Max(0, (int)head - Most + 1); number < head && number < way.Count; number++) Show(number, Mathf.Clamp01((head - number) * 0.4f) * Mathf.Clamp01(left / Fades));
        if ((untilDrip -= delta) > 0f) return;
        untilDrip = DripsEvery;
        Mixer.Here.Play("Blood drip", Crew.Now.Mine.Eye.position + Vector3.down * 0.4f, 0.35f);
    }

    void Find(RoomSpot me)
    {
        for (int i = 0; i < Most; i++) Hide(i);
        (task, reached, head) = (Nearest(me), 0, 0f);
        way = task < 0 ? new List<RoomSpot>() : RouteLine.Between(me, SpotOf(task), Apart);
    }

    void Hide(int slot)
    {
        shows[slot] = -1;
        if (drops[slot] != null) drops[slot].gameObject.SetActive(false);
    }

    void Show(int number, float size)
    {
        int slot = number % Most;
        if (drops[slot] == null) drops[slot] = Instantiate(BloodTrail.Now.Drop).transform;
        Transform drop = drops[slot];
        if (shows[slot] != number)
        {
            shows[slot] = number;
            drop.gameObject.SetActive(true);
            OneUse.Put(drop, way[number].Room);
            Vector3 aside = Quaternion.Euler(0f, way[number].Turn, 0f) * Vector3.right * (Mathf.Sin(number * 0.8f) * 0.09f);
            drop.SetLocalPositionAndRotation(way[number].At + aside + Vector3.up * (Lift + 0.0004f * (number % 5)), Quaternion.Euler(0f, number * 137f, 0f));
        }
        drop.localScale = Vector3.one * (size * (0.16f + 0.14f * (number * 0.618f % 1f)));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
