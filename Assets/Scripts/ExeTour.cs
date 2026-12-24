#if ALLIN_TOUR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

// Only in the test build of AgentScripts/TourBuild.cs: goes by itself through all scenes, the way the game does it. AgentScripts/exe.sh reads what it says.
public class ExeTour : MonoBehaviour
{
    const float Patience = 120f, HostStaysLonger = 4f;

    // solo, host, guest
    string role, last, folder;
    float stay;
    readonly Queue<string> wrong = new Queue<string>();

    bool IsTwo => role != "solo";

    // -tour role last stay folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        string[] words = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(words, "-tour");
        if (at < 0) return;
        var tour = new GameObject("Tour").AddComponent<ExeTour>();
        DontDestroyOnLoad(tour.gameObject);
        (tour.role, tour.last, tour.stay, tour.folder) = (words[at + 1], words[at + 2], int.Parse(words[at + 3]), words[at + 4]);
        Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
        // Exceptions are in the log already. Not said at once, because this is called from inside the log.
        Application.logMessageReceived += (said, _, type) => { if (type == LogType.Error || type == LogType.Assert) tour.wrong.Enqueue(said.Split('\n')[0]); };
        Settings.Volume.Value = 0;
        // QUALITY=1 bash AgentScripts/exe.sh ...: 0 Low, 1 Medium, 2 High. Without it High.
        string quality = Environment.GetEnvironmentVariable("QUALITY");
        Settings.Quality.Value = string.IsNullOrEmpty(quality) ? Settings.Quality.High : int.Parse(quality);
        tour.StartCoroutine(tour.Run());
    }

    static void Say(string words) => Debug.Log("TOUR " + words);

    void Update()
    {
        while (wrong.Count > 0) Say("wrong " + wrong.Dequeue());
    }

    IEnumerator Run()
    {
        yield return Visit(Session.Menu);
        if (IsTwo) yield return Meet();
        else Call(FindAnyObjectByType<Menu>(), "Go", 0);

        foreach (string scene in Chapters.All.Select(c => c.scene))
        {
            // The menu goes to the film by itself, and the film to the hall.
            if (scene == "Hall") Member(typeof(Intro), "isOver").SetValue(FindAnyObjectByType<Intro>(), true);
            else if (scene != Chapters.All[0].scene && Session.Decides) Session.Go(scene);
            yield return Visit(scene);
            if (PerfTour.IsAsked) yield return PerfTour.Look(scene);
            if (scene == last) break;
        }

        // The guest goes first, otherwise it is sent back to the menu.
        if (role == "host") yield return Until("the guest to leave", () => NetPlayer.Everybody.Count == 1);
        Say("EXE OK");
        yield return null;
        Application.Quit(0);
    }

    // The way of the lobby, without its buttons.
    IEnumerator Meet()
    {
        var menu = FindAnyObjectByType<Menu>();
        Call(menu, "Use", menu.Planks.First(p => p.What == Choice.Friend));
        if (role == "host") Session.Open().Host(false);
        else Session.Open().Join("127.0.0.1");
        yield return Until("the network", () => Session.Now.IsOn && NetPlayer.Mine != null && NetWorld.Now != null);
        Say("on the network");
        yield return Until("the other one", () => NetPlayer.Everybody.Count == 2);
        // The lobby has to hear of the network first.
        yield return new WaitForSecondsRealtime(1f);
        if (role == "guest") NetPlayer.Mine.IsReady = true;
        else
        {
            yield return Until("the guest to be ready", () => NetPlayer.Everybody.TrueForAll(p => p == NetPlayer.Mine || p.IsReady));
            Chapters.Choose(0);
            NetWorld.Now.StartRpc();
        }
    }

    IEnumerator Visit(string scene)
    {
        Say("to " + scene);
        float asked = Time.realtimeSinceStartup;
        StartCoroutine(ShootChange(scene));
        bool hasBodies = Chapters.IndexOf(scene) > 0;
        yield return Until(scene, () => SceneManager.GetActiveScene().name == scene && !Passage.IsShut && (!hasBodies || AreBodiesThere()));
        float begun = Time.realtimeSinceStartup, worst = 0f, dark = begun - asked;
        int frames = Time.frameCount;
        float time = stay + (role == "host" ? HostStaysLonger : 0f);
        bool isShot = false;
        while (Time.realtimeSinceStartup - begun < time)
        {
            yield return null;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (isShot || Time.realtimeSinceStartup - begun < stay * 0.7f) continue;
            isShot = true;
            Shoot(scene);
        }
        if (SceneManager.GetActiveScene().name != scene) Fail($"{scene} went away by itself, now in {SceneManager.GetActiveScene().name}");
        if (hasBodies && !AreBodiesThere()) Fail("a body went away in " + scene);
        float fps = (Time.frameCount - frames) / (Time.realtimeSinceStartup - begun);
        const long Mega = 1 << 20;
        Say($"passed {scene}: {fps:0} fps, worst frame {worst * 1000f:0} ms, memory {Profiler.GetTotalAllocatedMemoryLong() / Mega} MB, C# {Profiler.GetMonoUsedSizeLong() / Mega} MB, graphics {Profiler.GetAllocatedMemoryForGraphicsDriver() / Mega} MB, {QualitySettings.names[QualitySettings.GetQualityLevel()]} at {((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale:0.00}, {Screen.width}x{Screen.height}, there after {dark:0.0} s, longest frame of the change {Passage.Last.longest * 1000f:0} ms, picture held {Passage.Last.covered:0.00} s"
            + (IsTwo && hasBodies ? $", me {NetStage.Now.Me.Who} at {NetStage.Now.Me.transform.position:0.0}, other {NetStage.Now.Other.Who} at {NetStage.Now.Other.transform.position:0.0}" : ""));
    }

    // With two also: the host is in the same scene, and the other body moves by what the other computer sends from this scene.
    bool AreBodiesThere()
    {
        NetStage stage = NetStage.Now;
        if (stage == null || stage.Bodies.Length != 2 || !stage.Bodies.All(b => b != null && b.gameObject.activeInHierarchy)) return false;
        if (!IsTwo) return true;
        if (NetPlayer.Everybody.Count != 2 || NetWorld.Now == null || NetWorld.Now.Scene != stage.Scene || !stage.IsReady) return false;
        var far = stage.Other.GetComponent<RemoteBody>();
        return far != null && ((ICollection)Member(typeof(RemoteBody), "heard").GetValue(far)).Count > 0;
    }

    IEnumerator Until(string what, Func<bool> isSo)
    {
        for (float begun = Time.realtimeSinceStartup; !isSo();)
        {
            if (Time.realtimeSinceStartup - begun > Patience)
            {
                Shoot("stuck");
                yield return new WaitForSecondsRealtime(1f);
                Fail($"waited {Patience} s for {what}, in {SceneManager.GetActiveScene().name}, dark {Passage.IsShut}, players {NetPlayer.Everybody.Count}, {(Session.Now == null ? "" : Session.Now.Problem)}");
            }
            yield return null;
        }
    }

    // What is before the eyes between two scenes.
    IEnumerator ShootChange(string scene)
    {
        while (!Passage.IsShut && SceneManager.GetActiveScene().name != scene) yield return null;
        if (!Passage.IsShut) yield break;
        yield return null;
        yield return null;
        Shoot("change_" + scene);
    }

    static void Fail(string why)
    {
        Say("STOPPED " + why);
        Application.Quit(1);
        throw new Exception("The tour stopped.");
    }

    void Shoot(string name) => ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"exe_{(IsTwo ? role + "_" : "")}{name}.png"));

    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static FieldInfo Member(Type type, string name) => type.GetField(name, Hidden) ?? throw new Exception($"{type} has no {name} any more: change ExeTour.");

    static void Call(object on, string name, object with) => (on.GetType().GetMethod(name, Hidden) ?? throw new Exception($"{on.GetType()} has no {name} any more: change ExeTour.")).Invoke(on, new[] { with });
}
#endif
