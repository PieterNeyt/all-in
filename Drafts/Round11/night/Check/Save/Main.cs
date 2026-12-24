using System;
using System.Linq;
using System.Text.Json;
using UnityEngine;

// Stands in for Unity's: fields only, as Unity does it.
public static class JsonUtility
{
    static readonly JsonSerializerOptions fields = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
    public static string ToJson(object what) => JsonSerializer.Serialize(what, what.GetType(), fields);
    public static T FromJson<T>(string words) => JsonSerializer.Deserialize<T>(words, fields);
}

public class Crew
{
    public static readonly Crew Now = new();
    public readonly RoomSpot[] Places = new RoomSpot[4];
    public RoomSpot At(int body) => Places[body];
}

// A hundred thousand evenings that are kept, given back and gone on with, by the real Keep of Bags.
static class Test
{
    const int Free = 1 << 0 | 1 << 1 | 1 << 2 | 1 << 6 | 1 << 9, Home = NightRing.Bedroom;
    static readonly System.Random chance = new(5);
    static void Must(bool isRight, string what) { if (!isRight) throw new Exception("WRONG: " + what); }
    static RoomSpot Anywhere() => new(chance.Next(3) == 0 ? Home : chance.Next(2, 9), new Vector3(chance.Next(5), 0f, chance.Next(5)));

    static void Main()
    {
        int kept = 0, lost = 0, tools = 0;
        for (int evening = 0; evening < 100000; evening++)
        {
            var bags = new Keeper { State = new BagsState() };
            var rules = new BagRules(bags.State);
            for (int i = 0; i < 25; i++) rules.Lay((Good)chance.Next(1, Goods.Count), Anywhere(), i % 3 == 0 ? i + 1 : 0);
            for (int i = 0; i < 12; i++) { rules.Take(chance.Next(4), bags.State.Things[chance.Next(25)].Id); rules.Choose(chance.Next(4), chance.Next(3)); }
            for (int body = 0; body < 4; body++) Crew.Now.Places[body] = Anywhere();
            bool IsHome(BagThing t) => (t.IsCarried ? Crew.Now.At(t.Body) : t.At).Room == Home;
            var right = bags.State.Things.Where(t => IsHome(t) || !Goods.IsLoot(t.What)).Select(t => (t.Id, t.What)).ToArray();
            lost += 25 - right.Length;

            var night = new NightState();
            var course = new NightRules(night, new System.Random(evening), NightRing.Deal);
            course.Begin(Free); course.Earn(chance.Next(200)); course.Unlock(3);
            string words = bags.Keep();

            var next = new NightState();
            new NightRules(next, new System.Random(evening + 1), NightRing.Deal).GoOn(night.Number + 1, night.Money, night.Opened);
            var back = new BagRules(JsonUtility.FromJson<BagsState>(words));
            // As Bags does it when the seed of the night is another one.
            Must(back.Now.Seed != next.Seed, "the new night brings no loot");
            back.Clear(next.Seed, Home);
            back.Lay(Good.PocketWatch, Anywhere());
            Must(back.Now.Things.Take(right.Length).Select(t => (t.Id, t.What)).SequenceEqual(right), "something else came back");
            Must(back.Now.Things.Select(t => t.Id).Distinct().Count() == back.Now.Things.Count, "two things with one number");
            Must(back.Now.Things.All(t => !t.IsCarried && t.Place == 0), "somebody has it already, or it lies in a shut place");
            Must(back.Now.Things.Take(right.Length).All(t => !Goods.IsLoot(t.What) || t.At.Room == Home), "loot outside");
            Must(back.Now.Chosen.Length == 4 && next.Money == night.Money && next.Phase == NightPhase.Home && next.HasKey && NightRules.Has(next.Opened, 3), "money or rooms");
            kept += right.Length; tools += right.Count(r => !Goods.IsLoot(r.What));
        }
        Console.WriteLine($"All good: {kept} things came back ({tools} of Gerald), {lost} left in the castle are gone.");
    }
}
