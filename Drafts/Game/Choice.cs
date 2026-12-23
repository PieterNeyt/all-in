using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Courage and fun go from 0 to 3; the computer players choose by them.
public struct Answer
{
    public string Text;
    public int Courage, Fun;
}

// Decides between 2, 3 or 4 when they are equal. With 4 the 5 and the 6 are rolled again.
public static class Die
{
    public const float Length = 3.4f;

    static int Sides(int count) => 6 - 6 % count;
    public static int Roll(System.Random random, int count) => random.Next(Sides(count)) + 1;
    public static int Winner(int face, int count) => (face - 1) * count / Sides(count);
    public static string Faces(int winner, int count) => string.Join(" ", Enumerable.Range(1, Sides(count)).Where(f => Winner(f, count) == winner));
}

// A question with 2 to 4 answers. Only rules: whoever hosts the game keeps this, the others send Hover and Choose.
public class ChoiceState
{
    public enum Phase { Asking, Rolling, Result, Over }

    const float ResultTime = 2f;

    public readonly string Question;
    public readonly Answer[] Answers;
    public readonly Speaker[] Players;
    public readonly float Seconds;
    // Per player, -1 is nothing yet.
    public readonly int[] Hovered, Chosen;

    public Phase Now { get; private set; }
    public float Since { get; private set; }
    public int[] Tied { get; private set; } = new int[0];
    public int Face { get; private set; }
    public int Result { get; private set; } = -1;

    readonly System.Random random;

    public ChoiceState(string question, Answer[] answers, Speaker[] players, float seconds, int seed)
    {
        if (answers.Length < 2 || answers.Length > 4) throw new ArgumentException("A question has 2 to 4 answers");
        (Question, Answers, Players, Seconds, random) = (question, answers, players, seconds, new System.Random(seed));
        Hovered = players.Select(_ => -1).ToArray();
        Chosen = players.Select(_ => -1).ToArray();
    }

    public void Hover(int player, int answer)
    {
        if (Now == Phase.Asking && Chosen[player] < 0) Hovered[player] = answer;
    }

    // Final: the others can count on it.
    public void Choose(int player, int answer)
    {
        if (Now != Phase.Asking || Chosen[player] >= 0) return;
        Hovered[player] = Chosen[player] = answer;
    }

    public void Tick(float delta)
    {
        Since += delta;
        if (Now == Phase.Asking && (Since >= Seconds || Chosen.All(c => c >= 0))) Count();
        else if (Now == Phase.Rolling && Since >= Die.Length) Decide(Tied[Die.Winner(Face, Tied.Length)]);
        else if (Now == Phase.Result && Since >= ResultTime) Go(Phase.Over);
    }

    // Too late is not too bad: the answer you were hesitating at counts.
    void Count()
    {
        for (int i = 0; i < Chosen.Length; i++) Chosen[i] = Hovered[i];
        int[] votes = Answers.Select((_, a) => Chosen.Count(c => c == a)).ToArray();
        Tied = Enumerable.Range(0, votes.Length).Where(a => votes[a] == votes.Max()).ToArray();
        if (Tied.Length == 1)
        {
            Decide(Tied[0]);
            return;
        }
        Face = Die.Roll(random, Tied.Length);
        Go(Phase.Rolling);
    }

    void Decide(int answer)
    {
        Result = answer;
        Go(Phase.Result);
    }

    void Go(Phase next) => (Now, Since) = (next, 0f);
}

// The computer players at a question. Runs where the state is.
public class ChoiceBrain
{
    readonly ChoiceState state;
    readonly int[] computers;
    readonly System.Random random;
    readonly float[] looksAt, choosesAt;

    public ChoiceBrain(ChoiceState state, int[] computers, int seed)
    {
        (this.state, this.computers, random) = (state, computers, new System.Random(seed));
        looksAt = computers.Select(_ => Between(0.6f, 2f)).ToArray();
        choosesAt = computers.Select(i => state.Seconds * (state.Players[i] == Speaker.Bro ? Between(0.12f, 0.2f) : Between(0.35f, 0.7f))).ToArray();
    }

    float Between(float a, float b) => a + (b - a) * (float)random.NextDouble();

    public void Think()
    {
        if (state.Now != ChoiceState.Phase.Asking) return;
        for (int i = 0; i < computers.Length; i++)
        {
            int player = computers[i];
            if (state.Since >= choosesAt[i]) state.Choose(player, Favourite(player));
            else if (state.Since >= looksAt[i])
            {
                state.Hover(player, random.Next(2) == 0 ? Favourite(player) : random.Next(state.Answers.Length));
                looksAt[i] = state.Since + Between(0.8f, 2.2f);
            }
        }
    }

    int Favourite(int player) => state.Players[player] switch
    {
        Speaker.Nerd => Most(a => -state.Answers[a].Courage),
        Speaker.Tourist => Most(a => state.Answers[a].Fun),
        Speaker.Bro => Most(a => state.Answers[a].Courage),
        // The big one goes along with the others.
        _ => Most(a => state.Hovered.Where((h, p) => p != player && h == a).Count()),
    };

