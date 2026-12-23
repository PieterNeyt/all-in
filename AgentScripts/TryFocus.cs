using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Holds the focus key in every room of the castle: a picture, the frames before and during, and the hint.
public static class TryFocus
{
    const BindingFlags Any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static async Task Wait(float s) { for (float t = Time.realtimeSinceStartup + s; Time.realtimeSinceStartup < t;) await Task.Yield(); }
    static async Task<float> Fps(float s) { float b = Time.realtimeSinceStartup; int f = Time.frameCount; await Wait(s); return (Time.frameCount - f) / (Time.realtimeSinceStartup - b); }

    public static async Task<string> Rooms()
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 12f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        CastleRules.HourLength = 100000f;
        var focus = Object.FindAnyObjectByType<Focus>();
        for (int i = 0; i < castle.Rooms.Length; i++)
        {
            if (castle.Rooms[i] == null) continue;
            typeof(Moving).GetMethod("GoTo", Any).Invoke(castle, new object[] { i });
            await Wait(1.5f);
            float before = await Fps(1f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.Z));
            await Wait(0.6f);
            float during = await Fps(1f);
            await Wait(1.8f);
            var lit = (System.Collections.ICollection)typeof(Focus).GetField("lit", Any).GetValue(focus);
            log.AppendLine($"{i,2} {castle.Rooms[i].Name,-20} {before:0} fps, focus {during:0}, held {Keys.Held(Do.Focus)}, lit {lit.Count}, hint '{typeof(Focus).GetField("words", Any).GetValue(focus)}'");
            ScreenCapture.CaptureScreenshot($"Temp/Shots/focus_{i:00}.png");
            await Wait(0.3f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        }
        return log.ToString();
    }
}
