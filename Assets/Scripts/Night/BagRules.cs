using System;
using System.Collections.Generic;

// One loose thing. It lies At, or somebody has it in a slot.
[Serializable]
public class BagThing
{
    public int Id;
    public Good What;
    // Who has it, or -1. The slot is one of his own, or both Arms, or the Sack on his back.
    public int Body = -1, Slot;
    // Who has the other end of something that takes two, or waits there for a second one. Or -1.
    public int Other = -1;
    // Coins more or less than its kind is worth.
    public int Extra;
    public RoomSpot At;
    // The number of the Stash it was found in, 0 for none.
    public int Place;
    // It came down hard.
    public bool HasFallen;
    // Only goes up: how often the music box began by itself.
    public int Plays;
    // Only goes up: how often it moved in a hand, see LifeRules.
    public int Stirs;
    // Rare things bite once.
    public bool HasBitten;
    // Of a horn how often it was blown, of goggles the seconds of battery that are gone tonight. Every one its own.
    public float Used;

    public bool IsCarried => Body >= 0;
}

[Serializable]
public class BagsState
{
    public List<BagThing> Things = new List<BagThing>();
    // The slot of every body that is in its hand.
    public int[] Chosen = new int[4];
    // The places that stand open, as Bags.Key says it.
    public List<int> Open = new List<int>();
    public int Last;
    // Only goes up: how often he came for his heart.
    public int TakenBack;
    // Of the night this was laid for.
    public uint Seed;
}

// What four people can do with their things. No scene and no network, so it can be tried without Unity.
public class BagRules
{
    // The nerd has one more, see SkillRules.
    public const int Most = CarryRules.Slots + 1, Arms = Most, Sack = Most + 1;
    public const float Light = 2f, Medium = 8f, MediumSlows = 0.15f, HeavySlows = 0.35f, StrongSlows = 0.15f, PieceSlows = 0.05f;

    public BagsState Now;

    public BagRules(BagsState now) => Now = now;

    public BagThing Find(int id) => Now.Things.Find(t => t.Id == id);
    // A loop and no Find: many times a frame, and this leaves no garbage.
    public static int WorthOf(BagThing thing) => Goods.Of(thing.What).Coins + thing.Extra;

    public BagThing In(int body, int slot)
    {
        foreach (BagThing thing in Now.Things) if (thing.Body == body && thing.Slot == slot || slot == Arms && thing.IsCarried && thing.Other == body) return thing;
        return null;
    }
    public static int SlotsOf(int body) => SkillRules.HasCase(body) ? Most : CarryRules.Slots;
    public bool HasFullSack(int body) => In(body, Sack) != null;
    public bool IsLaden(int body) => In(body, Arms) != null;
    public BagThing Held(int body) => In(body, Arms) ?? In(body, Now.Chosen[body]);

    // The slot where something new goes: the hand when that is empty. -1 when all are full.
    int Free(int body)
    {
        if (In(body, Now.Chosen[body]) == null) return Now.Chosen[body];
        for (int slot = 0; slot < SlotsOf(body); slot++) if (In(body, slot) == null) return slot;
        return -1;
    }

    public bool HasRoom(int body, Good what) => !IsLaden(body) && (Goods.Of(what).Size == Size.Large || Free(body) >= 0);

    // Whoever comes second finds it gone.
    public bool Take(int body, int id)
    {
        BagThing thing = Find(id);
        if (thing == null || thing.IsCarried || !HasRoom(body, thing.What)) return false;
        LetGo(body);
        // The first one waits at his end until somebody takes the other one.
        if (thing.What == Good.Coffin && thing.Other < 0)
        {
            thing.Other = body;
            return true;
        }
        thing.Slot = Goods.Of(thing.What).Size == Size.Large ? Arms : Free(body);
        (thing.Body, thing.Place, thing.HasFallen) = (body, 0, false);
        return true;
    }

    // He does not wait at anything any more.
    public bool LetGo(int body)
    {
        BagThing waits = Now.Things.Find(t => !t.IsCarried && t.Other == body);
        if (waits != null) waits.Other = -1;
        return waits != null;
    }

