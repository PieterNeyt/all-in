using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// In the castle, in play: a picture of everything the guide shows. The paper at the start, a door that is shut, a room that is done with its ribbon, the plan an hour later.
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

    // In front of a door, with the eyes on the side of its handle.
    static void StandAt(Moving castle, int room, int port)
    {
        Transform at = castle.PortOf(room, port);
        for (int i = 0; i < 2; i++) NetStage.Now.Bodies[i].Place(at.TransformPoint(0.55f - i * 1.1f, 0.05f, -2.1f), at.eulerAngles.y, -12f);
    }

    public static async Task<string> Run()
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 15f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        CastleRules.HourLength = 100000f;
        MethodInfo go = typeof(Moving).GetMethod("GoTo", Any);
        var rules = (CastleRules)typeof(Moving).GetField("rules", Any).GetValue(castle);
        var guide = Object.FindAnyObjectByType<Guide>();
        string Words(string field) => ((Text)typeof(Guide).GetField(field, Any).GetValue(guide)).text;

        await Wait(4.5f);
        await Picture("1_paper");
        await Press(Key.N);
        go.Invoke(castle, new object[] { Ring.Hall });
        StandAt(castle, Ring.Hall, (int)Ring.HallDoor.Right);
        await Wait(1f);
        await Picture("2_shut");
        log.AppendLine($"shut door: {Words("signWords")}");
        foreach (int room in new[] { 3, 2, 5 })
        {
            go.Invoke(castle, new object[] { room });
            await Wait(6.5f);
            rules.Solve(room);
            await Wait(2f);
            log.AppendLine($"news after room {room}: {Words("newsWords")}");
            if (room == 5) await Picture("3_done");
            await Wait(5f);
        }
        go.Invoke(castle, new object[] { 1 });
        await Wait(0.5f);
        StandAt(castle, 1, CastleRules.Next);
        await Wait(1f);
        await Picture("4_ribbon");
        log.AppendLine($"door of a done room: {Words("signWords")}");
        castle.SetClock(Ring.Evening + 1);
        CastleRules.HourLength = 5f;
        for (float t = Time.time + 8f; castle.State.Hour == Ring.Evening && Time.time < t;) await Task.Yield();
        CastleRules.HourLength = 100000f;
        await Press(Key.N);
        await Picture("5_plan");
        await Press(Key.N);
        await Wait(1f);
        log.AppendLine($"news after the clock: {Words("newsWords")}");
        CastleRules.HourLength = 50f;
        return log.ToString();
    }
}
