using UnityEngine;
using UnityEngine.InputSystem;

// F11 goes to the whole screen and back, in every scene.
public class FullScreenKey : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Full screen key", typeof(FullScreenKey)));

    void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.f11Key.wasPressedThisFrame) return;
        Settings.FullScreen.Value = Settings.FullScreen.IsOn ? 0 : 1;
    }
}
