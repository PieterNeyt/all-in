using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Walks through the lobby and the hall the way two people do, and tells what one computer sees.
public static class Two
{
    static void Press(string words)
    {
        foreach (var button in Object.FindObjectsByType<PaperButton>())
            if (button.GetComponentInChildren<UnityEngine.UI.Text>().text.ToUpperInvariant().Contains(words)) { button.Used(); return; }
        throw new System.Exception("No button " + words + " in: " + string.Join(", ", Object.FindObjectsByType<PaperButton>().Select(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text)));
    }

    public static string Click(string words) { Press(words); return "pressed"; }

    public static string Buttons() => string.Join(", ", Object.FindObjectsByType<PaperButton>().Select(b => b.GetComponentInChildren<UnityEngine.UI.Text>().text));

    public static string See()
    {
        var story = Object.FindAnyObjectByType<Story>();
        string session = Session.Now == null ? "no session" : $"on {Session.Now.IsOn} problem '{Session.Now.Problem}' invitation {Session.Now.Invitation}";
        string scene = SceneManager.GetActiveScene().name;
        if (story == null) return $"{scene}, {session}";
        return $"{scene}, {session}, {story.State.Chapter}, chain {story.State.IsTied}, " + string.Join(" ", story.Players.Select(p => $"{p.Who} {p.transform.position:0.0} control {p.HasControl}"));
    }
}
