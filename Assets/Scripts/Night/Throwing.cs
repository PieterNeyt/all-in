using System;
using System.Collections.Generic;
using UnityEngine;

// Throwing what is in the hand: the key that puts it down stays down, the arm goes back and a dotted way shows where it comes; letting go throws it.
// The host works out the whole way at once (ThrowRules) and says whom it hits; every computer lets it fly. Bags keeps what flies, so that it is never lost: for the rules it lies at its end already.
// Put there by Bags, after it.
[DefaultExecutionOrder(28)]
public class Throwing : MonoBehaviour, IThrowWorld
{
    // Metres that the hand of somebody may be from where the host sees him, and seconds that a throw is remembered after it lies.
    const float Late = 3.5f, Kept = 2f;
    const float WindsUp = 6f, FromHand = 0.18f, PlansEvery = 0.05f, TellsFor = 4f, ManWide = 0.28f, BrideWide = 0.35f, HeardHalves = 12f, HeardDoor = 6f, LordReels = 1.5f, Pushes = 1.6f, SubStep = 0.02f;

    public static Throwing Now { get; private set; }

    // What is shown of one throw on this computer.
    class Shown
    {
        public float Began, Heard = -1f;
        public int Room = -1;
        public Vector3 Off;
        public Quaternion Hand;
        public bool HasLanded, HasStruck, HasStruckHim, HasFelt, IsNew = true;
    }

    readonly Dictionary<int, Shown> shown = new Dictionary<int, Shown>();
    readonly List<NpcBox>[] solids = new List<NpcBox>[NightRing.Most];
    readonly float[] wound = new float[Crew.Most];
    // Of the hunter and of the maid: until when a throw does nothing to them.
    float himFrom, herFrom;
    ThrowArc arc;

    // ---- What the own hand is at: the thing, or -1, and how long the key is down.
    int thing = -1, pressedAt = -10, planned = -1, told = -1;
    float held, plannedAt, toldAt;
    Flight way;
    RoomSpot lands;

    static BagsState State => Bags.Now.State;
    static int Me => Crew.Now.Me;

    // The arm is back: then the key to touch things only puts it down again.
    public static bool IsWinding => Now != null && Now.thing >= 0 && Now.held >= ThrowRules.Tap;

    void Awake() => Now = this;

    void OnDestroy()
    {
        arc?.Gone();
        if (Now == this) Now = null;
    }

    // ---- The key

    static bool May(int body, BagThing what) => ThrowRules.CanThrow(what.What) && what.Other < 0 && Night.Now.IsLoose(body) && !Trips.Now.IsTripping(body) && !Hunter.Now.IsHidden(body) && !Hunter.Now.Drags(body) && !Maid.Now.Has(body)
        && !Bride.Now.Has(body) && !Ducts.Now.Holds(body) && !BombRun.IsAt(body) && !Woods.IsAt(Crew.Now.At(body));

    static bool IsBusy(Player me) => me.Works || me.Seated > 0f || me.IsTied || Time.frameCount - me.HandsTurnedAt <= 1 || Time.frameCount - me.FeetBracedAt <= 1;

    // Called by Bags in every frame that he can let go of something. True when he puts it down now.
    public bool Press(Player me, BagThing what, LootThing look)
    {
        pressedAt = Time.frameCount;
        Tell(me, what);
        if (Keys.Down(Do.Put)) (thing, held) = (what.Id, 0f);
        if (thing != what.Id)
        {
            Forget();
            return false;
        }
        bool isDown = Keys.Held(Do.Put), mayThrow = May(Me, what) && !IsBusy(me);
        if (isDown)
        {
            float was = held;
            held += Time.deltaTime;
            if (held < ThrowRules.Tap) return false;
            if (!mayThrow)
            {
                // It cannot be thrown, so the key is only for putting it down. In the middle of the swing it does nothing.
                bool isFirst = was < ThrowRules.Tap;
                Forget();
                return isFirst;
            }
            if (was < ThrowRules.Tap) Bags.Now.Wind(true);
            if (Keys.Down(Do.Use) || Keys.Down(Do.Focus))
            {
                Forget();
                return false;
            }
            me.Tell($"{Prompts.Key(Do.Use)} Do not throw it");
            Aim(me, what, look);
            return false;
        }
        bool isTap = held < ThrowRules.Tap;
        if (!isTap && mayThrow)
        {
            Bags.Now.Throw(new BagsAsk { What = BagWish.Throw, Which = what.Id, At = From(me), Up = me.State.Up, Power = ThrowRules.Power(what.What, held) });
            // The host puts the arm back.
            thing = -1;
        }
        Forget();
        return isTap;
    }

