using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

// Plays the opening film while the castle loads behind it.
public class Intro : MonoBehaviour
{
    public const string Scene = "Start";
    // Just before the doors are shut: there the eyes close, and open in bed.
    const float HoldTime = 1f, FadeTime = 0.25f, HintTime = 5f, LastPicture = Plan.DoorsShut - 0.35f;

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
        Film.errorReceived += (_, _) => isOver = true;
        if (Film.clip == null) isOver = true;
        Film.Prepare();
        while (!Film.isPrepared && !isOver) yield return null;
        yield return Passage.Through;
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

        Session.Prepare(NightSave.Scene);
        while (!isOver && Film.time < LastPicture) yield return null;
        isOver = true;
        SkipHint.enabled = SkipBar.enabled = false;
        for (float t = 0f; t < 1f; t += Time.deltaTime / FadeTime)
        {
            Film.SetDirectAudioVolume(0, (1f - t) * Settings.Loudness);
            yield return null;
        }
        // The last picture stays until the castle is there.
        Film.Pause();
        if (Session.Decides) Session.Go(NightSave.Scene);
        else (SkipHint.enabled, SkipHint.text, SkipHint.color) = (true, "Your friend is still watching", Color.white);
    }

    public void Skip() => isOver = true;

    void Update()
    {
        if (isOver || Passage.IsShut) return;
        bool isHeld = Press.IsSkipHeld;
        held = isHeld ? held + Time.deltaTime : 0f;
        SkipBar.fillAmount = held / HoldTime;
        // The hint comes back when somebody presses anything.
        hintLeft = Press.Anything ? HintTime : hintLeft - Time.deltaTime;
        Color color = SkipHint.color;
        color.a = Mathf.Clamp01(hintLeft);
        SkipHint.color = color;
        if (held >= HoldTime) Skip();
    }
}
