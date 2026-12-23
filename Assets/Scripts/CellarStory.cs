using System;
using UnityEngine;

// The story of the cellar and the tunnels. What happens is decided in CellarRules; this gives the host his voice and moves the door.
// Nobody sees him here: HostAt is where his voice comes from.
public class CellarStory : Teller, IHinted
{
    public CellarGame Game;
    // High in the wall of the first cell.
    public Transform Grate;
    // From the cellar to the tunnels.
    public Door TunnelDoor;

    bool isOpened, isBehind;

    public override float Dread => Mathf.Min(1f, Game.State.Step switch
    {
        CellarStep.Silence => 0.35f,
        CellarStep.Work => 0.3f,
        CellarStep.Loose => 0.35f,
        CellarStep.Book => 0.5f,
        CellarStep.First => 0.55f,
        CellarStep.Second => 0.6f,
        _ => 0.7f,
    } + Mathf.Min(3, Game.State.Lefts) * 0.06f);

    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow
    {
        get
        {
            string hint = CellarRules.HintOf(Game.State, CellarGame.MyBody);
            // Only for whoever asks: until the third time left the tunnels say nothing by themselves.
            return hint == "" && Game.State.Step >= CellarStep.First ? "Cold air comes from outside" : hint;
        }
    }

    void Start()
    {
        foreach (CellarStep step in Enum.GetValues(typeof(CellarStep)))
            if (step != CellarStep.Gone) Tune.Button($"Time/Cellar/{(int)step + 1} {step}", () => Jump(step), this);
    }

    public override void Begin()
    {
        State = new StoryState { MouthStops = 1f, HostAt = Grate.position, Jumps = State.Jumps };
        isTelling = true;
        Game.Begin(CellarStep.Silence);
        Watch();
    }

    void Jump(CellarStep step)
    {
        if (!Session.Decides || !isTelling) return;
        Hush();
        StoryState old = State;
        State = new StoryState { MouthStops = 1f, HostAt = Grate.position, Line = old.Line, Variant = old.Variant, Spoken = old.Spoken, Blinks = old.Blinks, Tugs = old.Tugs, Jumps = old.Jumps + 1 };
        (isOpened, isBehind) = (false, false);
        StartCoroutine(ShutAndLock(TunnelDoor));
        Game.Begin(step);
        Watch();
    }

    // A line of cellar.json, by the middle part of its name.
    public void Tell(string what)
    {
        if (what == "early" || what == "warm" || what == "tried") State.HostAt = Table(WhoWentLeft());
        else if (what == "nearly") State.HostAt = Table(CellarMap.Tunnels - 1);
        else if (what == "morning" || what == "apart") State.HostAt = Grate.position;
        // Good morning, a silence, and only then the rest.
        Say("cellar." + what, what == "morning" ? 3.5f : what == "nearly" ? 1.2f : 0.3f);
    }

    static Vector3 Table(int tunnel) => CellarMap.World(tunnel, new Vector3(CellarMap.MouthX - CellarMap.Deepest + 0.4f, 1.3f, CellarMap.MiddleZ));

    int WhoWentLeft()
    {
        foreach (Player player in Players)
        {
            int tunnel = CellarMap.TunnelOf(player.transform.position);
            if (tunnel >= 0 && CellarMap.LeftDepth(CellarMap.Own(tunnel, player.transform.position)) > 0f) return tunnel;
        }
        return Mathf.Max(0, State.Step - (int)CellarStep.First);
    }

    protected override void Watch()
    {
        CellarState now = Game.State;
        State.Step = (int)now.Step;
        State.IsTied = now.Step < CellarStep.Loose;
        // While somebody far away says his name there is nothing else to hear.
        State.IsHushed = now.Step == CellarStep.Silence || now.Gerald == GeraldDoes.Listens;
        if (now.IsRead && !isOpened)
        {
            isOpened = true;
            StopAllCoroutines();
            TunnelDoor.Lock(false);
            TunnelDoor.Open(Vector3.zero);
        }
        if (now.Step < CellarStep.First || isBehind || !Players.TrueForAll(IsPastDoor)) return;
        isBehind = true;
        StartCoroutine(ShutAndLock(TunnelDoor, CellarMap.World(0, new Vector3(CellarMap.InX, 0f, -2f))));
    }

    static bool IsPastDoor(Player player) => player.transform.position.x < -12.5f;
}
