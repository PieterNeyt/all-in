using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The woods in the scene Night, alone: into the mouth, every stage with a picture, the heart, and back before the Glutton. Temp/Shots/woods.txt and woods_*.png
// bash AgentScripts/trial.sh Night TryWoods TryWoods.Run "[]" 420
public static class TryWoods
{
    const string Log = "Temp/Shots/woods.txt";
    static NightHands hands;
    static Woods W => Woods.Now;
    static WoodsState State => W.State;
    static Vector3 At => W.Place.InverseTransformPoint(NightHands.Mine.transform.position);

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        hands = new NightHands("Temp/Shots/woods_", 400f, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            await hands.Step("into his mouth", Enter);
            await hands.Step("the throat", Throat);
            await hands.Step("the path", Path);
            await hands.Step("the man in the tree", Tree);
            await hands.Step("the chase", Chase);
            await hands.Step("out", Out);
        }
        catch (Exception e) { File.AppendAllText(Log, e.Message + "\n"); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    // A picture, and what is drawn in it: everything in the view and in the shadows together.
    static void Shoot(string name)
    {
        hands.Shoot(name);
        File.AppendAllText(Log, $"      {name}: {UnityEditor.UnityStats.triangles / 1000} thousand triangles, {UnityEditor.UnityStats.frameTime * 1000f:0.0} ms\n");
    }

    static async Task<string> Enter()
    {
        // His mouth only shuts while a night runs.
        (NightHands.State.Phase, NightHands.State.Left) = (NightPhase.Out, Night.Length);
        House.Now.Bring(NightHands.Inside(NightRing.Glutton));
        GluttonFeed.Now.Fill();
        await hands.Wait(GluttonMouth.Gapes + 0.5f);
        Shoot("open");
        await hands.WalkTo(new RoomSpot(NightRing.Glutton, new Vector3(0f, -1f, 2.6f)), 0.2f);
        await hands.Until("he shuts", () => Woods.IsOn, 4f);
        return $"left of the night {Night.Now.State.Left:0}";
    }

    static async Task<string> Throat()
    {
        float left = Night.Now.State.Left;
        await hands.Wait(4f);
        Shoot("throat");
        await hands.Until("the end of the throat", () => State.Since >= WoodsTimes.Throat - 1f, WoodsTimes.Throat);
        Shoot("spit, the muscle");
        await hands.Until("the silence", () => State.Stage == WoodsStage.Silence, 3f);
        for (float since = 0.25f; since < WoodsSpew.Shut + 0.5f; since += 0.5f)
        {
            await hands.Until("the next half second", () => State.Since >= since, 2f);
            Shoot($"spit {since:0.00}");
        }
        hands.Must(NightHands.Mine.HasControl && !NightHands.Mine.EyeAt.HasValue && At.z > 3f, $"not on his feet: {At:0.0}");
        Shoot("silence");
        await hands.Wait(0.2f);
        NightHands.LookAt(W.Place.TransformPoint(Vector3.up * 1.5f));
        await hands.Wait(0.2f);
        Shoot("the mouth behind him");
        await hands.Wait(0.2f);
        NightHands.LookAt(W.Place.TransformPoint(new Vector3(0f, 2f, 20f)));
        hands.Must(At.z > WoodsMap.BeforeMouth && Night.Now.State.Left == left, $"he is at {At:0.0}, the night went from {left:0.0} to {Night.Now.State.Left:0.0}");
        return $"at {At:0.0}";
    }

    static void Put(Vector3 place) => NightHands.Mine.Place(W.Place.TransformPoint(place) + Vector3.up * 0.05f, 0f, 0f);

    // On his own feet, as fast as he can.
    static async Task Runs(Vector3 place) => hands.Must(await hands.Straight(W.Place.TransformPoint(place), 0.6f), $"stuck at {At:0.0} on the way to {place:0.0}");

    static async Task<string> Path()
    {
        string ran = "";
        foreach ((WoodsStage stage, float z) in new[] { (WoodsStage.Rings, WoodsMap.HolesFrom - 3f), (WoodsStage.Holes, WoodsMap.HolesTo + 1f), (WoodsStage.Rim, WoodsMap.Trunk.z - 9f) })
        {
            await hands.Until(stage.ToString(), () => State.Stage == stage, WoodsTimes.Silence + 5f);
            await hands.Wait(1f);
            Shoot(stage.ToString());
            if (stage == WoodsStage.Rim) NightHands.LookAt(W.Place.TransformPoint(WoodsMap.Gate + Vector3.up * 5f));
            await hands.Wait(1f);
            Shoot(stage + " again");
            if (stage == WoodsStage.Holes)
            {
                Put(new Vector3(WoodsMap.HoleX(0, 1), 0f, WoodsMap.HolesFrom - 1f));
                hands.Must(await hands.Straight(W.Place.TransformPoint(new Vector3(WoodsMap.HoleX(0, 1), 0f, WoodsMap.HolesTo + 1f)), 0.4f), $"stuck in his hole at {At:0.0}");
                continue;
            }
            if (stage == WoodsStage.Rim)
            {
                Put(new Vector3(WoodsMap.Trunk.x, 0f, z));
                continue;
            }
            float since = NightHands.Clock;
            await Runs(new Vector3(0f, 0f, WoodsMap.Rings[0] + 2f));
            Shoot("past the first ring");
            await Runs(new Vector3(0f, 0f, z));
            ran = $"from his lips to the wall in {NightHands.Clock - since:0.0} s";
        }
        return ran;
    }

    static async Task<string> Tree()
    {
        await hands.Until("the tree", () => State.Stage == WoodsStage.Tree, 5f);
        Put(WoodsMap.Root(0) + WoodsMap.Face * 1.1f - Vector3.up * WoodsMap.Root(0).y);
        NightHands.LookAt(W.Heart.transform.position);
        await hands.Wait(0.5f);
        Shoot("tree");
        W.Pull(0);
        await hands.Until("bare", () => State.Pulled >= 1f, WoodsTimes.Pull * 2f);
        await hands.Wait(0.5f);
        Shoot("bare");
        W.TakeHeart();
        await hands.Until("the heart", () => State.Heart == NightHands.Me && State.Stage == WoodsStage.Hush, 3f);
        return "";
    }

    static async Task<string> Chase()
    {
        await hands.Until("the chase", () => State.Stage == WoodsStage.Chase, WoodsTimes.Hush + 2f);
        NightHands.LookAt(W.Place.TransformPoint(WoodsMap.WayOut + Vector3.up * 3f));
        await hands.Wait(1f);
        Shoot("chase, the way back");
        float left = NightHands.Clock;
        // Running it on his own feet is in SeeWoods.
        for (int i = WoodsMap.Path.Length - 1; i > 2; i--) await Runs(WoodsMap.Path[i]);
        Put(WoodsChase.Slabs[12].At + Vector3.forward * 1.5f);
        NightHands.LookAt(W.Place.TransformPoint(WoodsMap.WayOut + Vector3.up * 3f));
        await hands.Wait(0.1f);
        Shoot("one step before his mouth");
        await hands.Wait(0.2f);
        await hands.Straight(W.Place.TransformPoint(WoodsMap.WayOut + Vector3.forward * (WoodsMap.InMouth - 0.4f)), 0.25f);
        string ran = $"swallowed after {NightHands.Clock - left:0.0} of {WoodsTimes.Chase:0} s, {string.Join(" ", NightHands.Mines.Select(t => t.What))} with him";
        await hands.Until("the end, at once", () => State.Stage > WoodsStage.Chase, 1f);
        hands.Must(State.Lost == 0 && State.Safe == State.In, $"safe {State.Safe}, too late {State.Lost}");
        return ran;
    }

    static async Task<string> Out()
    {
        await hands.Wait(3.5f);
        Shoot("spits");
        await hands.Until("out", () => !Woods.IsOn, 12f);
        await hands.Wait(1f);
        Shoot("out");
        RoomSpot at = NightHands.At;
        hands.Must(at.Room == NightRing.Glutton && at.At.y < 1f && !Night.Now.IsDead(NightHands.Me), $"at {at.At:0.0} in {NightHands.Name(at.Room)}");
        hands.Must(NightHands.Mines.Any(t => t.What == Good.WoodHeart), "the heart is gone");
        hands.Must(GluttonFeed.Now.State.IsOver && !W.Place.gameObject.activeSelf, "he did not shut");
        return $"at {at.At:0.0}";
    }
}
