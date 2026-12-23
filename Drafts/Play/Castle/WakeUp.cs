using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The bedroom comes out of the dark, on every computer. The one that decides starts the evening.
public class WakeUp : MonoBehaviour
{
    const float Darkness = 1f, Fade = 2.4f;

    public Player Player;
    public Image Black;
    public Evening Story;

    IEnumerator Start()
    {
        Chapters.Reach(2);
        Black.enabled = true;
        Black.color = Color.black;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        yield return new WaitForSeconds(Darkness);
        Player.HasControl = true;
        if (Session.Decides) Story.Begin();
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
    }
}
