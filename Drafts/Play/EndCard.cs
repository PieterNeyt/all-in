using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The end for now: slowly dark, a few words, and back to the menu.
public class EndCard : MonoBehaviour
{
    const float Fade = 4f, Rest = 1.5f, Appear = 1.5f;

    public Story Story;
    public Image Black;
    public Text Title, Back; // above Black, empty until the end

    void OnEnable() => StoryLinks.Ended += Show;

    void OnDisable() => StoryLinks.Ended -= Show;

    void Show() => StartCoroutine(Close());

    IEnumerator Close()
    {
        Black.enabled = true;
        // The sound goes down together with the picture.
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, t);
            AudioListener.volume = Settings.Loudness * (1f - t);
            yield return null;
        }
        Black.color = Color.black;
        foreach (Player player in Story.Players) player.HasControl = false;
        yield return new WaitForSeconds(Rest);
        (Title.text, Back.text) = ("To be continued", "E  back to the menu");
        for (float t = 0f; t < 1f; t += Time.deltaTime / Appear)
        {
            foreach (Text words in new[] { Title, Back }) words.color = new Color(words.color.r, words.color.g, words.color.b, t);
            yield return null;
        }
        while (!Keyboard.current.eKey.wasPressedThisFrame) yield return null;
        AudioListener.volume = Settings.Loudness;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Menu");
    }
}
