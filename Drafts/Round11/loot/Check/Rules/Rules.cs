// Four people who do anything at any moment, a million times. Throws when something is not right.
using System;
using System.Linq;
using UnityEngine;

static class Test
{
    static void Must(bool isRight, string what) { if (!isRight) throw new Exception("WRONG: " + what); }

    static void Main()
    {
        var chance = new System.Random(7);
        var rules = new BagRules(new BagsState());
        BagsState now = rules.Now;
        int refused = 0, taken = 0, second = 0, nights = 0, fell = 0;
        const int Home = 1;
        void Fill() { for (int i = 0; i < 40; i++) rules.Lay((Good)chance.Next(1, Goods.Count), new RoomSpot(chance.Next(0, 5), new Vector3(chance.Next(0, 5), 0f, 0f)), i % 3 == 0 ? i + 1 : 0); }
        Fill();
        for (int step = 0; step < 1000000; step++)
        {
            int body = chance.Next(4), before = now.Things.Count;
            RoomSpot at = new RoomSpot(chance.Next(0, 5), new Vector3(chance.Next(0, 5), 0f, 0f));
            int act = chance.Next(100);
            if (act < 50)
            {
                BagThing thing = now.Things[chance.Next(before)];
                bool wasFree = !thing.IsCarried, wasLaden = rules.IsLaden(body);
                int had = now.Things.Count(t => t.Body == body);
                bool got = rules.Take(body, thing.Id);
                Must(!got || wasFree && !wasLaden, "took what is not free, or with full arms");
                if (got) { taken++; Must(thing.Body == body && now.Things.Count(t => t.Body == body) == had + 1, "not in the pocket"); }
                else refused++;
                // The same click by somebody else, a moment later.
                if (got) { int other = (body + 1 + chance.Next(3)) % 4; Must(!rules.Take(other, thing.Id) && thing.Body == body, "two have the same thing"); second++; }
            }
            else if (act < 70) { bool laden = rules.IsLaden(body); Must(!(rules.Choose(body, chance.Next(-1, 5)) && laden), "chose with full arms"); }
            else if (act < 94)
            {
                BagThing held = rules.Held(body);
                bool put = rules.Put(body, at, true);
                Must(put == (held != null) && (held == null || !held.IsCarried && held.At.Room == at.Room), "put down");
            }
            else if (act < 97)
            {
                int had = now.Things.Count(t => t.Body == body);
                Must(rules.DropAll(body, _ => at) == had && now.Things.All(t => t.Body != body), "drop all");
                fell += had;
            }
            else if (act < 98) { bool had = rules.Held(body) != null; Must((rules.Spend(body) != Good.None) == had && now.Things.Count == before - (had ? 1 : 0), "spend"); }
            else if (act < 99) { Good what = (Good)chance.Next(1, Goods.Count); bool gone = rules.Remove(what, at, 1.5f); Must(now.Things.Count == before - (gone ? 1 : 0), "remove"); }
            else
            {
                var stay = now.Things.Where(t => t.IsCarried || t.At.Room == Home || !Goods.IsLoot(t.What)).Select(t => t.Id).ToArray();
                rules.Clear((uint)step, Home);
                Must(now.Things.Select(t => t.Id).SequenceEqual(stay), "a new night");
                nights++;
                // Not without end: what was brought home is sold.
                now.Things.RemoveAll(t => !t.IsCarried);
                Fill();
            }
            foreach (var one in now.Things.Where(t => t.IsCarried).GroupBy(t => (t.Body, t.Slot)))
            {
                Must(one.Count() == 1, "two in one slot");
                Must(one.Key.Slot == BagRules.Arms == (Goods.Of(one.First().What).Size == Size.Large), "large outside the arms");
                Must(one.Key.Slot >= 0 && one.Key.Slot <= BagRules.Arms, "a slot that is not there");
            }
        }
        Console.WriteLine($"A million acts right: {taken} taken, {refused} refused, {second} times two at once, {fell} fell, {nights} nights.");

        foreach (Good[] load in new[] { new[] { Good.PocketWatch }, new[] { Good.Doll }, new[] { Good.Crow }, new[] { Good.Suitcase }, new[] { Good.Suitcase, Good.Helmet, Good.Basin }, new[] { Good.Skeleton }, new[] { Good.Bust }, new[] { Good.Bust, Good.Suitcase, Good.Helmet } })
        {
            var one = new BagRules(new BagsState());
            foreach (Good good in load.Skip(1).Append(load[0])) one.Lay(good, default);
            foreach (BagThing thing in one.Now.Things.ToArray()) Must(one.Take(0, thing.Id), "take " + thing.What);
            Must(one.Choose(0, 0) || one.IsLaden(0), "choose");
            Console.WriteLine($"{string.Join(" + ", load.Select(g => $"{Goods.Of(g).Name} {Goods.Of(g).Kilos} kg"))}: in the hand {one.Held(0).What}, {one.Slows(0) * 100:0}% slower");
        }
    }
}