    // For a moment, whenever something else comes in the hand.
    void Tell(Player me, BagThing what)
    {
        if (told != what.Id) (told, toldAt) = (what.Id, Time.time);
        if (Time.time - toldAt < TellsFor && !IsWinding) me.Tell(ThrowRules.CanThrow(what.What) ? $"{Prompts.Key(Do.Put)} tap: Put down   {Prompts.Key(Do.Put)} hold: Throw" : $"{Prompts.Key(Do.Put)} Put down");
    }

    void Forget()
    {
        if (IsWinding) Bags.Now.Wind(false);
        (thing, held, way, planned) = (-1, 0f, null, -1);
    }

    // The middle of the body, so that it never begins behind a wall.
    static RoomSpot From(Player me) => House.Now.SpotOf(new Vector3(me.transform.position.x, me.Eye.position.y - ThrowRules.BelowEyes, me.transform.position.z), me.transform.eulerAngles.y);

    void Aim(Player me, BagThing what, LootThing look)
    {
        if (planned != what.Id || Time.time - plannedAt > PlansEvery)
        {
            (planned, plannedAt) = (what.Id, Time.time);
            way = Plan(what.What, look, SkillRules.HasSack(Me), From(me), me.State.Up, ThrowRules.Power(what.What, held), Crew.Now.At(Me), out lands);
        }
        arc ??= new ThrowArc();
        arc.Draw(Crew.Now.View, way, lands, look.transform.TransformPoint(look.Bounds.center));
    }

    public Flight Plan(Good what, LootThing look, bool isStrong, RoomSpot from, float up, float power, RoomSpot home, out RoomSpot lands)
        => ThrowRules.Plan(this, what, from, ThrowRules.Speed(what, isStrong, from.Turn, up, power), RoundOf(look), WideOf(look), home, out lands);

    static float RoundOf(LootThing look) => Mathf.Clamp((look.Bounds.extents.x + look.Bounds.extents.y + look.Bounds.extents.z) / 3f, 0.04f, 0.25f);
    static float WideOf(LootThing look) => Mathf.Max(look.Bounds.extents.x, look.Bounds.extents.z);

    // ---- Where it is decided

    // Whether it goes; then Bags tells everybody.
    public bool Throws(BagsAsk ask, int body)
    {
        State.Winding &= ~(1 << body);
        BagThing what = Bags.Now.Holds(body);
        LootThing look = what == null ? null : Bags.Now.ThingOf(what.Id);
        if (look == null || what.Id != ask.Which || !May(body, what) || Stretch.Between(Crew.Now.At(body), ask.At) > Late) return false;
        Flight flight = Plan(what.What, look, SkillRules.HasSack(body), ask.At, ask.Up, ask.Power, Bags.Feet(body), out RoomSpot end);
        (flight.Number, flight.Id, flight.By) = (++State.Thrown, what.Id, body);
        State.Flights.RemoveAll(f => f.Id == what.Id);
        State.Flights.Add(flight);
        end.Turn = ask.At.Turn;
        Bags.Now.LayDown(body, Ritual.Now.Platform.Lowered(end));
        return true;
    }

    // Nobody takes it out of the air.
    public bool IsInAir(int id) => FlightOf(id) is Flight flight && !(shown.TryGetValue(flight.Number, out Shown now) && now.HasLanded);

