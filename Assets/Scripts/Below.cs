using System;
using UnityEngine;

// The story of the kitchen and the comfort room. What happens is decided in BelowRules; this gives the host his body, his voice and the doors.
public class Below : Teller, IHinted
{
    static float MutterShortest = 16f, MutterLongest = 34f;

    public BelowGame Game;
    // To the comfort room, and out of it.
    public Door ComfortDoor, OutDoor;

    float untilMutter = 9f;
    bool isOpened, isShut, isOut;

    public override float Dread
    {
        get
        {
            BelowState now = Game.State;
            if (now.Work == BelowWork.Stare && now.Step == BelowStep.Kitchen) return 1f;
            if (now.Bound[0].By != BelowHold.None || now.Bound[1].By != BelowHold.None) return 0.85f;
            if (now.IsComing) return 0.7f;
            return Mathf.Min(1f, (now.Step == BelowStep.Out ? 0.6f : 0.4f) + now.Alarm * 0.15f);
        }
    }

    public override Transform StartsAt => Starts[Mathf.Min(State.Step, Starts.Length - 1)];

    public string HintNow => BelowLook.HintOf(Game.State, Array.IndexOf(NetStage.Now.Bodies, NetStage.Now.Me));

    void Start()
    {
        TuneHost();
        foreach (BelowStep step in Enum.GetValues(typeof(BelowStep)))
            if (step != BelowStep.Gone) Tune.Button($"Time/Below/{(int)step + 1} {step}", () => Jump(step), this);
        Tune.Slider("Below/Mutters after (s)", () => MutterShortest, v => MutterShortest = v, 2f, 120f);
        Tune.Slider("Below/or at most after (s)", () => MutterLongest, v => MutterLongest = v, 2f, 240f);
    }

    public override void Begin()
    {
        State = new StoryState { MouthStops = 1f, IsHostHere = true, Jumps = State.Jumps };
        isTelling = true;
        Game.Begin();
        Watch();
    }

    void Jump(BelowStep step)
    {
        if (!Session.Decides || !isTelling) return;
        Hush();
        StoryState old = State;
        State = new StoryState { MouthStops = 1f, IsHostHere = true, Line = old.Line, Variant = old.Variant, Spoken = old.Spoken, Blinks = old.Blinks, Tugs = old.Tugs, Jumps = old.Jumps + 1 };
        (isOpened, isShut, isOut) = (step != BelowStep.Kitchen, step != BelowStep.Kitchen, false);
        StartCoroutine(ShutAndLock(ComfortDoor));
        StartCoroutine(ShutAndLock(OutDoor));
        Game.Jump(step);
        Watch();
    }

    // A line of below.json, by the middle part of its name.
    public void Tell(string what)
    {
        // Nothing else matters now.
        if (what == "caught" || what == "coming") Interrupt();
        Say("below." + what, 0f);
    }

    public void Blink() => State.Blinks++;

    protected override void Watch()
    {
        BelowState now = Game.State;
        BelowRules rules = Game.Rules;
        State.Step = (int)now.Step;
        // When he is not there he is in his kitchen, so that his voice comes from behind the door.
        (State.HostAt, State.HostTurn, State.IsHostWalking) = rules.IsHostHere ? (rules.HostAt, rules.HostFaces, rules.IsHostWalking) : (BelowMap.Places[BelowMap.Stove], 0f, false);
        // While he stands at the maiden there is nothing to hear but you, and while he comes nothing but him. When he has seen you, nothing at all.
        State.IsHushed = now.Step == BelowStep.Maiden && rules.IsHostHere || now.IsComing || now.Alarm == 4;
        Doors(now);
        Mutter(now);
    }

    void Doors(BelowState now)
    {
        if (now.Step >= BelowStep.Tool && !isOpened)
        {
            isOpened = true;
            ComfortDoor.Lock(false);
            ComfortDoor.Open(BelowMap.Places[BelowMap.NextDoor]);
        }
        if (now.IsShutIn && !isShut)
        {
            isShut = true;
            StartCoroutine(ShutAndLock(ComfortDoor, BelowMap.Places[BelowMap.In]));
        }
        if (now.Step != BelowStep.Out || isOut) return;
        isOut = true;
        StopAllCoroutines();
        OutDoor.Lock(false);
        OutDoor.Open(BelowMap.Places[BelowMap.Out]);
    }

    // As long as he thinks he is alone.
    void Mutter(BelowState now)
    {
        if (now.Step != BelowStep.Kitchen || now.Alarm > 0 || now.Work == BelowWork.Listen || !IsQuiet) return;
        untilMutter -= Time.deltaTime;
        if (untilMutter > 0f) return;
        untilMutter = UnityEngine.Random.Range(MutterShortest, MutterLongest);
        Say("below.cooking", 0f);
    }
}
