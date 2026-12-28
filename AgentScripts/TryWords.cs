using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Where the words on the screen stand: at a piece of loot, while somebody speaks, with full hands, and upside down on a hook. Pictures only.
public static class TryWords
{
    const string Log = "Temp/Shots/game_words.txt";

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        var hands = new NightHands("Temp/Shots/game_words_", seconds, Tell);
        try
        {
            await hands.Step("words", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
                Hunter.Now.enabled = false;
                await hands.Until("the first words", () => Reading.IsSpeech, 8f);
                hands.Shoot("speech");
                NightHands.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
                await hands.Wait(1.5f);
                hands.Shoot("night number");
                House.Now.Bring(NightHands.Inside(NightRing.RoomOf(NightRing.Own(NightHands.State.Order[0]))));
                await hands.Wait(6f);
                foreach (BagThing thing in Bags.Now.State.Things.Where(t => t.At.Room == NightHands.Here && t.What != Good.PocketWatch && !NightHands.IsShutIn(t)).Take(1).ToArray())
                {
                    NightHands.Mine.Place(House.Now.World(NightHands.FreeAt(NightHands.Here, thing.At.At)), 0f, 0f);
                    NightHands.LookAt(House.Now.World(thing.At));
                    await hands.Wait(0.6f);
                    Tell($"\"{NightHands.Mine.Line}\"");
                    hands.Shoot("loot");
                    await hands.Frame();
                }
                // Somebody else who plays, or the night is over as soon as he hangs.
                ((List<int>)typeof(Crew).GetField("playing", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Crew.Now)).Add((NightHands.Me + 1) % Crew.Most);
                Night.Now.Tie(NightHands.Me);
                await hands.Wait(5f);
                hands.Must(Night.Now.IsTied(NightHands.Me), "he does not hang");
                hands.Shoot("hangs");
                await hands.Frame();
                return "";
            });
        }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }
}
