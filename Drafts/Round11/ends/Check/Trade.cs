// Four people at the window who quit at any moment. Real: BagRules, BasketRules, Goods. Copied by hand from Shop, Bags and NightSave, because they need a scene: Table below.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using UnityEngine;

class Kept { public int Money; public string Bags; public List<Good> Load; }

class Table
{
    public const int Bedroom = 0;
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };

    public BagRules Bags = new BagRules(new BagsState());
    public List<Good> Load = new List<Good>();
    public int Money, Paid;
    public bool IsUp;
    // The way it was before this part: not kept after a trade, and nothing of the basket.
    public bool IsOld;
    public string Disk;
    BasketRules rules = new BasketRules();
    bool isTraded;

    public static RoomSpot Plank(Good good) => new RoomSpot(Bedroom, new Vector3((int)good, 1f, 9f));

    // Shop.Judge
    public bool Buy(int body, Good good)
    {
        if (Bags.Now.Things.Exists(t => t.What == good && !t.IsCarried && (t.At.At - Plank(good).At).sqrMagnitude < 0.01f)) return false;
        if (Goods.Of(good).Coins > Money) return false;
        Money -= Goods.Of(good).Coins;
        if (!Bags.Give(body, good)) Bags.Lay(good, Plank(good));
        isTraded = true;
        return true;
    }

    public void Sell(int body)
    {
        if (!IsUp && Goods.IsLoot(Bags.Held(body)?.What ?? Good.None)) Put(Bags.Spend(body));
    }

    void Put(Good good)
    {
        Load.Add(good);
        rules.Put();
        isTraded = true;
    }

    // Shop.Decide
    public void Step(float delta)
    {
        if (!IsUp)
            for (Good good = Good.Cutlery; good <= Good.Bust; good++)
                while (Bags.Remove(good, new RoomSpot(Bedroom, default), 0.34f)) Put(good);
        int paid = rules.Advance(delta, Load.Count);
        IsUp = rules.IsUp;
        if (paid > Paid)
        {
            Money += Goods.Of(Load[Paid]).Coins;
            Paid++;
            if (Paid == Load.Count) isTraded = true;
        }
        if (isTraded && !IsOld) Keep();
        isTraded = false;
        if (rules.IsEmpty && Paid > 0)
        {
            Load.Clear();
            Paid = 0;
        }
    }

    // NightSave.Keep, with Bags.Keep and Shop.Keep
    public void Keep()
    {
        var bags = new BagsState { Last = Bags.Now.Last };
        foreach (BagThing thing in Bags.Now.Things) bags.Things.Add(new BagThing { Id = thing.Id, What = thing.What, At = thing.IsCarried ? new RoomSpot(Bedroom, new Vector3(3f, 0f, 3f)) : thing.At });
        Disk = JsonSerializer.Serialize(new Kept { Money = Money, Bags = JsonSerializer.Serialize(bags, Fields), Load = IsOld ? new List<Good>() : Load.Skip(Paid).ToList() }, Fields);
    }

    public static Table GoOn(string disk, bool isOld)
    {
        var kept = JsonSerializer.Deserialize<Kept>(disk, Fields);
        var next = new Table { Money = kept.Money, IsOld = isOld, Disk = disk };
        next.Bags.Now = JsonSerializer.Deserialize<BagsState>(kept.Bags, Fields);
        foreach (Good good in kept.Load) next.Put(good);
        return next;
    }

    // Everything that there is: the coins, and every thing by its price.
    public int Worth => Money + Bags.Now.Things.Sum(t => Goods.Of(t.What).Coins) + Load.Skip(Paid).Sum(g => Goods.Of(g).Coins);
    // The tools, the worth of all else, and the loose loot. In the middle of paying the last piece can lie in the basket again, for the same worth.
    public string Look => string.Join(" ", Bags.Now.Things.Select(t => t.What).Where(g => !Goods.IsLoot(g)).OrderBy(g => g)) + " / " + (Worth - Bags.Now.Things.Where(t => !Goods.IsLoot(t.What)).Sum(t => Goods.Of(t.What).Coins)) + " / " + string.Join(" ", Bags.Now.Things.Select(t => t.What).Where(g => Goods.IsLoot(g)).OrderBy(g => g));
}

static class Test
{
    static void Must(bool isRight, string what) { if (!isRight) throw new Exception("WRONG: " + what); }

