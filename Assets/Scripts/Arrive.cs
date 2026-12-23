using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The first moments in the hall: the doors slam behind them.
public class Arrive : MonoBehaviour
{
    static readonly Vector3 Place = new Vector3(0f, 0f, 1.1f);

    public Player Player;
    public Image Black;
    public AudioSource Door;
    public Text Keys;
    public Story Story;

    IEnumerator Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        Player.Place(Place, 0f, 4f);
        yield return Passage.Through;
        Door.Play();
        Player.HasControl = true;
        // The other computer gets told.
        if (Session.Decides) Story.Begin();
        yield return Explain();
    }

    // With the keys of this player.
    IEnumerator Explain()
    {
        string K(Do what) => Prompts.Key(what);
        var line = new KeyLine("All keys", Keys.transform, Vector2.zero, 18);
        for (float t = 0f; t < 12f; t += Time.deltaTime)
        {
            line.Show($"{K(Do.Forward)}{K(Do.Left)}{K(Do.Back)}{K(Do.Right)} Walk      {K(Do.Run)} Run      {K(Do.Jump)} Jump      {K(Do.Crouch)} Crouch      {K(Do.Use)} Use      {K(Do.Focus)} Focus");
            yield return null;
        }
        line.Show("");
    }
}
