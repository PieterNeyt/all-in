using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The length of a night: six minutes and then nine, twelve strokes at the end of both, the hands of the great clock with the hour, and lamps until the last minute.
// bash AgentScripts/trial.sh Night TryLong TryLong.Run "[120]" 200. Output: Temp/Shots/long.txt and long_*.png
public static class TryLong
{
    const string Log = "Temp/Shots/long.txt";

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        for (float t = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying;)
        {
            if (Time.realtimeSinceStartup > t) throw new TimeoutException("the game does not begin");
            await Task.Yield();
        }
        var hands = new NightHands("Temp/Shots/long_", seconds, Tell);
        try
        {
            Hunter.Now.enabled = false;
            NightState night = NightHands.State;
            hands.Must(night.Number == 1 && Night.Length == 360f && night.Left == 360f, $"the first night is {Night.Length} s");
            Transform clock = House.Now.Rooms[NightRing.Hall].GetComponentsInChildren<Midnight>(true)[0].transform;
            House.Now.Bring(NightHands.FreeAt(NightRing.Hall, new Vector3(0f, 0f, 9f)));
            foreach (float whole in new[] { 360f, 540f })
                await hands.Step($"a night of {whole} s", async () =>
                {
                    night.Phase = NightPhase.Out;
                    (night.Long, night.Left) = (whole, whole);
                    float[] at = Enumerable.Range(1, (int)whole).Where(gone => DialRules.Struck(whole - gone) > DialRules.Struck(whole - gone + 1)).Select(gone => whole - gone).ToArray();
                    hands.Must(at.Length == 16 && at.Count(left => left <= 60f) == 12, $"it strikes with {string.Join(" ", at)} s left");
                    foreach (int hour in new[] { 1, 3, 4 })
                    {
                        night.Left = whole * (5 - hour) / 5f - 0.5f;
                        for (int i = 0; i < 30; i++) { NightHands.LookAt(clock.position); await hands.Frame(); }
                        hands.Must(HourRules.Hour(night.Left) == hour && Mathf.Abs(Night.Now.Danger - hour / 5f) < 0.01f, $"at {hour} hours: {HourRules.Words(HourRules.Minutes(night.Left))}, danger {Night.Now.Danger:0.00}");
                        hands.Shoot($"{whole:0} s at {19 + hour}");
                    }
                    return NightEvents.InShort;
                });
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally { hands.LetGo(); }
        Tell(hands.Wrongs == 0 ? "LONG OK" : $"LONG NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }
}