    int Most(Func<int, int> worth) => Enumerable.Range(0, state.Answers.Length).OrderByDescending(worth).First();
}

// Paper and ink for everything that is asked on the screen.
public static class Ink
{
    public static readonly Color White = new Color(0.93f, 0.91f, 0.86f), Dim = new Color(0.93f, 0.91f, 0.86f, 0.5f), Night = new Color(0f, 0f, 0f, 0.62f), Lit = new Color(0.2f, 0.17f, 0.12f, 0.85f), Red = new Color(0.85f, 0.32f, 0.24f);

    public static string Name(Speaker who) => $"<color={Plan.Colors[(int)who]}>{Plan.Names[(int)who]}</color>";

    public static GameObject Page(string name, Transform parent, int order)
    {
        var page = new GameObject(name);
        page.transform.SetParent(parent, false);
        var canvas = page.AddComponent<Canvas>();
        (canvas.renderMode, canvas.sortingOrder) = (RenderMode.ScreenSpaceOverlay, order);
        var scaler = page.AddComponent<CanvasScaler>();
        (scaler.uiScaleMode, scaler.referenceResolution, scaler.matchWidthOrHeight) = (CanvasScaler.ScaleMode.ScaleWithScreenSize, new Vector2(1280f, 720f), 1f);
        return page;
    }

    public static Image Box(Transform parent, Vector2 place, Vector2 size)
    {
        var box = new GameObject("Box").AddComponent<Image>();
        Lay(box.rectTransform, parent, place, size);
        box.color = Night;
        return box;
    }

    public static Text Letters(Transform parent, int size, Vector2 place, Vector2 room, TextAnchor side = TextAnchor.MiddleCenter)
    {
        var text = new GameObject("Letters").AddComponent<Text>();
        Lay(text.rectTransform, parent, place, room);
        (text.font, text.fontSize, text.alignment, text.color) = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), size, side, White);
        text.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.7f);
        return text;
    }

    static void Lay(RectTransform item, Transform parent, Vector2 place, Vector2 size)
    {
        item.SetParent(parent, false);
        (item.anchoredPosition, item.sizeDelta) = (place, size);
    }

    public static bool IsUnder(Image box, Vector2 mouse) => RectTransformUtility.RectangleContainsScreenPoint(box.rectTransform, mouse, null);

    // A key from 1 to 4, or a click on one of the boxes. -1 is neither.
    public static int Picked(IReadOnlyList<Image> boxes)
    {
        Keyboard keys = Keyboard.current;
        var numbers = new[] { keys.digit1Key, keys.digit2Key, keys.digit3Key, keys.digit4Key };
        var pads = new[] { keys.numpad1Key, keys.numpad2Key, keys.numpad3Key, keys.numpad4Key };
        for (int i = 0; i < boxes.Count; i++)
            if (numbers[i].wasPressedThisFrame || pads[i].wasPressedThisFrame || Mouse.current.leftButton.wasPressedThisFrame && IsUnder(boxes[i], Mouse.current.position.ReadValue())) return i;
        return -1;
    }
}

// A die that tumbles, slows down and stays on the face that the rules already rolled.
public class DieView
{
    static readonly Vector2[][] Spots =
    {
        new[] { new Vector2(0f, 0f) },
        new[] { new Vector2(-1f, 1f), new Vector2(1f, -1f) },
        new[] { new Vector2(-1f, 1f), new Vector2(0f, 0f), new Vector2(1f, -1f) },
        new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) },
        new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-1f, -1f), new Vector2(1f, -1f) },
        new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, 0f), new Vector2(1f, 0f), new Vector2(-1f, -1f), new Vector2(1f, -1f) },
    };

    const float Rolling = 2.2f;

    readonly Image box;
    readonly Vector2 place;
    readonly Image[] spots = new Image[6];

    public DieView(Transform parent, Vector2 place)
    {
        this.place = place;
        box = Ink.Box(parent, place, new Vector2(74f, 74f));
        box.color = Ink.White;
        for (int i = 0; i < 6; i++)
        {
            spots[i] = Ink.Box(box.transform, Vector2.zero, new Vector2(12f, 12f));
            spots[i].color = new Color(0.12f, 0.08f, 0.07f);
        }
    }

    public void Hide() => box.gameObject.SetActive(false);

    public void Show(int face, float since)
    {
        box.gameObject.SetActive(true);
        float left = 1f - Mathf.Clamp01(since / Rolling), turns = left * left * 14f;
        // The last tumble ends on the real face.
        Vector2[] now = Spots[(face - 1 + Mathf.CeilToInt(turns) * 5) % 6];
        for (int i = 0; i < 6; i++)
        {
            spots[i].enabled = i < now.Length;
            if (i < now.Length) spots[i].rectTransform.anchoredPosition = now[i] * 20f;
        }
        box.rectTransform.localRotation = Quaternion.Euler(0f, 0f, turns * 90f);
        box.rectTransform.anchoredPosition = place + new Vector2(-260f * left * left, Mathf.Abs(Mathf.Sin(turns * Mathf.PI / 2f)) * 46f * left);
    }
}