    static Flight FlightOf(int id)
    {
        foreach (Flight flight in State.Flights) if (flight.Id == id) return flight;
        return null;
    }

    void Decide()
    {
        // Whoever died or left does not let go of the key himself.
        for (int body = 0; body < Crew.Most; body++) if (Bags.Now.Holds(body) == null || !Crew.Now.IsPlaying(body)) State.Winding &= ~(1 << body);
        for (int i = State.Flights.Count - 1; i >= 0; i--)
        {
            Flight flight = State.Flights[i];
            BagThing what = State.Things.Find(t => t.Id == flight.Id);
            Shown now = Seen(flight);
            float after = Time.time - now.Began;
            if (what == null || what.IsCarried || after > flight.Lasts + Kept)
            {
                State.Flights.RemoveAt(i);
                Bags.Now.Tell();
                continue;
            }
            if (now.HasLanded) continue;
            if (!now.HasStruck && !Night.Now.IsTurning) Strikes(flight, what, now, after);
            if (after < flight.Lasts) continue;
            now.HasLanded = true;
            // An egg breaks, as when it falls.
            BagRules.Fall(what);
            Hunter.Now.Noise(what.At, ThrowRules.Heard(what.What));
            Bags.Now.Tell();
        }
    }

    // Everything between the last frame and this one.
    void Strikes(Flight flight, BagThing what, Shown now, float after)
    {
        for (float t = Mathf.Max(0f, after - Time.deltaTime); t <= Mathf.Min(after, flight.Lasts); t += SubStep)
        {
            RoomSpot at = ThrowRules.At(flight, t);
            if (!Hits(flight, what, at)) continue;
            now.HasStruck = true;
            LootThing look = Bags.Now.ThingOf(what.Id);
            float turn = what.At.Turn;
            ThrowRules.Stop(this, flight, t, WideOf(look), Bags.Feet(flight.By), out RoomSpot end);
            end.Turn = turn;
            what.At = Ritual.Now.Platform.Lowered(end);
            Bags.Now.Tell();
            return;
        }
    }

    bool Hits(Flight flight, BagThing what, RoomSpot at)
    {
        if (Hunter.Now.IsAbout && !Hunter.Now.IsDazed && ThrowRules.IsHit(at, flight.Round, Hunter.Now.Where, ThrowRules.HimWide, ThrowRules.HimHigh))
        {
            if (Time.time >= himFrom)
            {
                himFrom = Time.time + ThrowRules.Again;
                float seconds = ThrowRules.Dazes(what.What);
                Hunter.Now.Strike(flight.By, LordHunt.IsOn ? Mathf.Min(seconds, LordReels) : seconds);
                flight.HasStruckHim = true;
            }
            return true;
        }
        MaidState maid = Maid.Now.State;
        if (maid.Mood != MaidMood.Away && ThrowRules.IsHit(at, flight.Round, maid.At, ThrowRules.HimWide, ThrowRules.HerHigh))
        {
            if (Time.time >= herFrom)
            {
                herFrom = Time.time + ThrowRules.Again;
                Maid.Now.Strike();
            }
            return true;
        }
        // It bounces off the stone, and she does not care.
        if (Bride.Now.StandsIn(at.Room) is Vector3 stone && ThrowRules.IsHit(at, flight.Round, new RoomSpot(at.Room, stone), BrideWide, ThrowRules.HerHigh)) return true;
        foreach (int body in Crew.Now.Playing)
        {
            if (body == flight.By || Crew.Now.IsGone(body) || Night.Now.IsTied(body) || Hunter.Now.IsHidden(body) || Ducts.Now.Holds(body)) continue;
            Physique size = Physique.Of((Speaker)body);
            if (!ThrowRules.IsHit(at, flight.Round, Crew.Now.At(body), ManWide, size.Tall - (size.Tall - size.Low) * Crew.Now.StateOf(body).Crouched)) continue;
            flight.Struck = body;
            return true;
        }
        return false;
    }