    static void Main()
    {
        Run(false, 7);
        Run(true, 7);
    }

    static void Run(bool isOld, int seed)
    {
        var chance = new System.Random(seed);
        var table = new Table { IsOld = isOld };
        int bought = 0, plank = 0, refused = 0, sold = 0, quits = 0, inBasket = 0, halfPaid = 0, changed = 0, lost = 0;
        table.Keep();
        for (int step = 0; step < 300000; step++)
        {
            int body = chance.Next(4), act = chance.Next(100), worth = table.Worth;
            BagRules bags = table.Bags;
            // Somebody comes in with loot, somebody else used what was bought: both are kept, as in Night.Decide.
            if (chance.Next(20) == 0)
            {
                if (bags.Now.Things.Count(t => Goods.IsLoot(t.What)) < 6) for (int i = 0; i < 8; i++) bags.Lay((Good)chance.Next(1, (int)Good.Bust + 1), new RoomSpot(Table.Bedroom, new Vector3(chance.Next(2, 6), 0f, 3f)));
                if (bags.Now.Things.Count(t => !Goods.IsLoot(t.What)) > 12) bags.Now.Things.RemoveAll(t => !Goods.IsLoot(t.What) && chance.Next(2) == 0);
                table.Keep();
                worth = table.Worth;
            }
            if (act < 25) { if (bags.Now.Things.Count > 0) bags.Take(body, bags.Now.Things[chance.Next(bags.Now.Things.Count)].Id); }
            else if (act < 35) bags.Choose(body, chance.Next(3));
            // Down on the floor, or in the basket.
            else if (act < 45) bags.Put(body, new RoomSpot(Table.Bedroom, chance.Next(2) == 0 ? new Vector3(4f, 0f, 3f) : new Vector3(0.1f, 0f, 0.1f)), false);
            else if (act < 55) { int before = table.Load.Count; table.Sell(body); sold += table.Load.Count - before; }
            else if (act < 65)
            {
                var good = (Good)chance.Next((int)Good.Torch, Goods.Count);
                int had = bags.Now.Things.Count(t => t.Body == body), money = table.Money, things = bags.Now.Things.Count;
                bool hasRoom = bags.HasRoom(body, good);
                if (table.Buy(body, good))
                {
                    bought++;
                    BagThing thing = bags.Now.Things.Last();
                    Must(bags.Now.Things.Count == things + 1 && table.Money == money - Goods.Of(good).Coins, "paid once for one thing");
                    Must(thing.What == good && (hasRoom ? thing.Body == body && bags.Now.Things.Count(t => t.Body == body) == had + 1 : !thing.IsCarried), "one click: in his slot, or on the plank when all are full");
                    if (!hasRoom) { plank++; Must(!table.Buy((body + 1) % 4, good), "sold again while it lies on the plank"); }
                }
                else { refused++; Must(table.Money == money && bags.Now.Things.Count == things, "refused, and still changed"); }
            }
            Must(table.Worth == worth, "something came or went by itself");
            foreach (var one in bags.Now.Things.Where(t => t.IsCarried).GroupBy(t => (t.Body, t.Slot))) Must(one.Count() == 1, "two in one slot");
            table.Step(chance.Next(20) == 0 ? 3f : (float)chance.NextDouble() * 0.3f);
            Must(table.Worth == worth, "the basket paid too much or too little");

            if (chance.Next(40) > 0) continue;
            quits++;
            if (table.Load.Count > table.Paid) inBasket++;
            if (table.Paid > 0 && table.Paid < table.Load.Count) halfPaid++;
            Table next = Table.GoOn(table.Disk, isOld);
            if (next.Look != table.Look) changed++;
            if (next.Worth < table.Worth) lost++;
            if (!isOld) Must(next.Look == table.Look, $"after going on: {next.Look} and not {table.Look}");
            table = next;
        }
        Must(table.Bags.Now.Things.Select(t => t.Id).Distinct().Count() == table.Bags.Now.Things.Count, "two things with one number");
        Console.WriteLine($"{(isOld ? "Kept as before" : "Kept after every trade")}: {bought} bought ({plank} on the plank), {refused} refused, {sold} sold by hand, {quits} times quit, {inBasket} with something unpaid in the basket, {halfPaid} while he was paying: {changed} times not the same after going on, {lost} times poorer.");
    }
}
