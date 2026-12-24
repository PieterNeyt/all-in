using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum StashKind : byte { Open, Inside, Below, Behind }

static class Test
{
    static void Must(bool isRight, string what) { if (!isRight) throw new Exception("WRONG: " + what); }
    static RoomSpot At(float x, float z = 0f, int room = 2, float y = 0f) => new RoomSpot(room, new Vector3(x, y, z));

    static void Main()
    {
        Coffin();
        Egg();
        Rope();
        Anything();
        Laid();
        Console.WriteLine("all right");
    }

    static void Coffin()
    {
        var rules = new BagRules(new BagsState());
        rules.Lay(Good.Coffin, At(0f));
        BagThing coffin = rules.Now.Things[0];
        Must(rules.Take(1, 1) && !coffin.IsCarried && !rules.IsLaden(1) && coffin.Other == 1, "the first one waits");
        Must(rules.Take(1, 1) && !coffin.IsCarried, "nobody takes both ends");
        Must(rules.Take(3, 1) && coffin.Body == 3 && rules.IsLaden(1) && rules.IsLaden(3), "the second one lifts it");
        Must(!rules.Take(0, 1), "a third one");
        Must(rules.Slows(1) == BagRules.HeavySlows && rules.Slows(3) == BagRules.HeavySlows, "both are slow");
        Must(rules.Put(1, At(1f), false) && !rules.IsLaden(1) && !rules.IsLaden(3) && coffin.Other == -1, "whoever lets go lets go for both");
        rules.Take(1, 1);
        rules.Lay(Good.Bust, At(0f));
        Must(rules.Take(1, 2) && coffin.Other == -1, "whoever takes something else does not wait");
        rules.Put(1, At(0f), false);
        rules.Take(0, 1);
        rules.Take(2, 1);
        Must(rules.DropAll(0, _ => At(5f)) == 1 && !coffin.IsCarried && !rules.IsLaden(2), "one of them is taken");
        rules.Take(0, 1);
        rules.Take(2, 1);
        Must(rules.Spend(0) == Good.Coffin && !rules.IsLaden(2), "sold by the one at the other end");
    }

    static void Egg()
    {
        var rules = new BagRules(new BagsState());
        rules.Give(0, Good.Egg);
        BagThing egg = rules.Held(0);
        for (int i = 0; i < 100; i++) BagRules.Grow(egg);
        Must(BagRules.WorthOf(egg) == 35, "as big as it gets");
        rules.Put(0, At(0f), false);
        rules.Take(1, egg.Id);
        Must(BagRules.WorthOf(egg) == 35, "from hand to hand");
        rules.Put(1, At(0f), true);
        Must(BagRules.WorthOf(egg) == 1 && !BagRules.Grow(egg), "broken is broken");
    }

    static void Rope()
    {
        Must(RopeRules.IsTight(At(-1f), At(1f)) && !RopeRules.IsTight(At(-1f), At(1f, 0f, 3)) && !RopeRules.IsTight(At(-4f), At(4f)) && !RopeRules.IsTight(At(0f), At(0.5f)), "tight");
        Must(RopeRules.Trips(At(-1f), At(1f), At(0.2f, 0.3f)) && !RopeRules.Trips(At(-1f), At(1f), At(0.2f, 0.6f)) && !RopeRules.Trips(At(-1f), At(1f), At(0.95f, 0.1f)) && !RopeRules.Trips(At(-1f), At(1f), At(0f, 0f, 2, 3f)), "over it");
        // At his quickest and 30 pictures a second he does not go past it between two of them.
        for (float from = 0f; from < 0.3f; from += 0.01f)
        {
            bool isHit = false;
            for (float z = -3f + from; z < 3f; z += 6.6f / 30f) isHit |= RopeRules.Trips(At(-1f), At(1f), At(0f, z));
            Must(isHit, "he ran through it");
        }
    }

