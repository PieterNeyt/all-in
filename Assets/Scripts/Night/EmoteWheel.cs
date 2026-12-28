using UnityEngine;
using UnityEngine.UI;

// Six parts around the middle of the screen, as long as the key stays down. The mouse pushes a pointer that nobody sees, a stick points.
public class EmoteWheel
{
    const float Far = 236f, Near = 78f, WordsAt = 160f, Pushes = 1f / 110f, Dead = 0.4f;
    static readonly string[] Names = { "The finger", "Thank you!", "Drop dead", "Locked in", "Big fish", "Toilet" };
    static readonly string[] Says = { "Just for you", "Until you walk away", "How tragic", "Who put this here?", "It bites!", "Do not look" };

    readonly GameObject page;
    readonly EmotePart[] parts = new EmotePart[Names.Length];
    readonly Text[] words = new Text[Names.Length];
    readonly Text name, says;
    Vector2 pointer;
    int chosen = -1;

    public bool IsOpen => page.activeSelf;

    public EmoteWheel(Transform parent)
    {
        Canvas canvas = Paper.Screen("Emotes", Hud.Order + 1);
        page = canvas.gameObject;
        page.transform.SetParent(parent, false);
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = EmotePart.Add(page.transform, i, parts.Length, Near, Far);
            words[i] = Paper.Write(page.transform, Names[i], 19, Way(i) * WordsAt + Vector2.down * 30f, new Vector2(140f, 26f), TextAnchor.MiddleCenter, Paper.Ink);
        }
        EmotePart.Add(page.transform, -1, 1, 0f, Near - 6f);
        name = Paper.Write(page.transform, "", 20, new Vector2(0f, 10f), new Vector2(130f, 26f), TextAnchor.MiddleCenter, Paper.Red);
        says = Paper.Write(page.transform, "", 14, new Vector2(0f, -14f), new Vector2(120f, 40f), TextAnchor.MiddleCenter, Paper.Faded);
        page.SetActive(false);
    }

    // The first one is at the top, and then clockwise.
    static Vector2 Way(int i) => new Vector2(Mathf.Sin(i * 2f * Mathf.PI / Names.Length), Mathf.Cos(i * 2f * Mathf.PI / Names.Length));

    public void Open()
    {
        pointer = Vector2.zero;
        page.SetActive(true);
        Choose(-1);
    }

    // The stick is null for whoever plays with a mouse.
    public void Turn(Vector2? stick, Vector2 mouse)
    {
        pointer = stick ?? Vector2.ClampMagnitude(pointer + mouse * Pushes, 1f);
        int now = pointer.magnitude < Dead ? -1 : Mathf.RoundToInt(Mathf.Atan2(pointer.x, pointer.y) / (2f * Mathf.PI) * Names.Length + Names.Length) % Names.Length;
        if (now != chosen) Choose(now);
    }

    void Choose(int now)
    {
        chosen = now;
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i].Light(i == now);
            words[i].color = i == now ? Paper.Sheet : Paper.Ink;
        }
        (name.text, says.text) = now < 0 ? ("Never mind", "Let go") : (Names[now], Says[now]);
    }

    // Gives what was chosen.
    public Emote Shut()
    {
        page.SetActive(false);
        return (Emote)chosen;
    }
}
