using System.Linq;
using System.Text;
using UnityEngine;

// The board in the bedroom, where the door was, and the one in the hall beside the porter: a note for every task with the room, how many it takes, a bomb when it gives a part, and a large tick when it is done. In chalk what it is all for.
// Written again only when something on it changed. Everything is read from -z.
public class TaskBoard : MonoBehaviour
{
    const float Often = 0.5f, Wide = 1f, Top = 0.32f;
    static readonly Pen
        Dark = new Pen { Color = new Color(0.02f, 0.014f, 0.01f), Shake = 0.22f, Wide = 0.95f },
        Red = new Pen { Color = new Color(0.24f, 0.012f, 0.012f), Lean = 0.12f, Shake = 0.2f, Wide = 0.95f },
        Green = new Pen { Color = new Color(0.02f, 0.13f, 0.03f), Shake = 0.2f, Wide = 1.1f },
        Chalk = new Pen { Color = new Color(0.66f, 0.64f, 0.58f), Shake = 0.25f, Wide = 0.85f };

    public Room Room;
    // As many as there can be tasks, with the writing in the same order.
    public Transform[] Notes;
    public MeshFilter[] Written;
    public MeshFilter Title, Below;

    Mesh[] inks;
    Mesh title, below;
    string shown;
    float untilLook;

    static Vector2 V(float x, float y) => new Vector2(x, y);

    void Awake() => inks = new Mesh[Notes.Length];

    void OnDestroy()
    {
        foreach (Mesh ink in inks) Destroy(ink);
        Destroy(title);
        Destroy(below);
    }

    void LateUpdate()
    {
        untilLook -= Time.deltaTime;
        if (!Room.IsShown || untilLook > 0f || Chores.Now.State.Night == 0) return;
        untilLook = Often;
        ChoreDeal[] deals = NightPorter.Now.State.HasTold ? Chores.Now.State.Tonight.ToArray() : new ChoreDeal[0];
        string now = Everything(deals);
        if (now == shown) return;
        shown = now;
        Lay(deals.Length);
        for (int i = 0; i < Notes.Length; i++)
        {
            Notes[i].gameObject.SetActive(i < deals.Length);
            if (i < deals.Length) Written[i].sharedMesh = inks[i] = Write(deals[i], inks[i]);
        }
        Title.sharedMesh = title = Line($"Night {Chores.Now.State.Night}{(NightEvents.Name == "" ? "" : $": {NightEvents.Name}")}.  {ChoreWords.Goal}", 0.0125f, 2.3f, title);
        Below.sharedMesh = below = Line(Bomb, 0.0068f, 2.2f, below);
    }

    static string Bomb => string.Join(".  ", new[] { ChoreWords.Bomb, ChoreWords.Lost, ChoreWords.Porter }.Where(w => w != ""));

    static string Everything(ChoreDeal[] deals)
    {
        var all = new StringBuilder().Append(Chores.Now.State.Night).Append(NightEvents.Name).Append(Bomb);
        foreach (ChoreDeal deal in deals) all.Append('|').Append(deal.Task).Append(deal.IsBomb).Append(deal.IsDone);
        return all.ToString();
    }

