using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Draws the picture as large as this computer can within one turn of the screen, on every quality level. The upscaler makes it as large as the screen, and everything written on the screen is always drawn at the full size.
public class AutoQuality : MonoBehaviour
{
    // Never fewer lines than this, for each quality level.
    static readonly int[] Fewest = { 510, 640, 780 };
    // Seconds.
    const float AfterShut = 0.5f, LookAgain = 1f;

    // Somebody else decides about the size: the developer menu, or the tour that measures.
    public static bool IsHeld;
    // Frames a second that it aims at. 0 in the Editor, where it is not there.
    public static int Pace { get; private set; }

    readonly PictureSize size = new PictureSize();
    readonly FrameTiming[] last = new FrameTiming[1];
    float look;
    int level = -1, lines;

    // Not in the Editor, because there it would write in the settings of the project.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (!Application.isEditor) DontDestroyOnLoad(new GameObject("Auto quality").AddComponent<AutoQuality>().gameObject);
    }

    void Awake()
    {
        SceneManager.sceneLoaded += Enter;
        size.Forget();
    }

    void OnDestroy() => SceneManager.sceneLoaded -= Enter;

    void Enter(Scene scene, LoadSceneMode mode) => size.Forget();

    void Update()
    {
        FrameTimingManager.CaptureFrameTimings();
        if (IsHeld) return;
        look -= Time.unscaledDeltaTime;
        if (look < 0f || level != QualitySettings.GetQualityLevel() || lines != Screen.height) Fit();
        if (Passage.IsShut || !Application.isFocused)
        {
            size.Wait(AfterShut);
            return;
        }
        float gpu = FrameTimingManager.GetLatestTimings(1, last) == 1 ? (float)last[0].gpuFrameTime : 0f;
        if (!size.Add(gpu, Time.unscaledDeltaTime * 1000f)) return;
        Show();
        Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this, "Auto quality: gpu {0:0.0} ms, frame {1:0.0} ms, now at {2:0.00} for {3} fps", gpu, Time.unscaledDeltaTime * 1000f, size.Share, size.Pace);
    }

    // Also when the window went to another screen, or the laptop to another refresh rate.
    void Fit()
    {
        (look, level, lines) = (LookAgain, QualitySettings.GetQualityLevel(), Screen.height);
        size.Fit(lines, Fewest[level], Screen.mainWindowDisplayInfo.refreshRate.value);
        Show();
    }

    void Show()
    {
        UniversalRenderPipeline.asset.renderScale = size.Share;
        QualitySettings.vSyncCount = size.Turns;
        Pace = size.Pace;
    }
}
