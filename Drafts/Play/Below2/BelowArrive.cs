using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Out of the dark into the kitchen, and at the end back into it.
public class BelowArrive : MonoBehaviour
{
    const float Darkness = 1.4f, Fade = 2.2f, Leaving = 2f;

    public Player Player;
    public Transform Place;
    public Image Black;
    public Below Story;
    public BelowGame Game;

    IEnumerator Start()
    {
        Dim(1f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        Player.Place(Place.position, Place.eulerAngles.y, 0f);
        // The first frame after loading is slow and would eat a part of the darkness.
        yield return null;
        yield return new WaitForSeconds(Darkness);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Dim(1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
        Player.HasControl = true;
        // The other computer gets told.
        if (Session.Decides) Story.Begin();
        while (Game.State.Step != BelowStep.Gone) yield return null;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Leaving)
        {
            Dim(t);
            yield return null;
        }
        Dim(1f);
        // So that it is black on both.
        yield return new WaitForSeconds(0.5f);
        if (Session.Decides) Session.Go("Escape");
    }

    void Dim(float dark)
    {
        Black.enabled = true;
        Black.color = new Color(0f, 0f, 0f, dark);
    }
}
