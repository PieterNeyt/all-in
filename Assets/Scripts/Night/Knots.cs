using System;
using UnityEngine;

[Serializable]
public struct KnotAsk
{
    public int What, Body;
    // Of whoever pulls himself loose: what he wore down since the last time, and how far he throws himself aside.
    public float Much, Pull;
}

public enum KnotWhat { Help, Leave, Pull }

// The ropes of everybody who hangs. He throws himself left and right until they give way, or a friend does it for him in three seconds. He makes no noise that the demon hears.
// After NightTied.
[DefaultExecutionOrder(-24)]
public class Knots : Post<KnotState, KnotAsk>
{
    // In metres: how close he is near, on foot, and how far a friend can be from the hook. In seconds: between two beats, until the blood is in his head, how long the others can hear who freed him, and between two words to the host.
    const float Near = 8f, Reaches = 2.5f, Beats = 0.9f, Fills = 25f, Remembers = 1f, Often = 0.12f;
    // How far the stick goes before it counts.
    const float Tilted = 0.5f;
    const int BarWide = 12;

    public NightTied Tied;

    public readonly KnotPull Pull = new KnotPull();
    // How far whoever plays here is, before the host has said so.
    public float Mine { get; private set; }

    KnotRules rules;
    readonly float[] loose = new float[Crew.Most];
    float untilBeat, untilSend, owed, told;

    protected override string Line => "knots";
    static Player Body => Crew.Now.Mine;

    void Start()
    {
        rules = new KnotRules(State);
        Mixer.Here.Prepare(new[] { "Heartbeat", "Rope creaks" });
    }

    bool IsNear
    {
        get
        {
            HunterState him = Hunter.Now.State;
            return him.Mood != HunterMood.Away && Stretch.Between(Tied.SpotOf(Me), him.At) < Near;
        }
    }

    protected override void Update()
    {
        if (Decides) Decide();
        base.Update();
        if (NightTied.IsHung(Me) && Body.HasControl)
        {
            Struggle();
            Hang();
            return;
        }
        Pull.Stop();
        (Mine, owed, told) = (0f, 0f, 0f);
    }

    // In the hands of a friend he holds still, so nobody is in the way of the other.
    void Struggle()
    {
        bool isHelped = State.Helper[Me] >= 0;
        if (isHelped) Pull.Stop();
        else Pull.Step(Time.deltaTime, Keys.Walk.x < -Tilted ? -1 : Keys.Walk.x > Tilted ? 1 : 0);
        owed += Pull.Gained;
        Mine = Mathf.Clamp(Mathf.Max(Mine + Pull.Gained, State.Worn[Me]), 0f, KnotRules.Strands - 0.01f);
        Hook hook = Tied.HookOf(Me);
        if (Pull.Gained > 0f) Mixer.Here.Play("Rope creaks", hook.Ring.position, 0.5f).pitch = 0.8f + 0.05f * Mine;
        if (!NightEyes.HasHim) Body.Tell(isHelped ? "A friend is getting you loose" : Words(hook.IsCross ? "Pull" : "Swing"));
        untilSend -= Time.deltaTime;
        if (isHelped || untilSend > 0f || owed == 0f && Mathf.Abs(Pull.At - told) < 0.01f) return;
        Ask(new KnotAsk { What = (int)KnotWhat.Pull, Body = Me, Much = owed, Pull = Pull.At });
        (owed, told, untilSend) = (0f, Pull.At, Often);
    }

    string Words(string how)
    {
        int full = Mathf.RoundToInt(BarWide * Mine / KnotRules.Strands);
        return $"{Prompts.Key(Do.Left)}{Prompts.Key(Do.Right)} {how} left and right  [{new string('|', full)}{new string('.', BarWide - full)}]{(Night.Now.HasLooseFriend(Me) ? "  or call a friend" : "")}";
    }

    void Hang()
    {
        untilBeat -= Time.deltaTime;
        if (untilBeat > 0f) return;
        // The blood goes to his head: always there, and loud when he is near.
        untilBeat = Beats;
        Mixer.Here.Play("Heartbeat", Body.Eye.position, IsNear ? 0.8f : Mathf.Lerp(0.15f, 0.4f, Tied.Hung(Me) / Fills));
    }

    // ---- Whoever frees somebody, see Freer

    public bool IsTaken(int body) => State.Helper[body] >= 0 && State.Helper[body] != Me;
    public void Help(int body) => Ask(new KnotAsk { What = (int)KnotWhat.Help, Body = body });
    public void Leave(int body) => Ask(new KnotAsk { What = (int)KnotWhat.Leave, Body = body });

    // ---- Where it is decided

    void Decide()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!NightTied.IsHung(i))
            {
                // The others still have to hear who freed him.
                if ((loose[i] += Time.deltaTime) < Remembers || State.Worn[i] == 0f && State.Helper[i] < 0) continue;
                rules.Forget(i);
                Changed();
                continue;
            }
            // Tied again before that was forgotten.
            if (loose[i] > 0f) rules.Forget(i);
            loose[i] = 0f;
            rules.Rest(i, Time.deltaTime);
            if (State.Helper[i] < 0) continue;
            if (!CanHelp(State.Helper[i], i)) State.Helper[i] = -1;
            else if (rules.Help(i, Time.deltaTime)) Night.Now.Untie(i);
            Changed();
        }
    }

    bool CanHelp(int helper, int body)
    {
        if (!Crew.Now.IsPlaying(helper) || !Night.Now.IsLoose(helper) || Hunter.Now.Drags(helper) || LastBlow.Now.Has(helper) || Trips.Now.IsTripping(helper)) return false;
        RoomSpot at = Crew.Now.At(helper), hook = Tied.SpotOf(body);
        return at.Room == hook.Room && Vector3.Distance(at.At, hook.At) < Reaches;
    }

    protected override void Judge(KnotAsk ask, int body)
    {
        var what = (KnotWhat)ask.What;
        if (what == KnotWhat.Pull) Wear(ask, body);
        else Judge(ask.Body, body, what == KnotWhat.Help);
    }

    // Everybody only for himself.
    void Wear(KnotAsk ask, int body)
    {
        if (!NightTied.IsHung(body) || State.Helper[body] >= 0) return;
        State.Pull[body] = Mathf.Clamp(ask.Pull, -1f, 1f);
        if (rules.Wear(body, ask.Much)) Night.Now.Untie(body);
        Changed();
    }

    void Judge(int body, int helper, bool begins)
    {
        if (!NightTied.IsHung(body)) return;
        int now = State.Helper[body];
        if (begins ? now >= 0 || Array.IndexOf(State.Helper, helper) >= 0 || !CanHelp(helper, body) : now != helper) return;
        rules.Begin(body, begins ? helper : -1);
        Changed();
    }
}
