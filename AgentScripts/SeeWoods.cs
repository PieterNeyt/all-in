using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Hell in the woods, by picture and by running through it. What: "look" for every place from the height of the eyes, "run" for the whole way back on his own feet, "slow" for somebody who stands still and is caught. Temp/Shots/hell.txt and hell_*.png
// bash AgentScripts/trial.sh Night SeeWoods SeeWoods.Run '["look"]' 420
public static class SeeWoods
{
    const string Log = "Temp/Shots/hell.txt";
    static NightHands hands;
    static Woods W => Woods.Now;
    static WoodsState State => W.State;
    static Vector3 At => W.Place.InverseTransformPoint(NightHands.Mine.transform.position);
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static async Task<string> Run(string what)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        hands = new NightHands("Temp/Shots/hell_", 400f, Tell);
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            await Enter();
            foreach (string part in what.Split(' '))
                switch (part)
                {
                    case "look": await hands.Step("the way to the man", Look); await hands.Step("he tears loose", Loose); await hands.Step("the way back, looked at", Back); break;
                    case "to": await hands.Step("the way to the man", Look); break;
                    case "loose": await hands.Step("he tears loose", Loose); break;
                    case "back": await hands.Step("the way back, looked at", Back); break;
                    case "trees": await hands.Step("the trees", Trees); break;
                    case "steps": await hands.Step("what the ground sounds like", Steps); break;
                    case "run": await hands.Step("the way back, on his feet", Runs); break;
                    case "slow": await hands.Step("too slow", Slow); break;
                }
        }
        catch (Exception e) { Tell(e.ToString()); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

    static async Task Shoot(string name)
    {
        hands.Shoot(name);
        Tell($"      {name}: {UnityEditor.UnityStats.triangles / 1000} thousand triangles, {UnityEditor.UnityStats.drawCalls} draws, {Time.smoothDeltaTime * 1000f:0.0} ms, since {State.Since:0.0}");
        await hands.Frame();
        await hands.Frame();
    }

    static async Task Enter()
    {
        (NightHands.State.Phase, NightHands.State.Left) = (NightPhase.Out, Night.Length);
        House.Now.Bring(NightHands.Inside(NightRing.Glutton));
        GluttonFeed.Now.Fill();
        await hands.Wait(GluttonMouth.Gapes + 0.5f);
        await hands.WalkTo(new RoomSpot(NightRing.Glutton, V(0f, -1f, 2.6f)), 0.2f);
        await hands.Until("he shuts", () => Woods.IsOn, 4f);
        State.Since = 1000f;
        await hands.Until("the silence", () => State.Stage == WoodsStage.Silence, 3f);
        await hands.Wait(4f);
    }

    static void Go(WoodsStage stage, float since = 0f) => (State.Stage, State.Since, State.Idle, State.Caught, State.Safe, State.Lost) = (stage, since, 0f, 0, 0, 0);

    static void Stand(Vector3 at, Vector3 look)
    {
        NightHands.Mine.Place(W.Place.TransformPoint(at) + Vector3.up * 0.05f, 0f, 0f);
        NightHands.LookAt(W.Place.TransformPoint(look));
    }

    static async Task See(string name, Vector3 at, Vector3 look, float wait = 0.6f)
    {
        Stand(at, look);
        await hands.Wait(wait);
        await Shoot(name);
    }

    static async Task<string> Look()
    {
        Go(WoodsStage.Holes, 1f);
        await See("before the holes", V(0f, 0f, 57f), V(0f, 2.5f, 67f), 2f);
        Go(WoodsStage.Rim, 0f);
        await See("out of the holes", V(0f, 0f, 68.5f), V(-4f, 2.5f, 80f), 5.5f);
        await See("first demon", V(0.6f, 0f, 77.5f), V(-4.6f, 2.4f, 78.5f), 1.2f);
        await See("the path", V(1f, 0f, 78f), V(-18f, 5f, 91f));
        await See("the clearing", V(-1f, 0f, 90f), V(-20f, 5f, 91f), 2f);
        Go(WoodsStage.Rim, 14.5f);
        await See("the giant from the edge", V(-18.5f, 0f, 84f), V(-120f, 26f, 12f), 2.6f);
        await See("the cliff from the edge", V(-10f, 0f, 101f), V(-46f, 11f, 126f));
        await See("the cliff again", V(-10f, 0f, 101f), V(-46f, 11f, 126f), 0.5f);
        await See("down over the edge", V(-18f, 0f, 96.5f), V(-40f, -9f, 100f));
        await See("the gate", V(-9f, 0f, 91f), V(-20f, 5.2f, 91f), 1f);
        await See("the gate from close by", V(-14f, 0f, 92.4f), V(-18f, 4.8f, 90.4f), 1f);
        await See("the sky", V(-4f, 0f, 91f), V(-22f, 22f, 86f));
        await See("the hand", V(-5f, 0f, 90f), V(-40f, 10f, 80f), 3.5f);
        await See("the second demon", V(3.5f, 0f, 90.5f), V(6.9f, 2.4f, 87.5f), 1.3f);
        await See("the way on", V(5f, 0f, 96f), V(3f, 2.5f, 110f), 1.5f);
        await See("the way on, to the left", V(4f, 0f, 104f), V(-30f, 6f, 104f), 1f);
        Go(WoodsStage.Tree);
        await See("the man in the tree", V(4.6f, 0f, 113.5f), WoodsMap.Trunk + V(0f, 2.4f, 0f), 2f);
        await See("behind him the way back", V(4.6f, 0f, 115f), V(-10f, 4f, 95f), 1f);
        return "";
    }

    static async Task<string> Steps()
    {
        Go(WoodsStage.Chase, 6f);
        await hands.Wait(0.5f);
        foreach ((string name, Vector3 at, Floor floor) in new[]
        {
            ("the first path", V(0f, 0f, 6f), Floor.Ash), ("a pool in a ring", V(-0.55f, 0f, 12.7f), Floor.Flesh), ("the path behind the wall", V(0f, 0f, 84f), Floor.Ash), ("before the gate", V(-17f, 0f, 91f), Floor.Flesh),
            ("his feet", WoodsMap.Trunk + WoodsMap.Face * 4f, Floor.Flesh), ("the tongue", WoodsChase.TongueEnd + V(1f, 0f, 0f), Floor.Flesh), ("the first island", WoodsChase.Slabs[0].At, Floor.Bone), ("the last island", WoodsChase.Slabs[WoodsChase.Slabs.Length - 1].At, Floor.Bone),
        })
        {
            Vector3 world = Woods.Now.Place.TransformPoint(at);
            Floor is_ = Mixer.Here.FloorAt(world);
            hands.Must(is_ == floor, $"{name} sounds like {is_}");
            foreach (Tread tread in new[] { Tread.Step, Tread.Run, Tread.Creep }) Mixer.Here.Step(world, 0.5f, tread);
            await hands.Wait(0.1f);
        }
        hands.Must(Mixer.Here.FloorAt(House.Now.World(new RoomSpot(Night.Now.Bedroom, Vector3.zero, 0f))) < Floor.Ash, "the castle sounds like hell");
        return "8 places right, 24 steps played";
    }

    static async Task<string> Trees()
    {
        await See("at the beginning", V(0f, 0f, 6f), V(0f, 3f, 16f), 1f);
        Go(WoodsStage.Rings);
        await See("on the path", V(0f, 0f, 20f), V(0f, 3f, 30f), 1f);
        Go(WoodsStage.Rim, 5f);
        await See("a tree", V(3.5f, 0f, 104.5f), V(-0.2f, 2.5f, 105.2f), 1.5f);
        return "";
    }

    static async Task<string> Loose()
    {
        Go(WoodsStage.Hush);
        Stand(V(4.4f, 0f, 116.6f), WoodsMap.Trunk + V(0f, 1.7f, 0f));
        foreach (float since in new[] { 1.75f, 3.5f })
        {
            await hands.Until("the next", () => State.Stage == WoodsStage.Hush && State.Since >= since, 5f);
            await Shoot($"hush {since:0.0}");
        }
        await hands.Until("the chase", () => State.Stage == WoodsStage.Chase, 5f);
        foreach (float since in new[] { 1.86f, 3.65f, 4.4f, 4.9f, 5.35f, 5.7f, 6.1f, 6.7f, 7.4f, 8.2f })
        {
            if (since > 5.4f) Stand(V(3.6f, 0f, 109f), WoodsMap.Trunk + V(-1f, 1.5f, -6f));
            await hands.Until("the next", () => State.Since >= since, 5f);
            await Shoot($"loose {since:0.0}");
        }
        return "";
    }

    // Always a little before him.
    static async Task From(string name, float since, Vector3 at, Vector3 look, float wait = 0.8f)
    {
        Go(WoodsStage.Chase, since - wait);
        await See(name, at, look, wait);
    }

    static Vector3 Him(float since) => WoodsChase.At(WoodsChase.ManAt(since), out _) + Vector3.up * 1.4f;

    static async Task<string> Back()
    {
        await From("he comes", 10.5f, WoodsChase.At(WoodsChase.ManAt(10.5f) + 6f, out _), Him(10.5f), 1.2f);
        await From("he is near", 12f, WoodsChase.At(WoodsChase.ManAt(12f) + 3f, out _), Him(12f));
        await From("something falls, the ring", 14.2f, V(0f, 0f, 91.5f), WoodsChase.Strikes[1].at + V(0f, 2f, 0f));
        await From("something falls, down", 14.6f, V(0f, 0f, 91.5f), WoodsChase.Strikes[1].at + V(0f, 2f, 0f), 0.5f);
        await From("the open gate", 11f, V(-8f, 0f, 91f), V(-22f, 4f, 91f), 1.5f);
        await From("in the mouth", 13f, V(-16.5f, 0f, 91f), V(-32f, 1.5f, 88f), 1f);
        await From("on the tongue", 15f, V(-24.5f, 0.1f, 90.4f), V(-33f, 1f, 80f), 1f);
        await From("on the first island, back", 24f, WoodsChase.Slabs[0].At + V(-0.5f, 0.1f, 0f), V(-20f, 4f, 91f), 1f);
        await From("the way before me", 27f, WoodsChase.Slabs[3].At + V(0f, 0.1f, 0f), V(-34f, 0.5f, 60f), 1f);
        await From("the giant comes", 21f, WoodsChase.Slabs[4].At + V(0f, 0.1f, 0f), WoodsMap.Giant + V(30f, 70f, 0f), 2f);
        await From("him on the islands", 31f, WoodsChase.At(WoodsChase.ManAt(31f) + 7f, out _) + V(0f, 0.5f, 0f), Him(31f), 1f);
        await From("the giant melts", 36f, WoodsChase.Slabs[9].At + V(0f, 0.1f, 0f), WoodsMap.Giant + V(30f, 60f, 0f), 2.5f);
        await From("the last jumps", 38f, WoodsChase.Slabs[9].At + V(0f, 0.1f, -1f), WoodsMap.WayOut + V(0f, 3f, 0f), 1f);
        await From("the mouth", 42f, WoodsChase.Slabs[12].At + V(0f, 0.1f, 4.5f), WoodsMap.WayOut + V(0f, 2.5f, 0f), 1f);
        await From("back from the mouth", 45f, WoodsChase.Slabs[12].At + V(0f, 0.1f, 1f), V(-34f, 3f, 60f), 1f);
        return "";
    }

    // Runs with his own legs and jumps where the ground ends. False when it takes too long.
    static async Task<bool> To(Vector3 place, float near)
    {
        float until = NightHands.Clock + 9f;
        NightHands.Mine.HasControl = false;
        try
        {
            while (NightHands.Clock < until && State.Stage == WoodsStage.Chase && !Woods.IsThrough(NightHands.Me))
            {
                Vector3 off = place - At;
                off.y = 0f;
                if (off.magnitude <= near) return true;
                NightHands.LookAt(NightHands.Mine.Eye.position + off.normalized * 5f + Vector3.down * 0.6f);
                Vector3 foot = NightHands.Mine.transform.position + off.normalized * 0.35f + Vector3.up * 0.3f;
                if (At.x < WoodsMap.RimX && !Physics.Raycast(foot, Vector3.down, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) NightHands.Mine.Jump();
                NightHands.Mine.Move(Vector2.up, true, false, Time.deltaTime);
                await hands.Frame();
            }
            return Woods.IsThrough(NightHands.Me) || State.Stage != WoodsStage.Chase;
        }
        finally { NightHands.Mine.HasControl = true; }
    }

    static async Task Heart()
    {
        Go(WoodsStage.Tree);
        Stand(WoodsMap.Root(0) + WoodsMap.Face * 1.1f - Vector3.up * WoodsMap.Root(0).y, WoodsMap.Heart);
        await hands.Wait(0.5f);
        W.Pull(0);
        await hands.Until("bare", () => State.Pulled >= 1f, WoodsTimes.Pull * 2f);
        await hands.Wait(0.3f);
        W.TakeHeart();
        await hands.Until("the heart", () => State.Heart == NightHands.Me && State.Stage == WoodsStage.Hush, 3f);
        await hands.Until("the chase", () => State.Stage == WoodsStage.Chase, WoodsTimes.Hush + 2f);
    }

    static async Task<string> Runs()
    {
        await Heart();
        float lead = 1000f;
        int burned = 0;
        Action<Vector3> count = at => burned++;
        WoodsHellWay.Burned += count;
        await hands.Until("he waits a moment", () => State.Since > 4f, 6f);
        Vector3[] first = { WoodsMap.Path[4], WoodsMap.Path[3], V(0f, 0f, 92f), WoodsMap.Gate + V(3f, 0f, 0f), WoodsMap.Gate, WoodsChase.TongueEnd };
        foreach (Vector3 place in first.Concat(WoodsChase.Slabs.Select(s => s.At)).Append(WoodsMap.WayOut))
        {
            bool isThere = await To(place, 0.7f);
            float ahead = WoodsChase.Progress(At) - WoodsChase.ManAt(State.Since);
            Tell($"      at {State.Since:0.0} s {(isThere ? "at" : "NOT AT")} {place:0}: {At:0.0}, {ahead:0.0} m before him");
            if (ahead < lead) lead = ahead;
            if (State.Stage != WoodsStage.Chase || Woods.IsThrough(NightHands.Me)) break;
        }
        await Shoot("run, the end");
        WoodsHellWay.Burned -= count;
        await hands.Until("the end", () => State.Stage > WoodsStage.Chase, 5f);
        string ran = $"safe {State.Safe}, lost {State.Lost}, least {lead:0.0} m before him, {burned} times in the lava";
        await Out();
        hands.Must(State.Lost == 0 && !Night.Now.IsDead(NightHands.Me), "he did not get out: " + ran);
        hands.Must(NightHands.Mines.Any(t => t.What == Good.WoodHeart), "the heart is gone");
        return ran;
    }

    static async Task Out()
    {
        await hands.Until("out", () => !Woods.IsOn, 25f);
        await hands.Wait(1f);
        await Shoot("out");
    }

    // Stands and looks at him until he has him.
    static async Task<string> Slow()
    {
        await Heart();
        Stand(V(3.2f, 0f, 107f), WoodsMap.Trunk);
        await hands.Until("he comes near", () => WoodsChase.ManAt(State.Since) > WoodsChase.Progress(At) - 2.2f || State.Caught != 0, 20f);
        await Shoot("he is there");
        await hands.Until("caught", () => State.Caught != 0, 5f);
        float at = State.Since;
        await Shoot("he has me");
        await hands.Wait(1f);
        await Shoot("and then");
        await hands.Until("the end", () => State.Stage > WoodsStage.Chase, 6f);
        int lost = State.Lost;
        await hands.Until("out", () => !Woods.IsOn, 25f);
        await hands.Wait(1f);
        await Shoot("dead");
        // Alone he is the last one, so the night is over with him.
        hands.Must(lost != 0 && (Night.Now.IsDead(NightHands.Me) || Night.Now.State.Phase != NightPhase.Out), $"lost {lost}, dead {Night.Now.IsDead(NightHands.Me)}, {Night.Now.State.Phase}");
        var heart = Bags.Now.State.Things.FirstOrDefault(t => t.What == Good.WoodHeart);
        return $"caught after {at:0.0} s; the heart lies {(heart == null ? "NOWHERE" : $"in {NightHands.Name(heart.At.Room)} at {heart.At.At:0.0}, carried {heart.IsCarried}")}, night {Night.Now.State.Phase}";
    }
}
