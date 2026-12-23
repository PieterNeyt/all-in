using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Out of the dark into the van, black in the middle of a question, and then the names.
public class HomeScreen : MonoBehaviour
{
    const float Darkness = 1.6f, Fade = 3f, AfterQuestion = 0.35f, Silence = 3.5f, Speed = 46f, Rest = 2.5f;

    public Player Player;
    public Image Black;
    public Text Credits; // above Black
    public Home Story;
    public HomeGame Game;

    IEnumerator Start()
    {
        Dim(1f);
        Credits.enabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        yield return null;
        yield return new WaitForSeconds(Darkness);
        // The other computer gets told.
        if (Session.Decides) Story.Begin();
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Dim(1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
        while (Game.Distance < HomeGame.End - 0.1f && !IsAsked()) yield return null;
        yield return new WaitForSeconds(AfterQuestion);
        Dim(1f);
        AudioListener.volume = 0f;
        yield return new WaitForSeconds(Silence);
        yield return Roll();
        Endings.Reach(Ending.Home);
        AudioListener.volume = Settings.Loudness;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Session.Home();
    }

    // The last line of the game is over.
    bool IsAsked()
    {
        if (Game.Distance < HomeGame.RustleAt || Story.State.Spoken == 0) return false;
        Lines.Entry entry = Lines.All[Story.State.Line];
        if (entry.id != "home.there.1") return false;
        asked += Time.deltaTime;
        return asked > entry.Say(Story.State.Variant).Length;
    }

    float asked;

    IEnumerator Roll()
    {
        Credits.enabled = true;
        float half = 360f + Credits.preferredHeight / 2f;
        for (float y = -half; y < half && !Keyboard.current.spaceKey.wasPressedThisFrame; y += Speed * Time.deltaTime)
        {
            Credits.rectTransform.anchoredPosition = new Vector2(0f, y);
            yield return null;
        }
        Credits.enabled = false;
        yield return new WaitForSeconds(Rest);
    }

    void Dim(float dark)
    {
        Black.enabled = true;
        Black.color = new Color(0f, 0f, 0f, dark);
    }
}
