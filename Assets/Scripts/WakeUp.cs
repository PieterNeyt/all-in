using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The evening begins where everybody stands, on every computer. The one that decides starts it.
public class WakeUp : MonoBehaviour
{
    public Player Player;
    public Image Black;
    public Evening Story;

    IEnumerator Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Player.HasControl = false;
        Threshold.Enter();
        yield return Passage.Through;
        NetStage.Now.Me.HasControl = true;
        if (Session.Decides) Story.Begin();
    }
}
