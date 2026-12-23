using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Plays the opening film while the hall loads behind it.
public class Intro : MonoBehaviour
{
    const float HoldTime = 1f, FadeTime = 0.6f, HintTime = 5f;

    public VideoPlayer Film;
    public RawImage Screen;
    public Text SkipHint;
    public Image SkipBar;

    float held, hintLeft = HintTime;
    bool isOver;

    // Black behind everything: whatever the shape of the screen, and also before the first picture.
    void Awake()
    {
        var behind = new GameObject("Behind").AddComponent<Image>();
        (behind.color, behind.raycastTarget) = (Color.black, false);
        behind.transform.SetParent(Screen.transform.parent, false);
        behind.transform.SetAsFirstSibling();
        (behind.rectTransform.anchorMin, behind.rectTransform.anchorMax, behind.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
        Screen.color = Color.black;
    }

    IEnumerator Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Film.renderMode = VideoRenderMode.APIOnly;
        Film.audioOutputMode = VideoAudioOutputMode.Direct;
        Film.isLooping = false;
        Film.loopPointReached += _ => isOver = true;
        Film.Prepare();
        while (!Film.isPrepared && !isOver) yield return null;
        if (!isOver)
        {
            // The film does not pass the ear of the scene, so it has its own volume.
            Film.SetDirectAudioVolume(0, Settings.Loudness);
            Film.Play();
            // Until there is a picture the texture holds anything.
            while (Film.frame < 1 && !isOver) yield return null;
            if (!isOver) (Screen.texture, Screen.color) = (Film.texture, Color.white);
            // Loading at the same moment holds the film on its first frame.
            while (Film.frame < 10 && !isOver) yield return null;
        }

        // Slowly, so that loading does not make the film stutter.
        Application.backgroundLoadingPriority = ThreadPriority.Low;
        // With two, the network loads the hall on both computers at once, after the film.
        AsyncOperation hall = Session.IsTogether ? null : SceneManager.LoadSceneAsync("Hall");
        if (hall != null) hall.allowSceneActivation = false;
        while (!isOver) yield return null;

        Application.backgroundLoadingPriority = ThreadPriority.Normal;
        SkipHint.enabled = SkipBar.enabled = false;
        Color last = Screen.color;
        for (float t = 0f; t < 1f; t += Time.deltaTime / FadeTime)
        {
            Screen.color = Color.Lerp(last, Color.black, t);
            Film.SetDirectAudioVolume(0, (1f - t) * Settings.Loudness);
            yield return null;
        }
        Screen.color = Color.black;
        Film.Stop();
        if (hall != null) hall.allowSceneActivation = true;
        else Session.Go("Hall");
    }

    void Update()
    {
        if (isOver) return;
        bool isHeld = Press.IsSkipHeld;
        held = isHeld ? held + Time.deltaTime : 0f;
        SkipBar.fillAmount = held / HoldTime;
        // The hint comes back when somebody presses anything.
        hintLeft = Press.Anything ? HintTime : hintLeft - Time.deltaTime;
        Color color = SkipHint.color;
        color.a = Mathf.Clamp01(hintLeft);
        SkipHint.color = color;
        if (held >= HoldTime) isOver = true;
    }
}