    // As large as the number of notes allows: alone one looks at a single one.
    void Lay(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector3 at = count == 1 ? new Vector3(0f, 0f, 0f) : count == 2 ? new Vector3(i == 0 ? -0.565f : 0.565f, 0.02f, 0f) : new Vector3(count == 3 && i == 2 ? 0f : i % 2 == 0 ? -0.565f : 0.565f, i < 2 ? 0.385f : -0.385f, 0f);
            Notes[i].localPosition = at;
            Notes[i].localScale = Vector3.one * (count == 1 ? 1.5f : 1f);
        }
    }

    // From the top left corner of a line of this width, smaller when it does not fit.
    static float Fit(Ink ink, Pen pen, string words, Vector2 corner, float size, float wide)
    {
        size = Mathf.Min(size, wide / (Ink.Wide(words) + 1f));
        ink.Write(pen, words, corner, size, wide * 1.2f);
        return Ink.Wide(words) * size;
    }

    Mesh Write(ChoreDeal deal, Mesh old)
    {
        var ink = new Ink(deal.Task * 7);
        const float left = -Wide / 2f;
        float wide = Fit(ink, Red, ChoreWords.NameOf(deal.Room), V(left, Top), 0.0135f, Wide * (deal.IsBomb ? 0.76f : 0.92f));
        ink.Line(Red, V(left, Top - 0.118f), V(left + wide, Top - 0.124f), 0.008f, 0.004f);
        ink.Write(Dark, ChoreWords.What(deal), V(left, Top - 0.17f), 0.0098f, Wide);
        ink.Write(Dark, deal.IsTogether ? "together" : "alone", V(left, Top - 0.495f), 0.0085f, 0.5f);
        for (int i = 0; i < deal.People; i++) Somebody(ink, V(0.42f - i * 0.115f, -0.21f));
        if (deal.IsBomb) Mark(ink, V(0.4f, Top - 0.06f));
        if (deal.IsDone) Tick(ink);
        return ink.ToMesh(old);
    }

    // It gives a part: a small round one with its fuse.
    static void Mark(Ink ink, Vector2 at)
    {
        const float far = 0.055f;
        // Round and round, so that it is black.
        for (float r = far; r > 0f; r -= 0.016f)
        {
            var round = new Vector2[13];
            for (int i = 0; i < round.Length; i++) round[i] = at + V(Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f)) * r;
            ink.Curve(Dark, round, 0.019f, 0.001f);
        }
        ink.Curve(Dark, new[] { at + V(0.035f, 0.045f), at + V(0.055f, 0.085f), at + V(0.095f, 0.09f) }, 0.01f, 0.001f);
        for (int i = 0; i < 3; i++) ink.Line(Red, at + V(0.1f, 0.095f), at + V(0.1f + 0.03f * Mathf.Cos(i * 1.1f - 0.4f), 0.095f + 0.03f * Mathf.Sin(i * 1.1f - 0.4f)), 0.007f, 0.001f);
    }

    // Around his middle, 23 cm high.
    static void Somebody(Ink ink, Vector2 at)
    {
        const float thick = 0.0095f, shake = 0.0015f;
        var head = new Vector2[11];
        for (int i = 0; i < head.Length; i++) head[i] = at + V(Mathf.Sin(i * 0.65f) * 0.03f, 0.08f + Mathf.Cos(i * 0.65f) * 0.033f);
        ink.Curve(Dark, head, thick, shake);
        ink.Line(Dark, at + V(0f, 0.045f), at + V(0.002f, -0.035f), thick, shake);
        ink.Line(Dark, at + V(-0.042f, -0.012f), at + V(0f, 0.03f), thick, shake);
        ink.Line(Dark, at + V(0.042f, -0.01f), at + V(0f, 0.03f), thick, shake);
        ink.Line(Dark, at + V(0.002f, -0.035f), at + V(-0.034f, -0.112f), thick, shake);
        ink.Line(Dark, at + V(0.002f, -0.035f), at + V(0.036f, -0.11f), thick, shake);
    }

    static void Tick(Ink ink)
    {
        ink.Curve(Green, new[] { V(-0.12f, 0.03f), V(-0.02f, -0.1f), V(0.0f, -0.12f), V(0.0f, -0.12f), V(0.14f, 0.1f), V(0.4f, 0.3f) }, 0.05f, 0.004f);
        ink.Write(Green, "DONE", V(0.04f, -0.12f), 0.017f, 0.5f);
    }

    static Mesh Line(string words, float size, float wide, Mesh old)
    {
        var ink = new Ink(words.Length + 3);
        size = Mathf.Min(size, wide / (Ink.Wide(words) + 1f));
        ink.Write(Chalk, words, V(-Ink.Wide(words) * size / 2f, Ink.LineHigh * size / 2f), size, wide * 1.2f);
        return ink.ToMesh(old);
    }
}
