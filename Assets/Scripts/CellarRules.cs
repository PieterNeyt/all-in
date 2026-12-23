using System;
using UnityEngine;

// What the rules want from the rest of the game.
public interface ICellarWorld
{
    void Say(string what);
    // Nobody says anything.
    bool IsQuiet { get; }
    // Nobody looks at the old guest book.
    bool IsBookUnseen { get; }
}

public enum CellarErrand { None, Tongs, Lever, Lamp, Read }

// The cellar and the tunnels, without a picture. Runs on the computer that decides.
public class CellarRules
{
    public static float SilenceSeconds = 60f, TogetherSeconds = 1.5f, ReadSeconds = 5f, HintSeconds = 25f, HintAgain = 25f, ComesSeconds = 4.6f, SighSeconds = 3f, BarsSeconds = 6f, ListenSeconds = 8f, LeavesSeconds = 4.6f;
    public const float Push = 1f / 6f, OnTop = 0.45f;
    const float Reach = 2.6f, AnswersAfter = 0.45f, LampReach = 1.8f, ReaderReach = 1.1f, GeraldWaits = 0.8f;

    public readonly CellarState Now = new CellarState();

    readonly ICellarWorld world;
    readonly Vector3[] places = new Vector3[2];
    readonly float[] squeezing = new float[2];
    // The body of the computer, or -1. Served: the last junction he came to.
    int computer = -1, answers = -1, served;
    float silence, since, untilHint = HintSeconds, untilAnswer, reading, shut, written, flying, barred;
    bool hasSaidNever;

    public CellarRules(ICellarWorld world) => this.world = world;

    // For testing: as if everything before this step was done.
    public static CellarRules At(CellarStep step, ICellarWorld world)
    {
        var rules = new CellarRules(world);
        CellarState now = rules.Now;
        now.Step = step;
        rules.silence = SilenceSeconds;
        if (step >= CellarStep.Loose) (now.Crate, now.HasTongs) = (1f, true);
        now.IsLeverPulled = step >= CellarStep.Book;
        now.IsRead = step >= CellarStep.First;
        rules.served = Math.Max(0, step - CellarStep.Second);
        return rules;
    }

    // What the body of the computer should do now.
    public CellarErrand Errand
    {
        get
        {
            if (computer == CellarMap.Nerd)
            {
                if (Now.Step <= CellarStep.Work) return Now.Crate >= 1f && !Now.HasTongs && since > 4f ? CellarErrand.Tongs : CellarErrand.None;
                if (Now.Step == CellarStep.Loose) return since > 15f ? CellarErrand.Lever : CellarErrand.None;
                if (Now.Step == CellarStep.Book && !Now.IsRead && (since > 8f || Now.LampBy >= 0)) return CellarErrand.Read;
            }
            // The nerd is already behind the bars.
            else if (computer == CellarMap.Big && Now.Step == CellarStep.Book && !Now.IsRead && CellarMap.SpaceOf(places[CellarMap.Nerd]) == 2) return CellarErrand.Lamp;
            return CellarErrand.None;
        }
    }

    public static int PlaceOf(CellarErrand errand) => errand switch
    {
        CellarErrand.Tongs => CellarMap.CrateFront,
        CellarErrand.Lever => CellarMap.Lever,
        CellarErrand.Lamp => CellarMap.Lamp,
        CellarErrand.Read => CellarMap.Reader,
        _ => throw new ArgumentOutOfRangeException(nameof(errand)),
    };

    // ---- Somebody does something

