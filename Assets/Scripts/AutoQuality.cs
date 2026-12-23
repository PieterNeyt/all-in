using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Quality "Auto": draws the picture smaller when this computer does not get to 60 frames per second, and larger again when it easily does. FSR makes it as large as the screen.
public class AutoQuality : MonoBehaviour
{
    // Between 0.95 and 1 URP draws the whole size anyway. Each step is about a fifth fewer pixels.
    static readonly float[] Scales = { 1f, 0.9f, 0.82f, 0.74f, 0.67f, 0.6f };
    // Milliseconds. One step up costs up to a quarter more, and from below Easy that still fits in a 60th of a second.
    const float Slow = 17.5f, Easy = 13f, Hitch = 0.1f;
    // Seconds.
    const float AfterScene = 3f, AfterStep = 0.5f, Look = 2f;
    // A step down that leaves more than this of the frame time did not help: then the processor is the slow one.
    const float NoHelp = 0.95f;
    const int MostLooks = 48;

    int step, slow, easy, slowLooks, easyLooks, frames;
    float time, summed, before;
    // It went larger in this scene.
    bool hasGrown;

    // Not in the Editor, because there it would write in the settings of the project.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if (!Application.isEditor) DontDestroyOnLoad(new GameObject("Auto quality").AddComponent<AutoQuality>().gameObject);
    }

    void Awake()
    {
        SceneManager.sceneLoaded += Enter;
        Forget();
    }

    void OnDestroy() => SceneManager.sceneLoaded -= Enter;

    void Enter(Scene scene, LoadSceneMode mode) => Forget();

    // The size stays, because the computer is still the same one.
    void Forget()
    {
        (slow, easy, slowLooks, easyLooks, before, hasGrown) = (0, 0, 2, 3, 0f, false);
        Wait(AfterScene);
    }

    void Wait(float seconds) => (time, summed, frames) = (-seconds, 0f, 0);

    void Update()
    {
        if (Passage.IsShut || !Application.isFocused || QualitySettings.GetQualityLevel() != Settings.Quality.High)
        {
            Wait(AfterScene);
            return;
        }
        time += Time.unscaledDeltaTime;
        if (time < 0f) return;
        // One hitch is not a slow computer.
        summed += Mathf.Min(Time.unscaledDeltaTime, Hitch);
        frames++;
        if (time < Look) return;
        float each = summed / frames * 1000f;
        Wait(0f);
        Judge(each);
    }

    void Judge(float each)
    {
        if (before > 0f)
        {
            bool isUseless = each > before * NoHelp;
            before = 0f;
            if (isUseless)
            {
                slowLooks = Mathf.Min(slowLooks * 4, MostLooks);
                Take(step - 1, each);
                return;
            }
        }
        slow = each > Slow ? slow + 1 : 0;
        easy = each < Easy ? easy + 1 : 0;
        if (slow >= slowLooks && step < Scales.Length - 1)
        {
            // Larger was too much here, so it waits longer before it tries that again.
            if (hasGrown) easyLooks = Mathf.Min(easyLooks * 2, MostLooks);
            before = each;
            Take(step + 1, each);
        }
        else if (easy >= easyLooks && step > 0)
        {
            hasGrown = true;
            Take(step - 1, each);
        }
    }

    void Take(int next, float each)
    {
        (step, slow, easy) = (next, 0, 0);
        ((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).renderScale = Scales[step];
        Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this, "Auto quality: {0:0.0} ms, now at {1:0.00}", each, Scales[step]);
        Wait(AfterStep);
    }
}
