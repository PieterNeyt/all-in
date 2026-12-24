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

    }
}