    // ---- Every computer

    Shown Seen(Flight flight)
    {
        if (!shown.TryGetValue(flight.Number, out Shown now)) shown.Add(flight.Number, now = new Shown { Began = Time.time });
        return now;
    }

    void Update()
    {
        // Whoever lost the control, or what he held, does not throw any more.
        if (thing >= 0 && Time.frameCount - pressedAt > 1) Forget();
        if (Session.Decides) Decide();
        for (int body = 0; body < Crew.Most; body++) wound[body] = Mathf.MoveTowards(wound[body], body == Me ? IsWinding && Bags.Now.Holds(Me) is BagThing mine ? 0.4f + 0.6f * ThrowRules.Power(mine.What, held) : 0f : (State.Winding >> body & 1), WindsUp * Time.deltaTime);
        foreach (Flight flight in State.Flights) Feel(flight, Seen(flight));
        if (State.Flights.Count == 0 && shown.Count > 0) shown.Clear();
    }

    void Feel(Flight flight, Shown now)
    {
        if (now.IsNew)
        {
            now.IsNew = false;
            RoomSpot from = ThrowRules.At(flight, 0f);
            if (House.Now.IsPlaced(from.Room)) Mixer.Here.Play("Broom swishes", House.Now.World(from), 0.45f);
        }
        if (flight.HasStruckHim && !now.HasStruckHim)
        {
            now.HasStruckHim = true;
            RoomSpot him = Hunter.Now.Where;
            if (House.Now.IsPlaced(him.Room)) Mixer.Here.Play("Demon growls", House.Now.World(him) + Vector3.up * ThrowRules.HimHigh * 0.8f, 1f);
        }
        if (flight.Struck != Me || now.HasFelt) return;
        now.HasFelt = true;
        Vector3 push = House.Now.Rooms[flight.Parts[0].Room].transform.TransformDirection(flight.Parts[0].Speed);
        push.y = 0f;
        Crew.Now.Mine.Stagger(ThrowRules.Stumbles);
        Crew.Now.Mine.Nudge(push.normalized * Pushes);
    }

    // How far the arm of somebody is back, from 0 to 1.
    public float Wound(int body) => wound[body];

    // Called by Bags for what nobody holds. Puts it where it is in the air; false when it lies.
    public bool Show(BagThing what, LootThing look, out int room)
    {
        room = -1;
        if (FlightOf(what.Id) is not Flight flight) return false;
        Shown now = Seen(flight);
        float after = Time.time - now.Began;
        Sound(what, flight, now, after);
        if (after >= flight.Lasts) return false;
        RoomSpot at = ThrowRules.At(flight, after);
        room = at.Room;
        Transform place = look.transform, inside = House.Now.Rooms[room].transform;
        bool isFirst = now.Room < 0;
        if (now.Room != room)
        {
            now.Room = room;
            look.gameObject.SetActive(true);
            place.SetParent(inside, true);
            look.Forget();
        }
        place.localScale = ChalkLines.SizeOf(what);
        float part = after / flight.Lasts;
        Quaternion turn = Tumbles(what, flight, part);
        // It turns around its middle, and at the end it stands on its foot.
        Vector3 middle = Vector3.Lerp(turn * Vector3.Scale(look.Bounds.center, place.localScale), Vector3.up * flight.Round, part * part * part), to = at.At - middle;
        if (isFirst) (now.Off, now.Hand) = (place.localPosition - to, place.localRotation);
        float hand = 1f - Mathf.SmoothStep(0f, 1f, after / FromHand);
        // Through a doorway that is over, the hand was in the other room.
        if (room != flight.Parts[0].Room) hand = 0f;
        place.localPosition = to + now.Off * hand;
        place.localRotation = Quaternion.Slerp(turn, now.Hand, hand);
        look.Show(false, House.Now.Rooms[room].IsShown);
        return true;
    }