    public void Use(CellarUse use, int body)
    {
        bool isLoose = Now.Step >= CellarStep.Loose;
        switch (use)
        {
            case CellarUse.Crate:
                // The big one of the computer is on the same chain, so close by.
                bool isStrong = body == CellarMap.Big || computer == CellarMap.Big;
                if (Now.Crate >= 1f || !isStrong || IsBlocked(Now, places[0], places[1])) return;
                Now.Crate = Now.Crate + Push > 0.99f ? 1f : Now.Crate + Push;
                break;
            case CellarUse.Tongs:
                if (Now.HasTongs || Now.Crate < 1f || body != CellarMap.Nerd || places[body].y < OnTop) return;
                Now.HasTongs = true;
                break;
            case CellarUse.Squeeze:
                Squeeze(body);
                break;
            case CellarUse.Case:
                if (!isLoose || Now.IsCaseOpen) return;
                if (Now.IsLockCut)
                {
                    Now.IsCaseOpen = true;
                    if (computer >= 0) world.Say(computer == CellarMap.Big ? "knew" : "asked");
                }
                Now.IsLockCut = true;
                break;
            case CellarUse.Lever:
                if (Now.Step != CellarStep.Loose) return;
                (Now.IsLeverPulled, Now.Step) = (true, CellarStep.Book);
                break;
            case CellarUse.Lamp:
                if (Now.LampBy == body) Now.LampBy = -1;
                else if (isLoose && Now.LampBy < 0) Now.LampBy = body;
                break;
            case CellarUse.Book:
                (Now.IsBookShut, shut) = (!Now.IsBookShut, 0f);
                return;
            case CellarUse.Pen:
                if (Now.Written == 0 && !Now.IsBookShut) (Now.Written, written) = (1, 0f);
                return;
            case CellarUse.Left:
                TurnAround();
                return;
            case CellarUse.Pull:
                if (isLoose) Now.Pulls[body]++;
                return;
        }
        (since, untilHint) = (0f, HintSeconds);
    }

    Vector3 Crate => new Vector3(CellarMap.CrateX(Now.Crate), 0f, CellarMap.CrateZ);

    // Nobody gets a crate against the shins, or is taken for a ride.
    public static bool IsBlocked(CellarState now, Vector3 one, Vector3 other) => IsInWay(now, one) || IsInWay(now, other);

    static bool IsInWay(CellarState now, Vector3 place)
    {
        float x = CellarMap.CrateX(now.Crate), to = CellarMap.CrateX(Mathf.Min(1f, now.Crate + Push));
        return Mathf.Abs(place.z - CellarMap.CrateZ) < CellarMap.CrateHalfZ + 0.2f && place.x > to - CellarMap.CrateHalfX - 0.25f && place.x < x + CellarMap.CrateHalfX;
    }

    void Squeeze(int body)
    {
        if (!Now.HasTongs || Now.Step >= CellarStep.Loose || places[body].y > OnTop || CellarMap.Flat(places[body], Crate) > Reach) return;
        squeezing[body] = TogetherSeconds;
        (Now.SqueezedBy, Now.Squeezes) = (body, Now.Squeezes + 1);
        if (squeezing[1 - body] > 0f) Cut();
        else if (computer == 1 - body) (answers, untilAnswer) = (computer, AnswersAfter);
    }

    void Cut()
    {
        // The noise wakes him, if he was still asleep.
        if (Now.Step == CellarStep.Silence) world.Say("morning");
        (Now.Step, Now.SqueezedBy, answers) = (CellarStep.Loose, -1, -1);
        world.Say("apart");
    }

    void TurnAround()
    {
        if (Now.Step < CellarStep.First) return;
        Now.Lefts++;
        if (Now.Lefts <= 3) world.Say(Now.Lefts == 1 ? "early" : Now.Lefts == 2 ? "warm" : "tried");
    }

    // ---- Every frame

    public void Step(Vector3 big, Vector3 nerd, int computer, float delta)
    {
        (places[0], places[1], this.computer) = (big, nerd, computer);
        since += delta;
        silence += delta;
        if (Now.Step == CellarStep.Silence && silence >= SilenceSeconds)
        {
            Now.Step = CellarStep.Work;
            world.Say("morning");
        }
        if (Now.Step <= CellarStep.Work) Together(delta);
        if (Now.LampBy >= 0 && CellarMap.Flat(places[Now.LampBy], CellarMap.Places[CellarMap.Lamp]) > LampReach) Now.LampBy = -1;
        if (Now.Step == CellarStep.Book) Read(delta);
        Ink(delta);
        if (Now.IsRead) Walk(delta);
        Remind(delta);
    }