    // Everything that can go wrong, by people who do not think.
    static void Anything()
    {
        var chance = new System.Random(7);
        var rules = new BagRules(new BagsState());
        BagsState now = rules.Now;
        int pairs = 0, waits = 0, broke = 0;
        for (int step = 0; step < 1000000; step++)
        {
            if (step % 5000 == 0)
            {
                now.Things.Clear();
                for (int i = 0; i < 24; i++) rules.Lay(i < 4 ? Good.Coffin : (Good)chance.Next(1, Goods.Count), At(chance.Next(0, 5)));
            }
            int body = chance.Next(4), act = chance.Next(100);
            if (now.Things.Count > 0 && act < 60) rules.Take(body, now.Things[chance.Next(now.Things.Count)].Id);
            else if (act < 70) rules.Choose(body, chance.Next(3));
            else if (act < 94) rules.Put(body, At(chance.Next(0, 5)), chance.Next(2) == 0);
            else if (act < 97) rules.DropAll(body, _ => At(1f));
            else if (act < 98) rules.Spend(body);
            else if (act < 99) rules.LetGo(body);
            else rules.Remove(Good.Heart, At(1f), 1.6f);
            for (int who = 0; who < 4; who++)
            {
                Must(now.Things.Count(t => t.IsCarried && t.Slot == BagRules.Arms && (t.Body == who || t.Other == who)) <= 1, "two big things");
                for (int slot = 0; slot < BagRules.Slots; slot++) Must(now.Things.Count(t => t.Body == who && t.Slot == slot) <= 1, "two in one slot");
                Must(now.Things.Count(t => !t.IsCarried && t.Other == who) <= 1, "waits at two");
            }
            foreach (BagThing thing in now.Things)
            {
                Must(thing.Other < 0 || thing.What == Good.Coffin && thing.Other != thing.Body, "an end of what has no ends");
                Must(!(thing.What == Good.Coffin && thing.IsCarried && thing.Other < 0), "a coffin by one");
                if (thing.Other >= 0) { if (thing.IsCarried) pairs++; else waits++; }
                if (thing.Extra == Quirks.Broken) broke++;
            }
        }
        Must(pairs > 1000 && waits > 1000 && broke > 1000, "it was not tried");
        Console.WriteLine("a million acts of four people");
    }

    // The table of LootSpawn with places as in the plan: 30, of which a part fits big things.
    static void Laid()
    {
        var chance = new System.Random(3);
        var places = Enumerable.Range(1, 30).Select(i => (i, (StashKind)(i % 4), i % 5 == 0 ? Size.Large : i % 2 == 0 ? Size.Medium : Size.Small)).ToList();
        const int Nights = 20000;
        foreach (var room in LootSpawn.Rooms)
            foreach (bool isAlone in new[] { true, false })
            {
                var seen = new Dictionary<Good, int>();
                double coins = 0, before = 0;
                for (int i = 0; i < Nights; i++)
                {
                    Good[] kinds = room.Value.kinds.Where(k => k != Good.Coffin || !isAlone).ToArray(), old = room.Value.kinds.Where(k => !Goods.IsOdd(k)).ToArray();
                    var laid = LootSpawn.Fill(chance, room.Value.count, kinds, places);
                    foreach (Good odd in laid.Select(l => l.what).Where(Goods.IsOdd)) seen[odd] = seen.GetValueOrDefault(odd) + 1;
                    Must(laid.Select(l => l.what).Where(Goods.IsOdd).Distinct().Count() == laid.Count(l => Goods.IsOdd(l.what)), "two of a kind");
                    coins += laid.Sum(l => Goods.Of(l.what).Coins);
                    before += LootSpawn.Fill(chance, room.Value.count, old, places).Sum(l => Goods.Of(l.what).Coins);
                }
                Console.WriteLine($"{room.Key}, {(isAlone ? "alone" : "together")}: {before / Nights:0} coins, now {coins / Nights:0}; " + string.Join(", ", seen.Select(s => $"{s.Key} in {100 * s.Value / Nights}% of nights")));
            }
    }
}
