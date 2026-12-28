using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// A right and a wrong throw, moment by moment. Temp/Shots/bang_*.png
public static class SeeBang
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    public static async Task<string> Run()
    {
        string said = "";
        var hands = new NightHands("Temp/Shots/bang_", 90f, _ => { });
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            House.Now.Bring(NightHands.Inside(NightRing.Ritual));
            await hands.Wait(1f);
            Bags.Now.Give(NightHands.Me, Good.SoulWick);
            await hands.Until("the wick", () => Bags.Now.Held(NightHands.Me) == Good.SoulWick, 2f);
            await hands.Click(Kettle.Now);
            await hands.Until("the fire", () => Ritual.Now.State.IsLit && Ritual.Now.State.Settles <= 0f, 3f);
            Transform eye = Crew.Now.View.transform;
            foreach (bool isRight in new[] { true, false })
            {
                int wants = Ritual.Now.State.Recipe[Ritual.Now.State.Step];
                Good good = isRight ? (Good)wants : (Good)Enumerable.Range((int)Good.Salt, 8).First(g => g != wants);
                Bags.Now.Give(NightHands.Me, good);
                await hands.Until("it", () => Bags.Now.Held(NightHands.Me) == good, 2f);
                await hands.Click(Kettle.Now);
                for (int i = 0; i < 9; i++)
                {
                    float thrown = (float)typeof(Kettle).GetField("thrown", Hidden).GetValue(Kettle.Now);
                    said += $"\n{(isRight ? "right" : "wrong")} {i}: thrown {thrown:0.00} was right {Ritual.Now.State.WasRight} cloud {((float[])typeof(Kettle).GetField("cloudStrengths", Hidden).GetValue(Kettle.Now)).Max():0.00}";
                    hands.Shoot($"{(isRight ? "right" : "wrong")} {i}");
                    await hands.Wait(0.22f);
                }
                await hands.Wait(1.5f);
            }
        }
        catch (Exception e) { said += e; }
        finally { hands.LetGo(); }
        return said;
    }
}