    // Something that was not there before, straight into a free slot. False, and nothing made, when he has none.
    public bool Give(int body, Good what)
    {
        if (!HasRoom(body, what)) return false;
        Lay(what, default);
        return Take(body, Now.Last);
    }

    public bool Choose(int body, int slot)
    {
        if (slot < 0 || slot >= SlotsOf(body) || IsLaden(body)) return false;
        Now.Chosen[body] = slot;
        return true;
    }

    // Something heavy from the arms into the bag, or out of it again. Not what takes two.
    public bool Stow(int body)
    {
        if (!SkillRules.HasSack(body)) return false;
        BagThing arms = In(body, Arms), sack = In(body, Sack);
        if ((arms == null) == (sack == null) || arms != null && arms.What == Good.Coffin) return false;
        // With his arms full he does not wait at a coffin any more.
        LetGo(body);
        if (sack != null) sack.Slot = Arms;
        else arms.Slot = Sack;
        return true;
    }

    public bool Put(int body, RoomSpot at, bool falls)
    {
        BagThing thing = Held(body);
        if (thing == null) return false;
        Drop(thing, at, falls);
        return true;
    }

    static void Drop(BagThing thing, RoomSpot at, bool falls)
    {
        (thing.Body, thing.Slot, thing.Other, thing.At, thing.HasFallen) = (-1, 0, -1, at, false);
        if (falls) Fall(thing);
    }

    public static void Fall(BagThing thing)
    {
        thing.HasFallen = true;
        if (thing.What == Good.Egg) thing.Extra = Quirks.Broken;
    }

    // Longer in a warm hand. False when it does not grow any more.
    public static bool Grow(BagThing egg)
    {
        if (egg.Extra == Quirks.Broken || egg.Extra == Quirks.MostGrown) return false;
        egg.Extra++;
        return true;
    }

    public void Lay(Good what, RoomSpot at, int place = 0) => Now.Things.Add(new BagThing { Id = ++Now.Last, What = what, At = at, Place = place });

    public Good Spend(int body)
    {
        BagThing thing = Held(body);
        if (thing == null) return Good.None;
        Now.Things.Remove(thing);
        return thing.What;
    }

    // Where says for the first, the second and so on where it lands. Gives how many fell.
    public int DropAll(int body, Func<int, RoomSpot> where)
    {
        LetGo(body);
        List<BagThing> his = Now.Things.FindAll(t => t.IsCarried && (t.Body == body || t.Other == body));
        for (int i = 0; i < his.Count; i++) Drop(his[i], where(i), true);
        return his.Count;
    }

    // The nearest one that lies within reach.
    public BagThing Near(Good what, RoomSpot near, float within)
    {
        BagThing best = null;
        float least = within;
        foreach (BagThing thing in Now.Things)
        {
            float far = (thing.At.At - near.At).magnitude;
            if (thing.IsCarried || thing.What != what || thing.At.Room != near.Room || far > least) continue;
            (best, least) = (thing, far);
        }
        return best;
    }

    public bool Remove(Good what, RoomSpot near, float within) => Now.Things.Remove(Near(what, near, within));

    // What was not brought home is gone; what Gerald sold stays where it is.
    public void Clear(uint seed, int home)
    {
        Now.Things.RemoveAll(t => Goods.IsLoot(t.What) && !t.IsCarried && t.At.Room != home);
        Now.Open.Clear();
        Now.Seed = seed;
    }

    // The part of the speed that is lost: what is in the hands by its weight, every medium piece in the slots, and the full bag of the bro.
    public float Slows(int body)
    {
        BagThing held = Held(body);
        float kilos = held == null ? 0f : Goods.Of(held.What).Kilos, slows = kilos > Medium ? (SkillRules.HasSack(body) ? StrongSlows : HeavySlows) : kilos > Light ? MediumSlows : 0f;
        foreach (BagThing thing in Now.Things) if (thing.Body == body && Goods.Of(thing.What).Size == Size.Medium) slows += PieceSlows;
        return HasFullSack(body) ? slows + StrongSlows : slows;
    }
}
