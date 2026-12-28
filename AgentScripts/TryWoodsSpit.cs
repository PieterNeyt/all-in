using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Only the film in which the Glutton spits everybody out, in the scene Night: you alone with the heart, and three who live with one who was too late. A picture every second: Temp/Shots/spit_*.png and spit.txt
// bash AgentScripts/trial.sh Night TryWoodsSpit TryWoodsSpit.Run "[]" 180
public static class TryWoodsSpit
{
    const string Log = "Temp/Shots/spit.txt";
    static NightHands hands;
    static WoodsState State => Woods.Now.State;

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        hands = new NightHands("Temp/Shots/spit_", 160f, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            Hunter.Now.enabled = false;
            (NightHands.State.Phase, NightHands.State.Left) = (NightPhase.Out, Night.Length);
            int me = 1 << NightHands.Me;
            await hands.Step("alone", () => Film("alone", me, 0));
            await hands.Step("three and one too late", () => Film("three", 0b1111, NightHands.Me == 3 ? 0b0100 : 0b1000));
        }
        catch (Exception e) { File.AppendAllText(Log, e.Message + "\n"); }
        finally
        {
            Woods.Now.enabled = true;
            hands.LetGo();
        }
        return "\n" + File.ReadAllText(Log);
    }

    // The rules stand still meanwhile: they would send away whoever does not play.
    static async Task<string> Film(string name, int inside, int lost)
    {
        var plan = new WoodsSpitPlan(inside, lost);
        GluttonFeed.Now.Fill();
        GluttonFeed.Now.ShutForGood();
        House.Now.Bring(Woods.Before(WoodsRules.PlaceOf(inside, NightHands.Me), WoodsRules.Count(inside)));
        await hands.Wait(0.5f);
        Woods.Now.enabled = false;
        (State.IsOn, State.Stage, State.Since, State.In, State.Lost, State.Heart) = (true, WoodsStage.Spit, 0f, inside, lost, NightHands.Me);
        Woods.Now.Spit.Begin(inside, lost, NightHands.Me);
        float next = 0.9f;
        for (; State.Since < plan.Lasts; State.Since += Time.deltaTime)
        {
            if (State.Since >= next)
            {
                hands.Shoot($"{name}_{next:00.0}");
                next += 1f;
            }
            await Task.Yield();
        }
        hands.Must((NightHands.Mine.Eye.position - Crew.Now.View.transform.position).magnitude < 0.05f, "the view does not end in the own eyes");
        if (lost != 0) hands.Must(UnityEngine.Object.FindObjectsByType<BodyLook>().Any(b => b.Lying.GetComponentsInChildren<MeshRenderer>().Any(r => r.enabled && !r.forceRenderingOff && r.sharedMaterial.shader.name == "All In/Woods bark")), "there is no bark on the dead");
        (State.IsOn, State.Stage, State.In, State.Lost, State.Heart) = (false, WoodsStage.Over, 0, 0, -1);
        await hands.Wait(0.5f);
        hands.Must(NightHands.Mine.HasControl, "no control after the film");
        hands.Shoot($"{name}_after");
        return $"{plan.Lasts:0.0} s, at {NightHands.At.At:0.0}";
    }
}
