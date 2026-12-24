using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// In the castle, in play: a picture of the plan as it comes by itself, of a door that is shut, of the plan an hour later, and of midnight.
public static class TryGuide
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    static async Task Wait(float seconds) { for (float t = Time.time + seconds; Time.time < t;) await Task.Yield(); }

    static async Task Picture(string name)
    {
        ScreenCapture.CaptureScreenshot($"Temp/Shots/guide_{name}.png");
        await Wait(0.4f);
    }

    static async Task Press(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        await Wait(0.15f);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        await Wait(0.8f);
    }

    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 15f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        CastleRules.HourLength = 100000f;
        object paper = typeof(Guide).GetField("paper", Any).GetValue(Object.FindAnyObjectByType<Guide>());
        string Words() => ((Text)typeof(GuidePaper).GetField("words", Any).GetValue(paper)).text;

        await Wait(6.5f);
        await Picture("1_paper");
        log.AppendLine($"at the start: {Words()}");
        await Wait(7f);
        typeof(Moving).GetMethod("GoTo", Any).Invoke(castle, new object[] { Ring.Hall });
        Transform at = castle.PortOf(Ring.Hall, (int)Ring.HallDoor.Right);
        for (int i = 0; i < 2; i++) NetStage.Now.Bodies[i].Place(at.TransformPoint(0.55f - i * 1.1f, 0.05f, -2.1f), at.eulerAngles.y, -12f);
        await Wait(1f);
        await Picture("2_shut");
        castle.SetClock(Ring.Evening + 1);
        CastleRules.HourLength = 5f;
        for (float t = Time.time + 8f; castle.State.Hour == Ring.Evening && Time.time < t;) await Task.Yield();
        CastleRules.HourLength = 100000f;
        await Wait(1f);
        await Picture("3_moved");
        await Wait(5f);
        await Press(Key.N);
        await Picture("4_plan");
        castle.SetClock(Ring.Midnight);
        await Wait(6f);
        await Picture("5_midnight");
        log.AppendLine($"midnight: {Words()}");
        CastleRules.HourLength = 25f;
        return log.ToString();
    }
}