    static Quaternion Tumbles(BagThing what, Flight flight, float part)
    {
        Vector3 speed = flight.Parts[0].Speed, axis = new Vector3(speed.z, 0f, -speed.x);
        Quaternion rests = Quaternion.Euler(0f, what.At.Turn, 0f);
        if (axis.sqrMagnitude < 0.01f) return rests;
        Size size = Goods.Of(what.What).Size;
        // What is big only leans over and back.
        float degrees = size == Size.Large ? 28f * Mathf.Sin(part * Mathf.PI) : (size == Size.Small ? 1080f : 720f) * (1f - Mathf.Pow(1f - part, 1.5f));
        return Quaternion.AngleAxis(degrees, axis.normalized) * rests;
    }

    void Sound(BagThing what, Flight flight, Shown now, float after)
    {
        foreach (FlightPart part in flight.Parts)
            if (part.Hard > 0.5f && part.Begins > now.Heard && part.Begins <= after) Hits(what, new RoomSpot(part.Room, part.From), part.Hard, false);
        if (now.Heard < flight.Lasts && after >= flight.Lasts) Hits(what, what.At, Mathf.Max(3f, flight.Hard), true);
        now.Heard = after;
    }

    // What breaks only sounds like that when it lies.
    static void Hits(BagThing what, RoomSpot at, float hard, bool isLast)
    {
        if (!House.Now.Hear(at, out Vector3 from, out float length, out int shut)) return;
        string sound = Bags.FallOf(what.What);
        if (!isLast && sound != "Loot clangs" && sound != "Cutlery") sound = "Loot thuds";
        float loud = Mathf.Clamp01((0.2f + 0.09f * hard) * Mathf.Lerp(0.8f, 1.3f, Goods.Of(what.What).Kilos / 8f));
        if (!House.Now.IsPlaced(at.Room)) loud *= HeardHalves / (HeardHalves + length + shut * HeardDoor);
        else from = House.Now.World(at);
        Mixer.Here.Play(sound, from, loud).minDistance = 3f + Goods.Of(what.What).Kilos * 0.15f;
    }

    // ---- The castle, for ThrowRules

    public NpcGround Ground(int room) => House.Now.Ground(room);
    void IThrowWorld.Size(int room, out Vector3 low, out Vector3 high) => Hunter.Now.Castle.Size(room, out low, out high);
    public int Behind(int room, int port, out int behindPort) => House.Now.Behind(room, port, out behindPort);
    public bool IsDoorOpen(int room, int port) => House.Now.IsDoorOpen(room, port);
    public bool IsForbidden(RoomSpot at) => at.Room == NightRing.Hall && LostBasket.Now != null && LostBasket.Now.Holds(at);

    public IReadOnlyList<NpcBox> Solids(int room)
    {
        if (solids[room] != null) return solids[room];
        NpcGround ground = Ground(room);
        solids[room] = new List<NpcBox>();
        foreach (NpcBox box in Hunter.Now.Castle.Solids(room))
        {
            if (FillsDoorway(ground, box)) continue;
            NpcBox one = box;
            // A mirrored one has a side below 0.
            one.Half = new Vector3(Mathf.Abs(box.Half.x), Mathf.Abs(box.Half.y), Mathf.Abs(box.Half.z));
            solids[room].Add(one);
        }
        return solids[room];
    }

    // The bricks of a door that led nowhere when the castle was read. Behind says it every night.
    static bool FillsDoorway(NpcGround ground, NpcBox box)
    {
        for (int i = 0; i < ground.Ports.Length; i++)
        {
            Vector3 off = box.Middle - ground.Ports[i], outward = ground.PortsOut[i];
            float along = Vector3.Dot(off, outward), aside = off.x * outward.z - off.z * outward.x;
            if (Mathf.Abs(along) < 0.8f && Mathf.Abs(aside) < 1.2f && off.y > 0.3f && off.y < 3.4f) return true;
        }
        return false;
    }
}
