using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Out of the dark into the hall of frames, and at the end into the dark again: home, or the menu of whoever stayed for breakfast.
public class EscapeScreen : MonoBehaviour
{
    const float Darkness = 0.3f, Fade = 1.2f, Leaving = 3f, Rest = 3f;

    public Player Player;
    public Transform Place;
    public Image Black;
    public Escape Story;
    public EscapeGame Game;

    IEnumerator Start()
    {
        Dim(1f);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        Player.Place(Place.position, Place.eulerAngles.y, 0f);
        yield return Passage.Through;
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
        while (Game.State.Step != EscapeStep.Away && !Game.State.IsOver) yield return null;
        bool isBreakfast = Game.State.IsOver;
        if (isBreakfast) Endings.Reach(Ending.Breakfast);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Leaving)
        {
            Dim(t);
            AudioListener.volume = Settings.Loudness * (1f - t);
            yield return null;
        }
        Dim(1f);
        // So that it is black on both.
        yield return new WaitForSeconds(isBreakfast ? Rest : 0.5f);
        AudioListener.volume = Settings.Loudness;
        if (!isBreakfast)
        {
            if (Session.Decides) Session.Go("Home");
            yield break;
        }
        // The guest leaves first, otherwise it is thrown out by the network.
        for (float t = 0f; t < 3f && Session.Decides && NetPlayer.Everybody.Count > 1; t += Time.unscaledDeltaTime) yield return null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Session.Home();
    }

    void OnDestroy() => AudioListener.volume = Settings.Loudness;

    void Dim(float dark)
    {
        Black.enabled = true;
        Black.color = new Color(0f, 0f, 0f, dark);
    }
}
