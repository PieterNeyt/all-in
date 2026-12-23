using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// Goes through the castle on its own: every room once, a picture in each, its game step by step, then doors, then the table until midnight.
public static class TryCastle
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static async Task Wait(float seconds)
    {
        for (float t = Time.time + seconds; Time.time < t;) await Task.Yield();
    }

    static MethodInfo Find(System.Type type, string name)
    {
        for (; type != null; type = type.BaseType) if (type.GetMethod(name, Any | BindingFlags.DeclaredOnly) is MethodInfo found) return found;
        return null;
    }

    // Rooms and doors in one go, three times as fast.
    public static async Task<string> Fast()
    {
        Time.timeScale = 3f;
        try { return await Rooms() + await Doors(8); }
        finally { Time.timeScale = 1f; }
    }

    public static async Task<string> Rooms()
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        for (float t = Time.time + 12f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        log.AppendLine($"begun {castle.State.IsBegun}, needed {castle.State.Needed}");
        CastleRules.HourLength = 100000f;
        for (int i = 0; i < castle.Rooms.Length; i++)
        {
            Room room = castle.Rooms[i];
            if (room == null) continue;
            Find(typeof(Moving), "GoTo").Invoke(castle, new object[] { i });
            await Wait(1.2f);
            float begun = Time.realtimeSinceStartup;
            int frames = Time.frameCount;
            await Wait(1f);
            float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - begun);
            ScreenCapture.CaptureScreenshot($"Temp/Shots/castle_{i:00}.png");
            await Wait(0.3f);
            string games = "";
            foreach (IRoomPuzzle puzzle in room.GetComponentsInChildren<IRoomPuzzle>(true))
            {
                int steps = 0;
                for (; !puzzle.IsDone && steps < 40; steps++)
                {
                    Find(puzzle.GetType(), "Skip").Invoke(puzzle, null);
                    await Wait(0.4f);
                }
                games += $" {puzzle.GetType().Name} done {puzzle.IsDone} after {steps}";
            }
            log.AppendLine($"{i,2} {room.Name,-20} {fps,4:0} fps, fell {NetStage.Now.Bodies.Any(b => b.transform.position.y < room.transform.position.y - 3f)}, candles {CastleRules.Lit(castle.State)},{games}");
        }
        return log.ToString();
    }

    // Through doors by the rules, with both bodies put on the other side.
    public static async Task<string> Doors(int times)
    {
        var log = new StringBuilder();
        var castle = Object.FindAnyObjectByType<Moving>();
        var ask = Find(typeof(Moving), "Judge");
        for (float t = Time.time + 14f; !castle.State.IsBegun && Time.time < t;) await Task.Yield();
        Find(typeof(Moving), "GoTo").Invoke(castle, new object[] { 1 });
        await Wait(1f);
        for (int n = 0; n < times; n++)
        {
            int room = castle.State.Room, port = room == Ring.Hall ? Random.Range(0, 4) : new[] { 1, 1, 2, 0 }[n % 4];
            ask.Invoke(castle, new object[] { new MovingAsk { Room = room, Port = port, IsOpen = true }, 0 });
            await Wait(2.2f);
            bool isOpen = castle.State.Port >= 0;
            string nook = castle.State.Nook.ToString();
            if (isOpen && castle.State.Behind != Ring.Stone)
            {
                Transform at = castle.PortOf(room, port);
                for (int i = 0; i < 2; i++) NetStage.Now.Bodies[i].Place(at.TransformPoint(i * 0.9f - 0.45f, 0.05f, 3.2f), at.eulerAngles.y, 0f);
            }
            for (float t = Time.time + 9f; castle.State.Port >= 0 && Time.time < t;) await Task.Yield();
            log.AppendLine($"{room,2} door {port}: open {isOpen}, {nook}, now in {castle.State.Room}, shut {castle.State.Port < 0}");
        }
        return log.ToString();
    }

    public static async Task<string> Midnight()
    {
        var castle = Object.FindAnyObjectByType<Moving>();
        CastleRules.HourLength = 150f;
        Find(typeof(Moving), "GoTo").Invoke(castle, new object[] { Ring.Dining });
        castle.SetClock(24);
        for (float t = Time.time + 60f; castle != null && !castle.State.IsOver && Time.time < t;) await Task.Yield();
        return $"over {castle.State.IsOver}, late {castle.State.WereLate}";
    }
}