    void Together(float delta)
    {
        for (int i = 0; i < 2; i++) squeezing[i] -= delta;
        if (Now.SqueezedBy >= 0 && squeezing[Now.SqueezedBy] <= 0f) Now.SqueezedBy = -1;
        if (answers < 0) return;
        untilAnswer -= delta;
        if (untilAnswer > 0f) return;
        int who = answers;
        answers = -1;
        Squeeze(who);
    }

    void Read(float delta)
    {
        bool isReading = Now.LampBy >= 0 && !Now.IsBookShut && CellarMap.Flat(places[CellarMap.Nerd], CellarMap.Places[CellarMap.Reader]) < ReaderReach;
        if (Now.IsRead || !isReading) return;
        reading += delta;
        if (reading < ReadSeconds) return;
        (Now.IsRead, since, untilHint) = (true, 0f, HintSeconds);
        if (computer == CellarMap.Nerd) world.Say("euros");
    }

    // The book does what it likes as soon as nobody looks.
    void Ink(float delta)
    {
        shut += delta;
        written += delta;
        if (Now.IsBookShut && (shut > 2.5f && world.IsBookUnseen || shut > 9f)) (Now.IsBookShut, shut) = (false, 0f);
        if (Now.Written == 0 || Now.Written == 3 || written < (Now.Written == 1 ? 3f : 20f) || !world.IsBookUnseen) return;
        (Now.Written, written) = (Now.Written + 1, 0f);
    }

    // ---- The tunnels

    void Walk(float delta)
    {
        int deepest = Mathf.Max(CellarMap.TunnelOf(places[0]), CellarMap.TunnelOf(places[1]));
        if (deepest >= 0 && Now.Step < CellarStep.First + deepest) (Now.Step, since, untilHint) = (CellarStep.First + deepest, 0f, HintSeconds);
        if (Now.Step < CellarStep.First) return;
        Gerald(deepest, delta);
        if (Now.Step != CellarStep.Third) return;
        const int last = CellarMap.Tunnels - 1;
        int arrived = 0;
        for (int i = 0; i < 2; i++)
        {
            if (CellarMap.TunnelOf(places[i]) != last) continue;
            Vector3 own = CellarMap.Own(last, places[i]);
            if (Now.Tugged < 0 && i != computer && CellarMap.IsInDark(own)) Now.Tugged = i;
            if (CellarMap.IsOut(own)) arrived++;
        }
        if (arrived == 2) Now.Step = CellarStep.Gone;
    }

    void Gerald(int deepest, float delta)
    {
        const int last = CellarMap.Tunnels - 1;
        flying += delta;
        switch (Now.Gerald)
        {
            case GeraldDoes.Away:
                // Once at the second junction, once at the third.
                if (deepest <= served) flying = 0f;
                else if (flying > GeraldWaits)
                {
                    (served, Now.GeraldAt, barred, hasSaidNever) = (deepest, deepest, 0f, false);
                    Do(GeraldDoes.Comes);
                    world.Say("fun");
                }
                break;
            case GeraldDoes.Comes:
                if (flying > ComesSeconds) Do(GeraldDoes.Bars);
                break;
            case GeraldDoes.Bars:
                barred += delta;
                if (deepest > Now.GeraldAt) Do(GeraldDoes.Leaves);
                else if (IsPassing(0.4f, 2.5f)) Do(GeraldDoes.Sighs);
                else if (Now.GeraldAt == last && barred > BarsSeconds && world.IsQuiet)
                {
                    Do(GeraldDoes.Listens);
                    world.Say("nearly");
                }
                break;
            case GeraldDoes.Sighs:
                if (flying > SighSeconds && !IsPassing(-0.6f, 2.5f)) Do(GeraldDoes.Bars);
                break;
            case GeraldDoes.Listens:
                if (flying > ListenSeconds && world.IsQuiet) Do(GeraldDoes.Leaves);
                break;
            case GeraldDoes.Leaves:
                if (Now.GeraldAt == last && !hasSaidNever && flying > 1.6f)
                {
                    hasSaidNever = true;
                    world.Say("never");
                }
                if (flying > LeavesSeconds) Do(GeraldDoes.Away);
                break;
        }
    }

