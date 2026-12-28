using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

// What he sees with everything large in his arms, straight ahead and a little down, and with the bomb. trial.sh Night SeeCarry SeeCarry.Run "[1]" 120. Pictures Temp/Shots/carry_*.png
public static class SeeCarry
{
    static readonly Good[] Large = { Good.Skeleton, Good.GoldChair, Good.GoldClock, Good.Bust, Good.Brain, Good.Leg, Good.GeraldHeart, Good.Behind, Good.BombPart };

    public static async Task<string> Run(int _)
    {
        foreach (string old in Directory.GetFiles("Temp/Shots", "carry_*.png")) File.Delete(old);
        var hands = new NightHands("Temp/Shots/carry_", 110f, Debug.Log);
        await hands.Until("play", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
        Hunter.Now.enabled = false;
        int me = NightHands.Me;
        RoomSpot at = NightHands.Inside(NightHands.Home);
        foreach (Good what in Large)
        {
            House.Now.Bring(at);
            if (!Bags.Now.Hand(me, what)) return $"no hand for {what}";
            foreach (float up in new[] { 0f, -25f })
            {
                NightHands.Mine.Place(NightHands.Mine.transform.position, NightHands.Mine.transform.eulerAngles.y, up);
                await hands.Wait(0.8f);
                hands.Shoot($"{what} {-up}");
                await hands.Wait(0.2f);
            }
            Bags.Now.State.Things.RemoveAll(t => t.Body == me);
            await hands.Wait(0.3f);
        }
        for (int kind = 0; kind < LuggageKinds.All.Length; kind++)
        {
            House.Now.Bring(at);
            Bags.Now.Lay(Good.Proof, at, kind);
            Bags.Now.PickUp(me, Bags.Now.State.Things[Bags.Now.State.Things.Count - 1]);
            foreach (float up in new[] { 0f, -25f })
            {
                NightHands.Mine.Place(NightHands.Mine.transform.position, NightHands.Mine.transform.eulerAngles.y, up);
                await hands.Wait(0.8f);
                hands.Shoot($"{LuggageKinds.All[kind].Name} {-up}");
                await hands.Wait(0.2f);
            }
            Bags.Now.State.Things.RemoveAll(t => t.Body == me);
            await hands.Wait(0.3f);
        }
        BombRun.Now.Begin(new RoomSpot(at.Room, at.At + Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * 1.2f, at.Turn));
        BombRun.Now.Use(NightHands.Mine);
        for (int i = 0; i < 2; i++)
        {
            NightHands.Mine.Place(NightHands.Mine.transform.position, NightHands.Mine.transform.eulerAngles.y, i * -25f);
            await hands.Wait(1f);
            hands.Shoot($"bomb {i * 25}");
            await hands.Wait(0.2f);
        }
        return $"bomb {BombRun.Now.State.Where}";
    }
}
