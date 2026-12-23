using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Waking up slowly in the cellar. At the end Session shuts the eyes.
public class CellarArrive : MonoBehaviour
{
    const float Darkness = 1.2f, Fade = 3.5f;

    public Player Player;
    public Image Black;
    public CellarStory Story;
    public CellarGame Game;

    IEnumerator Start()
    {
        Dim(1f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        yield return Passage.Through;
        // Already in the dark, so that nobody sees the chain appear. The other computer gets told.
        if (Session.Decides) Story.Begin();
        yield return new WaitForSeconds(Darkness);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            // The eyes open, shut once more, and stay open.
            Dim(1f - Mathf.SmoothStep(0f, 1f, t) * (1f - 0.8f * Mathf.Sin(Mathf.Clamp01(t * 2.5f - 0.8f) * Mathf.PI)));
            yield return null;
        }
        Black.enabled = false;
        Player.HasControl = true;
        while (Game.State.Step != CellarStep.Gone) yield return null;
        if (Session.Decides) Session.Go("Below");
    }

    void Dim(float dark)
    {
        Black.enabled = true;
        Black.color = new Color(0f, 0f, 0f, dark);
    }
}
