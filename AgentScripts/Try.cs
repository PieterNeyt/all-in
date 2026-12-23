using System.Linq; using System.Threading.Tasks; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
// Plays by itself and reports what happened.
public static class Try
{
    static Player P => Object.FindAnyObjectByType<Player>();
    static void Press(params Key[] keys) => InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
    static async Task Wait(float s) { float end = Time.time + s; while (Time.time < end) await Task.Yield(); }
    static string At => $"{P.transform.position:F2} eye {P.Eye.position.y:F2}";
    static void Place(Vector3 at, float turn) { var c = P.GetComponent<CharacterController>(); c.enabled = false; P.transform.SetPositionAndRotation(at, Quaternion.Euler(0, turn, 0)); c.enabled = true; }
    public static async Task<string> Moves()
    {
        string t = "start " + At;
        float top = 0; Press(Key.Space); float end = Time.time + 1.2f; bool isUp = false;
        while (Time.time < end) { top = Mathf.Max(top, P.transform.position.y); if (Time.time > end - 1f && !isUp) { Press(); isUp = true; } await Task.Yield(); }
        t += $"\njump top {top:F2}, back at {At}";
        Press(Key.C); await Wait(0.8f); t += "\ncrouched " + At; Press(); await Wait(0.8f); t += "\nup again " + At;
        Place(new Vector3(1.5f, 0.05f, 11f), P.transform.eulerAngles.y); await Wait(0.3f);
        Press(Key.W, Key.Z); await Wait(1.2f); t += "\nstairs half " + At; await Wait(4.5f); Press(); t += "\nstairs top " + At;
        await Wait(4f);
        t += "\nfriends " + string.Join(" | ", Object.FindObjectsByType<Companion>().Select(c => $"{c.Who} {c.transform.position:F1}"));
        return t;
    }
    public static async Task<string> Speed()
    {
        await Wait(0.5f); int first = Time.frameCount; float from = Time.realtimeSinceStartup; await Wait(3f);
        return $"{(Time.frameCount - first) / (Time.realtimeSinceStartup - from):F0} fps at {Screen.width}x{Screen.height}, {At}";
    }
    public static string Go(float x, float y, float z, float turn) { Place(new Vector3(x, y, z), turn); return At; }
    public static string Lights(string names, bool on) { foreach (var l in Object.FindObjectsByType<Light>()) if (names.Split(',').Contains(l.name)) l.shadows = on ? LightShadows.Soft : LightShadows.None; return names; }
    public static string Midnight(float at) { var m = Object.FindAnyObjectByType<Midnight>(); m.enabled = false; m.Show(at); return "at " + at; }
}
public static class TryWalk
{
    static void Press(params UnityEngine.InputSystem.Key[] keys) => UnityEngine.InputSystem.InputSystem.QueueStateEvent(UnityEngine.InputSystem.Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(keys));
    // Pictures from the side while the friends walk along, then one of your own feet.
    public static async System.Threading.Tasks.Task<string> Film()
    {
        var p = Object.FindAnyObjectByType<Player>();
        var c = p.GetComponent<CharacterController>(); c.enabled = false; p.transform.SetPositionAndRotation(new Vector3(-7, 0.05f, 9), Quaternion.Euler(0, 90, 0)); c.enabled = true;
        await System.Threading.Tasks.Task.Delay(4000);
        Press(UnityEngine.InputSystem.Key.W, UnityEngine.InputSystem.Key.Z);
        await System.Threading.Tasks.Task.Delay(3500); Press();
        c.enabled = false; p.transform.rotation = Quaternion.Euler(0, 270, 0); c.enabled = true;
        for (int i = 0; i < 4; i++) { ScreenCapture.CaptureScreenshot($"Temp/Shots/walk{i}.png"); await System.Threading.Tasks.Task.Delay(300); }
        p.Look(new Vector2(0, -2000)); await System.Threading.Tasks.Task.Delay(500); ScreenCapture.CaptureScreenshot("Temp/Shots/feet.png"); await System.Threading.Tasks.Task.Delay(400);
        return p.Eye.eulerAngles.ToString();
    }
}
