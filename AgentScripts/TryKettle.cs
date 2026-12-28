using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The brewing in the scene Night: alone from the fire to the brew, wrong, two at once, away with an ingredient, caught, kept for the next evening. Temp/Shots/kettle.txt and kettle_*.png
public static class TryKettle
{
    const string Log = "Temp/Shots/kettle.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const int Friend = 2;

    static NightHands hands;
    static RitualState State => Ritual.Now.State;
    static int Me => NightHands.Me;

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        hands = new NightHands("Temp/Shots/kettle_", 400f, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            await hands.Step("alone", Alone);
            await hands.Step("wrong", Wrong);
            await hands.Step("another recipe", Another);
            foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.What == Good.Brew)) Bags.Now.Remove(thing);
            await hands.Step("two at once", TwoAtOnce);
            await hands.Step("stir together", StirTogether);
            await hands.Step("out of the room", Away);
            await hands.Step("dropped", Dropped);
            await hands.Step("kept", Kept);
        }
        catch (Exception e) { File.AppendAllText(Log, e.Message + "\n"); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Light()
    {
        if (NightHands.Here != NightRing.Ritual) House.Now.Bring(NightHands.Inside(NightRing.Ritual));
        await hands.Wait(0.3f);
        if (!Bags.Now.Hand(Me, Good.SoulWick)) throw new NightHands.Trouble("no slot for the Soul wick");
        await hands.Until("the wick in his hand", () => Bags.Now.Held(Me) == Good.SoulWick, 2f);
        await hands.Click(Kettle.Now);
        await hands.Until("the fire", () => State.IsLit && State.Settles <= 0f, 3f);
    }

    static async Task<string> Alone()
    {
        House.Now.Bring(NightHands.Inside(NightRing.Ritual));
        await hands.Wait(0.5f);
        hands.Shoot("before");
        string before = await hands.Says(Pages);
        await Light();
        hands.Shoot("lit");
        float from = NightHands.Clock;
        string reads = await hands.Says(Pages);
        await hands.Wait(3.2f);
        hands.Shoot("page");
        string recipe = string.Join(",", State.Recipe);
        await hands.Cook();
        float took = NightHands.Clock - from;
        hands.Shoot("done");
        string says = await hands.Click(Kettle.Now);
        await hands.Until("the brew in his bag", () => Bags.Now.Has(Me, Good.Brew), 2f);
        hands.Must(!State.IsLit && !State.HasBrew, "the kettle still burns");
        Bags.Now.Remove(Bags.Now.State.Things.First(t => t.What == Good.Brew));
        return $"[{recipe}] in {took:0.0} s; \"{before}\" \"{reads}\" \"{says}\"";
    }

    static MonoBehaviour Pages => UnityEngine.Object.FindAnyObjectByType<WitchPage>();

    // Something the book does not want now.
    static Good NotNow() => Enumerable.Range((int)Good.Salt, 8).Select(i => (Good)i).First(g => (int)g != State.Recipe[State.Step]);

    static async Task Take(Good good)
    {
        await hands.Click(Kettle.Now.ShelfOf(good).GetComponent<Ingredient>());
        await hands.Until($"{good} in his hand", () => Bags.Now.Held(Me) == good, 2f);
    }

    static async Task<string> Wrong()
    {
        await Light();
        await Take((Good)State.Recipe[0]);
        await hands.Click(Kettle.Now);
        await hands.Until("step 1", () => State.Step == 1 && State.Settles <= 0f, 3f);
        await Take(NotNow());
        await hands.Click(Kettle.Now);
        for (int i = 0; i < 6; i++)
        {
            await hands.Wait(0.35f);
            hands.Shoot("bang");
        }
        hands.Must(State.Step == 0 && !State.WasRight && State.IsSooty, $"step {State.Step}, right {State.WasRight}, soot {State.IsSooty}");
        await hands.Until("it swallowed", () => State.Settles <= 0f, 2f);
        await Take(NotNow());
        await hands.Click(Kettle.Now);
        await hands.Until("the second bang", () => State.Settles <= 0f && State.Throws >= 4, 3f);
        hands.Must(State.Step == 0, $"below nothing: step {State.Step}");
        return "one step back, never below nothing";
    }

    static async Task<string> Another()
    {
        string first = string.Join(",", State.Recipe);
        await hands.Cook();
        await hands.Click(Kettle.Now);
        await hands.Until("the brew in his bag", () => Bags.Now.Has(Me, Good.Brew), 2f);
        await Light();
        string second = string.Join(",", State.Recipe);
        hands.Must(first != second, "the same recipe");
        // With the brew of the first friend still in the bag.
        hands.Must(Bags.Now.Has(Me, Good.Brew), "the first brew is gone");
        return $"[{first}] then [{second}]";
    }

    // ---- A second one, who only exists here

    static void Ask(RitualAsk ask, int body) => typeof(Ritual).GetMethod("Judge", Hidden).Invoke(Ritual.Now, new object[] { ask, body });

    static void Stands(int room, Vector3 place)
    {
        var far = (FarBody[])typeof(Crew).GetField("far", Hidden).GetValue(Crew.Now);
        far[Friend].Hear(77, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = room, Body = new BodyState { Place = place } }, Time.unscaledTime);
    }

    static void LetIn()
    {
        var playing = (List<int>)typeof(Crew).GetField("playing", Hidden).GetValue(Crew.Now);
        if (!playing.Contains(Friend)) playing.Add(Friend);
        Transform room = House.Now.Rooms[NightRing.Ritual].transform;
        Stands(NightRing.Ritual, room.InverseTransformPoint(Kettle.Now.transform.position + Kettle.Now.transform.forward * 1.1f));
    }

    static async Task<string> TwoAtOnce()
    {
        LetIn();
        while (State.Recipe[State.Step] == KettleRules.Stir) return "begins with stirring";
        var right = (Good)State.Recipe[0];
        await Take(right);
        if (!Bags.Now.Give(Friend, right)) throw new NightHands.Trouble("the friend has no room");
        int saw = State.Throws;
        Ask(new RitualAsk { What = RitualWish.Throw, Throws = saw }, Me);
        Ask(new RitualAsk { What = RitualWish.Throw, Throws = saw }, Friend);
        await hands.Until("it swallowed", () => State.Settles <= 0f, 3f);
        hands.Must(State.Step == 1 && State.Throws == saw + 1 && !State.IsSooty, $"step {State.Step}, {State.Throws - saw} thrown, soot {State.IsSooty}");
        hands.Must(Bags.Now.Has(Friend, right), "the second lost his");
        // What he saw is old now.
        Ask(new RitualAsk { What = RitualWish.Throw, Throws = saw }, Friend);
        hands.Must(State.Step == 1, "an old question was heard");
        return "the second keeps his";
    }

    static async Task<string> StirTogether()
    {
        foreach (int body in new[] { Me, Friend }) foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.Body == body && Goods.IsIngredient(t.What))) Bags.Now.Remove(thing);
        while (State.Recipe[State.Step] != KettleRules.Stir)
        {
            await Take((Good)State.Recipe[State.Step]);
            int step = State.Step;
            await hands.Click(Kettle.Now);
            await hands.Until("the next step", () => State.Step == step + 1 && State.Settles <= 0f, 3f);
        }
        int at = State.Step;
        float from = Time.time;
        Ask(new RitualAsk { What = RitualWish.Stir }, Me);
        Ask(new RitualAsk { What = RitualWish.Stir }, Friend);
        await hands.Wait(1.5f);
        hands.Shoot("stirs");
        hands.Must(Ritual.Now.Stirrers == 2, $"{Ritual.Now.Stirrers} stir");
        // The friend is taken away in the middle of it.
        Stands(NightRing.Hall, Vector3.zero);
        await hands.Wait(0.3f);
        hands.Must(Ritual.Now.Stirrers == 1, "whoever is gone still stirs");
        await hands.Until("stirred", () => State.HasBrew || State.Step > at, 10f);
        return $"{Time.time - from:0.0} s, of which 1.5 with two";
    }

    static async Task<string> Away()
    {
        await Take(Good.Salt);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Until("the salt is gone", () => !Bags.Now.Has(Me, Good.Salt), 2f);
        House.Now.Bring(NightHands.Inside(NightRing.Ritual));
        await hands.Wait(0.5f);
        return "it does not come along";
    }

    static async Task<string> Dropped()
    {
        await Take(Good.ToadSweat);
        Bags.Now.DropAll(Me);
        await hands.Wait(0.3f);
        int left = Bags.Now.State.Things.Count(t => Goods.IsIngredient(t.What));
        hands.Must(left == 0, $"{left} still lie around");
        return "caught: nothing lies around";
    }

    static async Task<string> Kept()
    {
        if (!State.IsLit) await Light();
        string words = Ritual.Now.Keep(), recipe = string.Join(",", State.Recipe);
        int step = State.Step;
        Ritual.Now.GiveBack(words);
        await hands.Wait(0.5f);
        hands.Must(State.IsLit && State.Step == step && string.Join(",", State.Recipe) == recipe, "it came back different");
        await hands.Cook();
        // From before this version: only that there was a brew.
        Ritual.Now.GiveBack("{\"Thrown\":2,\"Stirred\":0.5,\"HasBrew\":false}");
        await hands.Wait(0.5f);
        hands.Must(!State.IsLit && !State.HasBrew, "an old evening lights it");
        return $"[{recipe}] at step {step}, and an old evening begins cold";
    }
}
