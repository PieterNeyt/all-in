using System;
using System.Collections.Generic;

// One loose thing. It lies At, or somebody has it in a slot.
[Serializable]
public class BagThing
{
    public int Id;
    public Good What;
    // Who has it, or -1. The slot is one of the three, or both Arms.
    public int Body = -1, Slot;
    public RoomSpot At;
    // The number of the Stash it was found in, 0 for none.
    public int Place;
    // It came down hard.
    public bool HasFallen;
    // Only goes up: how often the music box began by itself.
    public int Plays;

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
    // Of the night this was laid for.
    public uint Seed;
}

// What four people can do with their things. No scene and no network, so it can be tried without Unity.
public class BagRules
{
    public const int Slots = CarryRules.Slots, Arms = Slots;
    public const float Light = 2f, Medium = 8f, MediumSlows = 0.15f, HeavySlows = 0.35f, PieceSlows = 0.05f;

    public BagsState Now;

    public BagRules(BagsState now) => Now = now;

    public BagThing Find(int id) => Now.Things.Find(t => t.Id == id);
    public BagThing In(int body, int slot) => Now.Things.Find(t => t.Body == body && t.Slot == slot);
    public bool IsLaden(int body) => In(body, Arms) != null;
    public BagThing Held(int body) => In(body, Arms) ?? In(body, Now.Chosen[body]);

    // The slot where something new goes: the hand when that is empty. -1 when all are full.
    int Free(int body)
    {
        if (In(body, Now.Chosen[body]) == null) return Now.Chosen[body];
        for (int slot = 0; slot < Slots; slot++) if (In(body, slot) == null) return slot;
        return -1;
    }

    public bool HasRoom(int body, Good what) => !IsLaden(body) && (Goods.Of(what).Size == Size.Large || Free(body) >= 0);

    // Whoever comes second finds it gone.
    public bool Take(int body, int id)
    {
        BagThing thing = Find(id);
        if (thing == null || thing.IsCarried || !HasRoom(body, thing.What)) return false;
        thing.Slot = Goods.Of(thing.What).Size == Size.Large ? Arms : Free(body);
        (thing.Body, thing.Place, thing.HasFallen) = (body, 0, false);
        return true;
    }

    public bool Choose(int body, int slot)
    {
        if (slot < 0 || slot >= Slots || IsLaden(body)) return false;
        Now.Chosen[body] = slot;
        return true;
    }

    public bool Put(int body, RoomSpot at, bool falls)
    {
        BagThing thing = Held(body);
        if (thing == null) return false;
        Drop(thing, at, falls);
        return true;
    }

    static void Drop(BagThing thing, RoomSpot at, bool falls) => (thing.Body, thing.Slot, thing.At, thing.HasFallen) = (-1, 0, at, falls);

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
        List<BagThing> his = Now.Things.FindAll(t => t.Body == body);
        for (int i = 0; i < his.Count; i++) Drop(his[i], where(i), true);
        return his.Count;
    }

    // The nearest one that lies within reach.
    public bool Remove(Good what, RoomSpot near, float within)
    {
        BagThing best = null;
        float least = within;
        foreach (BagThing thing in Now.Things)
        {
            float far = (thing.At.At - near.At).magnitude;
            if (thing.IsCarried || thing.What != what || thing.At.Room != near.Room || far > least) continue;
            (best, least) = (thing, far);
        }
        return best != null && Now.Things.Remove(best);
    }

    // What was not brought home is gone; what Gerald sold stays where it is.
    public void Clear(uint seed, int home)
    {
        Now.Things.RemoveAll(t => Goods.IsLoot(t.What) && !t.IsCarried && t.At.Room != home);
        Now.Open.Clear();
        Now.Seed = seed;
    }

    // The part of the speed that is lost: what is in the hands by its weight, and every medium piece in the slots.
    public float Slows(int body)
    {
        BagThing held = Held(body);
        float kilos = held == null ? 0f : Goods.Of(held.What).Kilos, slows = kilos > Medium ? HeavySlows : kilos > Light ? MediumSlows : 0f;
        foreach (BagThing thing in Now.Things) if (thing.Body == body && Goods.Of(thing.What).Size == Size.Medium) slows += PieceSlows;
        return slows;
    }
}