// Shows a question and passes on what this player does with it.
public class ChoiceView : MonoBehaviour
{
    const float High = 58f, Gap = 10f;

    GameObject page;
    Text question, note;
    Image time;
    DieView die;
    readonly List<Image> boxes = new List<Image>();
    readonly List<Text> answers = new List<Text>(), names = new List<Text>();

    // The others are computer players. With real friends the host does Think and Tick.
    public IEnumerator Ask(ChoiceState state, int me, int seed)
    {
        var brain = new ChoiceBrain(state, Enumerable.Range(0, state.Players.Length).Where(p => p != me).ToArray(), seed);
        Build(state);
        Vector2 mouse = Mouse.current.position.ReadValue();
        while (state.Now != ChoiceState.Phase.Over)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Listen(state, me, ref mouse);
            brain.Think();
            state.Tick(Time.deltaTime);
            Show(state, me);
            yield return null;
        }
        Destroy(page);
    }

    void Listen(ChoiceState state, int me, ref Vector2 before)
    {
        Vector2 mouse = Mouse.current.position.ReadValue();
        // Only when it moves, because the arrow keys hesitate as well.
        if (mouse != before)
        {
            int under = boxes.FindIndex(b => Ink.IsUnder(b, mouse));
            if (under >= 0) state.Hover(me, under);
        }
        before = mouse;
        Keyboard keys = Keyboard.current;
        int step = (keys.downArrowKey.wasPressedThisFrame ? 1 : 0) - (keys.upArrowKey.wasPressedThisFrame ? 1 : 0), at = state.Hovered[me];
        if (step != 0) state.Hover(me, at < 0 ? 0 : (at + step + boxes.Count) % boxes.Count);
        if (keys.enterKey.wasPressedThisFrame && at >= 0) state.Choose(me, at);
        int picked = Ink.Picked(boxes);
        if (picked >= 0) state.Choose(me, picked);
    }

    void Build(ChoiceState state)
    {
        boxes.Clear();
        answers.Clear();
        names.Clear();
        page = Ink.Page("Choice", transform, 10);
        float top = -40f;
        question = Ink.Letters(page.transform, 30, new Vector2(0f, top + 62f), new Vector2(900f, 44f));
        question.text = state.Question;
        time = Ink.Box(page.transform, new Vector2(0f, top + 34f), new Vector2(640f, 2f));
        time.color = Ink.White;
        for (int i = 0; i < state.Answers.Length; i++)
        {
            Image box = Ink.Box(page.transform, new Vector2(0f, top - i * (High + Gap)), new Vector2(640f, High));
            boxes.Add(box);
            answers.Add(Ink.Letters(box.transform, 22, new Vector2(0f, 9f), new Vector2(600f, 32f), TextAnchor.MiddleLeft));
            names.Add(Ink.Letters(box.transform, 14, new Vector2(0f, -16f), new Vector2(600f, 20f), TextAnchor.MiddleLeft));
        }
        note = Ink.Letters(page.transform, 18, new Vector2(0f, top - state.Answers.Length * (High + Gap) + 10f), new Vector2(900f, 26f));
        die = new DieView(page.transform, new Vector2(0f, 120f));
    }

    void Show(ChoiceState state, int me)
    {
        bool isAsking = state.Now == ChoiceState.Phase.Asking;
        time.enabled = isAsking;
        time.rectTransform.sizeDelta = new Vector2(640f * Mathf.Clamp01(1f - state.Since / state.Seconds), 2f);
        for (int i = 0; i < boxes.Count; i++)
        {
            bool isLost = state.Now == ChoiceState.Phase.Rolling && !state.Tied.Contains(i) || state.Result >= 0 && state.Result != i;
            boxes[i].color = state.Result == i || isAsking && state.Hovered[me] == i ? Ink.Lit : Ink.Night;
            answers[i].color = isLost ? Ink.Dim : Ink.White;
            string faces = state.Now == ChoiceState.Phase.Rolling && !isLost ? $"     <size=16>on {Die.Faces(Array.IndexOf(state.Tied, i), state.Tied.Length)}</size>" : "";
            answers[i].text = $"{i + 1}   {state.Answers[i].Text}{faces}";
            // Hesitating is a question mark, chosen is not.
            names[i].text = "       " + string.Join("    ", Enumerable.Range(0, state.Players.Length).Where(p => state.Hovered[p] == i).Select(p => Ink.Name(state.Players[p]) + (state.Chosen[p] < 0 ? " ?" : "")));
        }
        note.text = state.Now == ChoiceState.Phase.Rolling ? "A tie. The die decides." : "";
        if (state.Face > 0) die.Show(state.Face, state.Now == ChoiceState.Phase.Rolling ? state.Since : Die.Length);
        else die.Hide();
    }
}
