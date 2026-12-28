using System;
using UnityEngine;

public enum RitualWish { Lay, PickUp, Pour, Throw, Stir, Rest, Take, Fetch }

[Serializable]
public class RitualState
{
    // Whose body is coming back and who threw the brew over it; -1 for nobody.
    public int Body = -1, By = -1;
    // How long ago it began.
    public float Since;
    public bool Plays;
    // Of the kettle: the Soul wick burns below it. What it wants, see KettleRules, and how much of that is done.
    public bool IsLit;
    public int[] Recipe = new int[0];
    public int Step;
    // A bit for everybody who stirs, and how far that is from 0 to 1.
    public int Stirring;
    public float Stirred;
    // Only goes up: how often something went in. The last one, who threw it, whether it was right, and how long the kettle is still busy with it.
    public int Throws;
    public Good Last;
    public int LastBy;
    public bool WasRight;
    public float Settles;
    // It went wrong since it was lit.
    public bool IsSooty;
    public bool HasBrew;
}

[Serializable]
public struct RitualAsk
{
    public RitualWish What;
    // To fetch: the Good.
    public int Which;
    // To throw: the Throws he saw, so that two at the same moment do not spoil it for each other.
    public int Throws;
}

// How a dead friend comes back in the witch room: his body on the circle, a Soul wick below the kettle, in it what the witch book says, and throw what comes of it over him. From then on it goes by itself, and RitualScene shows it.
public class Ritual : Post<RitualState, RitualAsk>, IKept
{
    // How far somebody may be from what he does, and what still counts as on the circle.
    const float Reach = TouchRules.Far + 1.6f, Inside = 0.7f;
    // The whole hall hears it. In the middle and not at the door to here: there he can be deaf for a while.
    const float Heard = 200f;
    static readonly RoomSpot InHall = new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 8f), 0f);
    // The word that he lives and the word that his body is gone do not come at the same moment.
    const float Fades = 0.5f;

    public static Ritual Now { get; private set; }

    public RitualCircle Look;
    public RitualPlatform Platform;

    float endedAt = float.NegativeInfinity;
    bool wasPlaying, hadBrew;

    protected override string Line => "ritual";

    // The middle of the circle, z the way he faces when he stands up.
    public Transform Circle => Look.Top;
    // The body itself is not to be seen: the scene has one of its own, and the platform has to be down again.
    public bool IsPlaying => State.Plays || Platform.Lift > 0f || Time.time - endedAt < Fades;
    public int Stirrers
    {
        get
        {
            int count = 0;
            for (int body = 0; body < Crew.Most; body++) if ((State.Stirring & 1 << body) != 0) count++;
            return count;
        }
    }

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    static RoomSpot SpotOf(Vector3 place, float turn)
    {
        Transform room = House.Now.Rooms[NightRing.Ritual].transform;
        return new RoomSpot(NightRing.Ritual, room.InverseTransformPoint(place), turn - room.eulerAngles.y);
    }

    // With the platform down, as everything that lies has it.
    public RoomSpot Middle => SpotOf(Circle.position + Vector3.down * Platform.Lift, Circle.eulerAngles.y);
    static RoomSpot Pot => SpotOf(Kettle.Now.transform.position, 0f);

    // It lies on the circle, and its player is there to come back.
    public bool Has(BagThing body) => !body.IsCarried && body.At.Room == NightRing.Ritual && Crew.Now.IsPlaying(Goods.Whose(body.What)) && Vector3.Distance(body.At.At, Middle.At) < Inside;

    // The one on the circle, or null.
    public BagThing Laid()
    {
        foreach (BagThing thing in Bags.Now.State.Things) if (Goods.IsBody(thing.What) && Has(thing)) return thing;
        return null;
    }

    static bool MayReturn(int body) => Crew.Now.IsPlaying(body) && Night.Now.IsDead(body);
    static bool IsNight => Night.Now.State.Phase is NightPhase.Out or NightPhase.Demon;
    static string NameOf(BagThing body) => NetPlayer.NameOf(Goods.Whose(body.What));

    // ---- For the next evening ----

    public string KeptName => "ritual";
    public string Keep() => JsonUtility.ToJson(new RitualState { IsLit = State.IsLit, Recipe = State.Recipe, Step = State.Step, Stirred = State.Stirred, IsSooty = State.IsSooty, HasBrew = State.HasBrew || State.Plays });

    public void GiveBack(string words)
    {
        State = JsonUtility.FromJson<RitualState>(words);
        Changed();
    }

    // ---- For whoever stands before it ----

    public string CirclePrompt
    {
        get
        {
            if (IsPlaying) return "";
            Good held = Bags.Now.Held(Me);
            BagThing there = Laid();
            if (there != null)
            {
                if (held == Good.Brew) return "Throw the brew over " + NameOf(there);
                if (Goods.IsBody(held)) return Prompts.No($"One at a time. {NameOf(there)} lies there already");
                return Bags.Now.HasRoom(Me, there.What) ? $"Pick up {NameOf(there)} again. {Missing()}" : Prompts.No($"{NameOf(there)} lies ready. {Missing()}");
            }
            if (Goods.IsBody(held))
            {
                string name = NetPlayer.NameOf(Goods.Whose(held));
                return MayReturn(Goods.Whose(held)) ? $"Lay {name} on the circle" : Prompts.No($"{name} is not here to come back");
            }
            int dead = -1;
            for (int body = 0; body < Crew.Most; body++)
            {
                if (Bags.Now.Has(Me, Goods.BodyOf(body))) return Prompts.No("Take the body in your hand");
                if (dead < 0 && MayReturn(body)) dead = body;
            }
            return Prompts.No(dead < 0 ? "It waits for somebody who died" : $"It wants the body of {NetPlayer.NameOf(dead)}");
        }
    }

    // What has to be done before the brew can go over him.
    string Missing()
    {
        if (Bags.Now.Has(Me, Good.Brew)) return "Or take the brew in your hand";
        if (State.HasBrew) return "The brew is ready in the kettle";
        if (Find(Good.Brew) is BagThing brew) return brew.IsCarried ? $"{NetPlayer.NameOf(brew.Body)} has the brew" : "The brew was put down somewhere";
        if (State.IsLit) return "The brew is not done. The witch book says what it wants";
        return Find(Good.SoulWick) != null ? "The Soul wick has to go below the kettle" : "The kettle wants a Soul wick from Gerald";
    }

    static BagThing Find(Good good)
    {
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.What == good) return thing;
        return null;
    }

    public string KettlePrompt
    {
        get
        {
            if (State.Settles > 0f) return Prompts.No("It is still swallowing");
            if (State.HasBrew) return Bags.Now.HasRoom(Me, Good.Brew) ? "Take the brew" : Prompts.No("The brew is ready. " + Bags.Now.WhyFull(Good.Brew));
            if (IsForStirring) return (State.Stirring & ~(1 << Me)) != 0 ? "Stir along" : "Stir. It goes faster together";
            Good held = Bags.Now.Held(Me);
            if (State.IsLit) return Goods.IsIngredient(held) ? "Throw in the " + Goods.Of(held).Name.ToLowerInvariant() : Prompts.No("It waits. The witch book says what it wants");
            if (held == Good.SoulWick) return "Light it with the Soul wick";
            return Prompts.No(Bags.Now.Has(Me, Good.SoulWick) ? "Take the Soul wick in your hand" : "It wants a Soul wick. Gerald sells it");
        }
    }

    // The button has to stay down for it.
    public bool MayStir => !State.HasBrew && IsForStirring && State.Settles <= 0f;
    bool IsForStirring => State.IsLit && State.Recipe[State.Step] == KettleRules.Stir;

    public void UseCircle() => Ask(new RitualAsk { What = Laid() == null ? RitualWish.Lay : Bags.Now.Held(Me) == Good.Brew ? RitualWish.Pour : RitualWish.PickUp });
    public void UseKettle() => Ask(new RitualAsk { What = State.HasBrew ? RitualWish.Take : MayStir ? RitualWish.Stir : RitualWish.Throw, Throws = State.Throws });
    public void Fetch(Good what) => Ask(new RitualAsk { What = RitualWish.Fetch, Which = (int)what });
    public void Rest() => Ask(new RitualAsk { What = RitualWish.Rest });

    // ---- Where it is decided ----

    protected override void Judge(RitualAsk ask, int body)
    {
        if (ask.What == RitualWish.Rest) State.Stirring &= ~(1 << body);
        else
        {
            bool isOfCircle = ask.What <= RitualWish.Pour;
            if (isOfCircle && State.Plays || !CanWork(body, isOfCircle ? Middle : ask.What == RitualWish.Fetch ? SpotOf(Kettle.Now.ShelfOf((Good)ask.Which).position, 0f) : Pot) || !Does(ask, body)) return;
        }
        Changed();
    }

    static bool CanWork(int body, RoomSpot where)
    {
        if (!Crew.Now.IsPlaying(body) || !Night.Now.IsLoose(body) || Hunter.Now.IsHidden(body) || Hunter.Now.Drags(body) || Trips.Now.IsTripping(body)) return false;
        RoomSpot at = Crew.Now.At(body);
        return at.Room == where.Room && Vector3.Distance(at.At, where.At) < Reach;
    }

    // False when somebody else was first.
    bool Does(RitualAsk ask, int body)
    {
        Good held = Bags.Now.Held(body);
        BagThing there = Laid();
        switch (ask.What)
        {
            case RitualWish.Lay:
                if (there != null || !Goods.IsBody(held) || !MayReturn(Goods.Whose(held))) return false;
                Bags.Now.LayDown(body, Middle);
                return true;
            case RitualWish.PickUp:
                return there != null && Bags.Now.PickUp(body, there);
            case RitualWish.Pour:
                if (there == null || held != Good.Brew || !IsNight || !MayReturn(Goods.Whose(there.What))) return false;
                Bags.Now.Spend(body);
                (State.Body, State.By, State.Since, State.Plays) = (Goods.Whose(there.What), body, 0f, true);
                Hunter.Now.Noise(InHall, Heard);
                return true;
            case RitualWish.Throw:
                // Somebody else was a moment earlier: he keeps it in his hand.
                if (State.HasBrew || State.Settles > 0f || ask.Throws != State.Throws || IsForStirring || !(State.IsLit ? Goods.IsIngredient(held) : held == Good.SoulWick)) return false;
                Bags.Now.Spend(body);
                Swallow(held, body);
                return true;
            case RitualWish.Stir:
                if (!MayStir) return false;
                State.Stirring |= 1 << body;
                return true;
            case RitualWish.Take:
                if (!State.HasBrew || State.Settles > 0f || !Bags.Now.Give(body, Good.Brew)) return false;
                State.HasBrew = false;
                return true;
            case RitualWish.Fetch:
                return Bags.Now.Hand(body, (Good)ask.Which);
            default:
                throw new ArgumentException($"{ask.What} is not something to do here.");
        }
    }

    void Swallow(Good what, int body)
    {
        State.Throws++;
        (State.Last, State.LastBy, State.Settles) = (what, body, KettleRules.Swallows);
        if (!State.IsLit)
        {
            (State.IsLit, State.Recipe, State.Step, State.Stirred, State.WasRight, State.IsSooty) = (true, KettleRules.Draw(new System.Random()), 0, 0f, true, false);
            return;
        }
        State.WasRight = State.Recipe[State.Step] == (int)what;
        if (State.WasRight)
        {
            Next();
            return;
        }
        // Only the last step is lost, and everybody hears it.
        (State.Step, State.Stirred, State.IsSooty) = (Mathf.Max(0, State.Step - 1), 0f, true);
        Hunter.Now.Noise(InHall, Heard);
    }

    void Next()
    {
        (State.Step, State.Stirred, State.Stirring) = (State.Step + 1, 0f, 0);
        if (State.Step == State.Recipe.Length) (State.HasBrew, State.IsLit, State.Recipe, State.Step) = (true, false, new int[0], 0);
    }

    protected override void Update()
    {
        base.Update();
        // Every computer counts, as with the locks.
        if (State.Plays) State.Since += Time.deltaTime;
        if (MayStir && State.Stirring != 0) State.Stirred = Mathf.Min(1f, State.Stirred + Time.deltaTime / KettleRules.Takes[Stirrers]);
        State.Settles = Mathf.Max(0f, State.Settles - Time.deltaTime);
        if (Decides) Decide();
        Show();
    }

    void Decide()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            if ((State.Stirring & 1 << body) == 0 || CanWork(body, Pot)) continue;
            State.Stirring &= ~(1 << body);
            Changed();
        }
        if (State.Stirred >= 1f)
        {
            Next();
            Changed();
        }
        PutBack();
        if (State.Plays) GoOn();
    }

    // What is not in a hand or a pocket in this room is on its shelf again: nothing of it lies around, and nothing goes along into the castle.
    void PutBack()
    {
        BagThing lost = Bags.Now.State.Things.Find(t => Goods.IsIngredient(t.What) && (!t.IsCarried || Crew.Now.At(t.Body).Room != NightRing.Ritual));
        if (lost != null) Bags.Now.Remove(lost);
    }

    void GoOn()
    {
        BagThing there = Laid();
        if (!IsNight || !MayReturn(State.Body) || there == null || there.What != Goods.BodyOf(State.Body))
        {
            // Nothing came of it, so the brew is not lost.
            State.HasBrew = true;
            End();
        }
        else if (State.Since >= RitualScene.Lasts)
        {
            Bags.Now.Remove(there);
            Night.Now.Revive(State.Body);
            End();
        }
    }

    void End()
    {
        (State.Body, State.By, State.Since, State.Plays) = (-1, -1, 0f, false);
        Changed();
    }

    // ---- What is seen and heard, the same on every computer ----

    void Show()
    {
        Kettle.Now.Show(State, Stirrers);
        if (State.Plays)
        {
            RitualScene.Now.Show(State.Body, Circle, State.Since);
            RitualScene.Now.By = State.By;
            if (House.Now.Here == NightRing.Hall) Mixer.Here.Keep("Ritual whispers", House.Now.DoorOf(NightRing.Hall, NightRing.Under).transform, 1f, 0.6f);
        }
        else if (wasPlaying)
        {
            RitualScene.Now.Stop();
            endedAt = Time.time;
        }
        if (House.Now.IsPlaced(NightRing.Ritual))
        {
            if (hadBrew && !State.HasBrew) Mixer.Here.Play("Brew taken", Kettle.Now.transform.position + Vector3.up * 0.7f, 0.8f);
            if (State.Plays && !wasPlaying && State.Since < 0.25f) Mixer.Here.Play("Brew thrown", Circle.position, 0.8f);
        }
        (wasPlaying, hadBrew) = (State.Plays, State.HasBrew);
    }
}
