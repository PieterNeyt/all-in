using System;
using UnityEngine;

public enum SkillWhat : byte { Flash, Honk }

[Serializable]
public struct SkillAsk
{
    public SkillWhat What;
    // Of a photo: he is on it.
    public bool IsHim;
    // One bit for every body whose minion is in the picture.
    public int Freed;
}

[Serializable]
public class SkillsState
{
    public int Night;
    // By body: how often it was used tonight.
    public int[] Used = new int[Crew.Most];
    // Only go up.
    public int[] Flashes = new int[Crew.Most];
    public int Honks;
}

// The photo of the tourist and the car key of the driver. The bag of the bro and the case of the nerd are in Bags. After Hunter, which has moved him.
[DefaultExecutionOrder(29)]
public class Skills : Post<SkillsState, SkillAsk>
{
    const float FlashTime = 0.14f, FlashBright = 60f, HonkEvery = 1.1f, HeadHigh = 1.7f, MinionHigh = 0.8f, Again = 0.8f, HonkHalves = 14f, HonkDoor = 3f;

    public static Skills Now { get; private set; }

    protected override string Line => "skills";

    readonly int[] flashes = new int[Crew.Most];
    int honks;
    Light flash;
    float lit, honksFor, untilHonk, ready;

    static bool IsNight => Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon && !Night.Now.IsTurning;
    static bool IsFree(int body) => Night.Now.IsLoose(body) && !Hunter.Now.Drags(body);

    // How often this body still can tonight.
    public int Left(int body) => SkillRules.Most(body) - State.Used[body];

    static RoomSpot Car => GreatDoor.Now.Inside;

    // Right behind somebody he does not turn around for a car.
    static bool IsBusy
    {
        get
        {
            HunterState he = Hunter.Now.State;
            return he.Mood is HunterMood.Away or HunterMood.Drags || he.Mood == HunterMood.Hunts && he.Prey >= 0 && Stretch.Between(he.At, Crew.Now.At(he.Prey)) <= SkillRules.TooClose;
        }
    }

    void Awake()
    {
        Now = this;
        flash = new GameObject("Flash").AddComponent<Light>();
        flash.transform.SetParent(transform, false);
        (flash.type, flash.range, flash.color, flash.shadows, flash.enabled) = (LightType.Point, 12f, new Color(0.9f, 0.95f, 1f), LightShadows.None, false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Where it is decided ----

    protected override void Judge(SkillAsk ask, int body)
    {
        if (!IsNight || !IsFree(body) || Left(body) <= 0) return;
        if (ask.What == SkillWhat.Flash)
        {
            if (!SkillRules.HasCamera(body)) return;
            State.Flashes[body]++;
            // A broom can have knocked him down for longer.
            if (ask.IsHim) Hunter.Now.Daze(Mathf.Max(Hunter.Now.State.Dazed, SkillRules.FlashDazes));
            for (int i = 0; i < Crew.Most; i++) if ((ask.Freed >> i & 1) == 1) Hunter.Now.LetGo(i);
        }
        else
        {
            if (!SkillRules.HasCarKey(body) || IsBusy || !Hunter.Now.Lure(Car, SkillRules.HonkLasts)) return;
            State.Honks++;
        }
        State.Used[body]++;
        Changed();
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(SkillsState before)
    {
        if (before != null) return;
        honks = State.Honks;
        Array.Copy(State.Flashes, flashes, flashes.Length);
    }

    // ---- Every computer ----

    protected override void Update()
    {
        base.Update();
        if (Decides && State.Night != Night.Now.State.Number)
        {
            State.Night = Night.Now.State.Number;
            Array.Clear(State.Used, 0, State.Used.Length);
            Changed();
        }
        Press();
        ShowFlash();
        HearCar();
    }

    void Press()
    {
        Player me = Crew.Now.Mine;
        int body = Crew.Now.Me;
        if (!me.HasControl || !Keys.Down(Do.Skill) || Time.time < ready) return;
        ready = Time.time + Again;
        if (SkillRules.HasSack(body)) Bags.Now.Stow();
        if (SkillRules.Most(body) == 0 || !IsNight || !IsFree(body)) return;
        if (Left(body) <= 0) Tell(SkillRules.HasCamera(body) ? "No photos left tonight" : "The battery of the car is empty tonight", 2f);
        else if (SkillRules.HasCarKey(body))
        {
            if (IsBusy) Tell("Not now. He would not turn around for it", 2f);
            else Ask(new SkillAsk { What = SkillWhat.Honk });
        }
        else if (!Hunter.Now.IsHidden(body)) Ask(new SkillAsk { What = SkillWhat.Flash, IsHim = Hunter.Now.State.Mood != HunterMood.Away && IsInPicture(Hunter.Now.State.At, HeadHigh), Freed = Freed() });
    }

    static int Freed()
    {
        int freed = 0;
        for (int i = 0; i < Crew.Most; i++) if (Minions.Now.Has(i) && IsInPicture(Minions.Now.At(i), MinionHigh)) freed |= 1 << i;
        return freed;
    }

    // In view of whoever plays here, near enough, and no wall before it.
    static bool IsInPicture(RoomSpot at, float high)
    {
        if (!House.Now.IsPlaced(at.Room)) return false;
        Vector3 head = House.Now.World(at) + Vector3.up * high, eye = Crew.Now.Mine.Eye.position, seen = Crew.Now.View.WorldToViewportPoint(head);
        float far = Vector3.Distance(eye, head);
        if (far > SkillRules.FlashReach || seen.z <= 0f || seen.x is < 0f or > 1f || seen.y is < -0.3f or > 1.3f) return false;
        return !Bags.Hits(eye, (head - eye) / far, far - 0.6f, out _);
    }

    void ShowFlash()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            if (flashes[body] == State.Flashes[body]) continue;
            flashes[body] = State.Flashes[body];
            if (!House.Now.IsPlaced(Crew.Now.At(body).Room)) continue;
            Transform eye = Crew.Now.Bodies[body].Eye;
            Mixer.Here.Play("Camera flash", eye.position, 0.8f);
            flash.transform.position = eye.position + eye.forward * 0.4f;
            lit = FlashTime;
        }
        lit -= Time.deltaTime;
        (flash.enabled, flash.intensity) = (lit > 0f, FlashBright * Mathf.Clamp01(lit / FlashTime));
    }

    void HearCar()
    {
        if (honks != State.Honks) (honks, honksFor, untilHonk) = (State.Honks, SkillRules.HonkLasts, 0f);
        // Not on into the next night.
        if (!IsNight) honksFor = 0f;
        if (honksFor <= 0f) return;
        honksFor -= Time.deltaTime;
        if ((untilHonk -= Time.deltaTime) > 0f) return;
        untilHonk = HonkEvery;
        if (House.Now.Hear(Car, out Vector3 from, out float length, out int shut)) Mixer.Here.Play("Car horn", from, HonkHalves / (HonkHalves + length + shut * HonkDoor)).minDistance = 6f;
    }
}