    void Do(GeraldDoes what) => (Now.Gerald, Now.Flights, flying) = (what, Now.Flights + 1, 0f);

    bool IsPassing(float from, float to)
    {
        for (int i = 0; i < 2; i++)
        {
            if (CellarMap.TunnelOf(places[i]) != Now.GeraldAt) continue;
            float depth = CellarMap.LeftDepth(CellarMap.Own(Now.GeraldAt, places[i]));
            if (depth > from && depth < to) return true;
        }
        return false;
    }

    // ---- Words

    void Remind(float delta)
    {
        untilHint -= delta;
        if (untilHint > 0f) return;
        untilHint = HintAgain;
        Now.Hints++;
    }

    public static string HintOf(CellarState now, int me)
    {
        bool isBig = me == CellarMap.Big;
        switch (now.Step)
        {
            case CellarStep.Silence:
            case CellarStep.Work:
                if (now.HasTongs) return "Squeeze the tongs together";
                if (now.Crate < 1f) return isBig ? "Something drips where the crate should be" : "Too high. A crate would help";
                return isBig ? "Too high for you" : "Climb the crate";
            case CellarStep.Loose:
                return isBig ? "The thin one fits between the bars" : "You fit between the bars. The lever is outside";
            case CellarStep.Book:
                if (now.IsRead) return "A door opened";
                if (now.LampBy < 0) return isBig ? "The lamp hangs low enough for you" : "There is a book behind the other bars";
                return isBig ? "Hold it there" : "Stand at the open book and read";
            case CellarStep.First:
            case CellarStep.Second:
            case CellarStep.Third:
                return now.Lefts >= 3 ? "Follow the cold air" : "";
            default:
                return "";
        }
    }

    public static string Prompt(CellarState now, CellarUse use, int me, Vector3 mine, Vector3 other, bool isAlone)
    {
        bool isLoose = now.Step >= CellarStep.Loose;
        switch (use)
        {
            case CellarUse.Crate:
                if (now.Crate >= 1f) return now.HasTongs || mine.y > OnTop ? "" : "Climb up";
                return IsBlocked(now, mine, other) ? Prompts.No("Somebody is in the way") : me == CellarMap.Big ? "Push" : isAlone ? "Push together" : Prompts.Other("Only the big one can push this");
            case CellarUse.Tongs: return "Take the tongs";
            case CellarUse.Squeeze: return isLoose ? "" : mine.y > OnTop ? Prompts.No("Get down first") : now.SqueezedBy == 1 - me ? "Squeeze too!" : "Squeeze";
            case CellarUse.Case: return !isLoose ? Prompts.No("Locked.") : !now.IsLockCut ? "Cut the lock" : !now.IsCaseOpen ? "Open" : "";
            case CellarUse.Lever: return now.IsLeverPulled ? "" : isLoose ? "Pull" : Prompts.No("Not on a chain");
            case CellarUse.Lamp: return !isLoose ? "" : now.LampBy == me ? "Let go" : now.LampBy < 0 ? "Hold the light" : "";
            case CellarUse.Book: return now.IsBookShut ? "Open" : "Shut the book";
            case CellarUse.Pen: return now.Written == 0 && !now.IsBookShut ? "Write a name" : "";
            default: return "";
        }
    }
}
