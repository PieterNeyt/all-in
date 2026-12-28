using System;
using UnityEngine;

[Serializable]
public struct LodgeAsk { }

// Keeps what really happened to them, for their room and the hall. Changes nothing in the night itself. See LodgeLook for what one sees of it.
public class Lodge : Post<LodgeState, LodgeAsk>, IKept
{
    // What stands worn out by their door, in the order of LodgeLook.Tools.
    public static readonly Good[] Tools = { Good.Broom, Good.Dynamite, Good.Torch, Good.Horn, Good.Crowbar };

    const float Often = 0.5f, SeesFar = 14f, DoorNear = 2.2f;

    public static Lodge Now { get; private set; }

    LodgeRules rules;
    float untilLook;

    // Everything was heard or given back: shown at once, also when somebody looks.
    public int Fresh { get; private set; }

    protected override string Line => "lodge";
    protected override void Judge(LodgeAsk ask, int body) { }

    protected override void Heard(LodgeState before)
    {
        if (before == null) Fresh++;
    }

    void Awake()
    {
        Now = this;
        rules = new LodgeRules(State);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    void Start() => Tune.Text("Night/Lodge", () => $"{State.Nights} nights, step {LodgeRules.StepOf(State)}, sketch {LodgeRules.SketchOf(State)}, played {string.Join(" ", State.Played)}", this);

    public string KeptName => "lodge";

    public string Keep()
    {
        See();
        return JsonUtility.ToJson(State);
    }

    public void GiveBack(string words)
    {
        rules.State = State = JsonUtility.FromJson<LodgeState>(words);
        Fresh++;
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        untilLook -= Time.deltaTime;
        if (!Decides || untilLook > 0f) return;
        untilLook = Often;
        See();
    }

    void See()
    {
        NightState night = Night.Now.State;
        // They were here before this was kept, or it was never kept.
        if (night.Phase == NightPhase.Home && State.Nights < night.Number)
        {
            rules.Begin(night.Number);
            Fresh++;
            Changed();
        }
        HunterState him = Hunter.Now.State;
        bool isNight = night.Phase is NightPhase.Out or NightPhase.Demon, isHere = isNight && him.Mood != HunterMood.Away;
        var now = new LodgeSight { Number = night.Number, Caught = night.Caught, IsNight = isNight, IsWhole = Night.Now.Looks >= 1f };
        for (int i = 0; i < Locks.All.Length; i++) if (Night.Now.IsOpened(Locks.All[i].Room)) now.Opened |= 1 << i;
        bool isSomebodyIn = false;
        foreach (int body in Crew.Now.Playing)
        {
            now.Playing |= 1 << body;
            if (Night.Now.IsDead(body)) continue;
            RoomSpot at = Crew.Now.At(body);
            isSomebodyIn |= at.Room == Night.Now.Bedroom;
            now.SeesHim |= isHere && at.Room == him.At.Room && !Hunter.Now.IsHidden(body) && (at.At - him.At.At).sqrMagnitude < SeesFar * SeesFar;
        }
        now.IsAtDoor = isHere && isSomebodyIn && him.At.Room == NightRing.Hall && !House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut) && (him.At.At - House.Now.PortOf(NightRing.Hall, NightRing.Left).At).magnitude < DoorNear;
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            int tool = Array.IndexOf(Tools, thing.What);
            if (tool >= 0) now.Bought |= 1 << tool;
        }
        now.Ate = Trips.Now.State.Had;
        if (rules.See(now)) Changed();
    }
}
