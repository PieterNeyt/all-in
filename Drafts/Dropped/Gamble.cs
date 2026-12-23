using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum BodyPart { Finger, Tongue, Eye, Ear, Hand }

// The stone mouth: everybody has a finger in it. Bites: whoever stayed loses a candle. Does not bite: whoever pulled out loses one.
// Only rules: whoever hosts the game keeps this, the others send Stay, Pull and Claim.
public class GambleState
{
    public enum Phase { Choosing, Waiting, Shown, Rolling, Over }

    public const int Sixths = 6;
    public const float ChoosingTime = 15f, WaitingTime = 1.8f, ShownTime = 3.6f;

    public readonly Speaker[] Players;
    public readonly BodyPart Stake;
    public readonly int[] Left;
    // Who has decided is public, what they decided is not until the mouth has moved.
    public readonly bool[] HasDecided, HasLied;

    public Phase Now { get; private set; }
    public float Since { get; private set; }
    public int Turn { get; private set; }
    // The chance that it bites, in sixths.
    public int Danger { get; private set; } = 1;
    // Everybody sees who is whispered to, only that player hears what.
    public int Whispered { get; private set; }
    public bool? Claimed { get; private set; }
    // Of the last time the mouth moved.
    public bool HasBitten { get; private set; }
    public bool[] Pulled { get; private set; }
    public int[] Tied { get; private set; } = new int[0];
    public int Face { get; private set; }
    public int Loser { get; private set; } = -1;

    public event Action<Speaker, BodyPart> Lost;

    readonly System.Random random;
    readonly bool[] pulls;
    bool willBite;

    public GambleState(Speaker[] players, BodyPart stake, int seed)
    {
        if (players.Length < 2 || players.Length > 4) throw new ArgumentException("The mouth has room for 2 to 4 fingers");
        (Players, Stake, random) = (players, stake, new System.Random(seed));
        // Two people take longer to find a loser.
        Left = players.Select(_ => players.Length == 2 ? 2 : 3).ToArray();
        (HasDecided, HasLied, pulls, Pulled) = (new bool[players.Length], new bool[players.Length], new bool[players.Length], new bool[players.Length]);
        Whispered = random.Next(players.Length);
        willBite = random.Next(Sixths) < Danger;
    }

    // What this player was whispered, null for everybody else.
    public bool? Whisper(int player) => player == Whispered ? willBite : (bool?)null;

    // For the own screen of this player only.
    public bool IsPulling(int player) => pulls[player];

    public void Stay(int player) => Decide(player, false);

    public void Pull(int player) => Decide(player, true);

    // Until the last one has decided, you may still change your mind.
    void Decide(int player, bool isPulling)
    {
        if (Now == Phase.Choosing) (pulls[player], HasDecided[player]) = (isPulling, true);
    }

    // For who has no microphone, no tongue, or is a computer. Once per turn, and it does not have to be true.
    public void Claim(int player, bool bites)
    {
        if (Now == Phase.Choosing && player == Whispered && Claimed == null) Claimed = bites;
    }

    public void Tick(float delta)
    {
        Since += delta;
        if (Now == Phase.Choosing && (Since >= ChoosingTime || HasDecided.All(d => d))) Go(Phase.Waiting);
        else if (Now == Phase.Waiting && Since >= WaitingTime) Move();
        else if (Now == Phase.Shown && Since >= ShownTime) Next();
        else if (Now == Phase.Rolling && Since >= Die.Length) Lose(Tied[Die.Winner(Face, Tied.Length)]);
    }

    void Move()
    {
        HasBitten = willBite;
        Pulled = (bool[])pulls.Clone();
        for (int i = 0; i < Left.Length; i++)
            if (Pulled[i] != HasBitten) Left[i]--;
        if (Claimed != null && Claimed != HasBitten) HasLied[Whispered] = true;
        Go(Phase.Shown);
    }

    void Next()
    {
        Tied = Enumerable.Range(0, Left.Length).Where(i => Left[i] == 0).ToArray();
        if (Tied.Length == 1) Lose(Tied[0]);
        else if (Tied.Length > 1)
        {
            Face = Die.Roll(random, Tied.Length);
            Go(Phase.Rolling);
        }
        else
        {
            Danger = HasBitten ? 1 : Danger + 1;
            Turn++;
            Whispered = (Whispered + 1) % Players.Length;
            Claimed = null;
            Array.Clear(HasDecided, 0, HasDecided.Length);
            // Who does nothing, leaves the finger in.
            Array.Clear(pulls, 0, pulls.Length);
            willBite = random.Next(Sixths) < Danger;
            Go(Phase.Choosing);
        }
    }

    void Lose(int player)
    {
        Loser = player;
        Go(Phase.Over);
        Lost?.Invoke(Players[player], Stake);
    }

    void Go(Phase next) => (Now, Since) = (next, 0f);
}

// The computer players at the mouth. They know no more than a person in their chair.
public class GambleBrain
{
    readonly GambleState state;
    readonly int[] computers;
    readonly System.Random random;
    readonly float[] speaksAt, decidesAt;
    int turn = -1;

    public GambleBrain(GambleState state, int[] computers, int seed)
    {
        (this.state, this.computers, random) = (state, computers, new System.Random(seed));
        (speaksAt, decidesAt) = (new float[computers.Length], new float[computers.Length]);
    }

    float Between(float a, float b) => a + (b - a) * (float)random.NextDouble();

    public void Think()
    {
        if (state.Now != GambleState.Phase.Choosing) return;
        if (turn != state.Turn)
        {
            turn = state.Turn;
            for (int i = 0; i < computers.Length; i++) (speaksAt[i], decidesAt[i]) = (Between(1.5f, 3f), Between(6f, 10f));
        }
        for (int i = 0; i < computers.Length; i++)
        {
            int player = computers[i];
            if (state.Whispered == player && state.Claimed == null && state.Since >= speaksAt[i]) state.Claim(player, Says(player));
            if (state.HasDecided[player] || state.Since < decidesAt[i]) continue;
            if (IsPulling(player)) state.Pull(player);
            else state.Stay(player);
        }
    }

    bool Says(int player)
    {
        bool truth = state.Whisper(player).Value;
        return state.Players[player] switch
        {
            Speaker.Nerd => truth,
            Speaker.Tourist => random.Next(2) == 0 ? truth : !truth,
            Speaker.Bro => false,
            _ => random.Next(4) == 0 ? !truth : truth,
        };
    }

    bool IsPulling(int player)
    {
        Speaker who = state.Players[player];
        // Always all in, whatever was whispered.
        if (who == Speaker.Bro) return false;
        if (state.Whisper(player) is bool heard) return heard;
        if (who == Speaker.Tourist) return random.Next(GambleState.Sixths) < state.Danger;
        bool isTrusted = state.Claimed != null && (who != Speaker.Nerd || !state.HasLied[state.Whispered]);
        return isTrusted ? state.Claimed.Value : state.Danger > GambleState.Sixths / 2;
    }
}

// Shows the mouth and the candles, and passes on what this player does.
public class GambleView : MonoBehaviour
{
    const float Wide = 200f, Step = 212f, Open = 46f, OverTime = 4.5f;
    static readonly Color Flame = new Color(1f, 0.72f, 0.3f), Smoke = new Color(0.3f, 0.28f, 0.27f), Stone = new Color(0.27f, 0.26f, 0.25f), Tooth = new Color(0.8f, 0.76f, 0.62f);
    static readonly string[] Actions = { "1   Stay in", "2   Pull out", "3   Say: \"It bites.\"", "4   Say: \"It sleeps.\"" };

    class Seat
    {
        public Image Box;
        public Text Does;
        public Image[] Candles;
    }

    GameObject page;
    RectTransform mouth;
    Image upper, lower, time;
    Text danger, told, caption;
    DieView die;
    Seat[] seats;
    Image[] buttons;

    // The others are computer players. With real friends the host does Think and Tick.
    public IEnumerator Play(GambleState state, int me, int seed)
    {
        var brain = new GambleBrain(state, Enumerable.Range(0, state.Players.Length).Where(p => p != me).ToArray(), seed);
        Build(state, me);
        while (state.Now != GambleState.Phase.Over || state.Since < OverTime)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Listen(state, me);
            brain.Think();
            state.Tick(Time.deltaTime);
            Show(state, me);
            yield return null;
        }
        Destroy(page);
    }

    void Listen(GambleState state, int me)
    {
        switch (Ink.Picked(buttons))
        {
            case 0: state.Stay(me); break;
            case 1: state.Pull(me); break;
            case 2: state.Claim(me, true); break;
            case 3: state.Claim(me, false); break;
        }
    }

    void Build(GambleState state, int me)
    {
        page = Ink.Page("Gamble", transform, 10);
        Transform root = page.transform;
        Ink.Box(root, new Vector2(0f, 294f), new Vector2(760f, 60f));
        Ink.Letters(root, 19, new Vector2(0f, 294f), new Vector2(740f, 56f)).text = "It bites: whoever stayed in loses a candle.\nIt does not bite: whoever pulled out loses a candle.";

        mouth = new GameObject("Mouth").AddComponent<RectTransform>();
        mouth.SetParent(root, false);
        mouth.anchoredPosition = new Vector2(0f, 150f);
        upper = Jaw(-1f);
        lower = Jaw(1f);
        danger = Ink.Letters(root, 22, new Vector2(0f, 36f), new Vector2(700f, 30f));
        told = Ink.Letters(root, 24, new Vector2(0f, 2f), new Vector2(900f, 34f));
        caption = Ink.Letters(root, 24, new Vector2(0f, -32f), new Vector2(1000f, 34f));
        die = new DieView(root, new Vector2(300f, 150f));

        seats = state.Players.Select((who, i) => Card(root, (i - (state.Players.Length - 1) / 2f) * Step, $"<b>{Ink.Name(who)}</b>{(i == me ? "  you" : "")}", state.Left[i])).ToArray();
        time = Ink.Box(root, new Vector2(0f, -190f), new Vector2(640f, 2f));
        time.color = Ink.White;
        buttons = Actions.Select((words, i) =>
        {
            Image box = Ink.Box(root, new Vector2(i % 2 == 0 ? -165f : 165f, i < 2 ? -226f : -280f), new Vector2(320f, 46f));
            Ink.Letters(box.transform, 20, Vector2.zero, new Vector2(300f, 40f)).text = words;
            return box;
        }).ToArray();
    }

    static Seat Card(Transform root, float x, string name, int candles)
    {
        Image box = Ink.Box(root, new Vector2(x, -118f), new Vector2(Wide, 104f));
        Ink.Letters(box.transform, 16, new Vector2(0f, 34f), new Vector2(Wide, 24f)).text = name;
        return new Seat
        {
            Box = box,
            Does = Ink.Letters(box.transform, 15, new Vector2(0f, -36f), new Vector2(Wide, 22f)),
            Candles = Enumerable.Range(0, candles).Select(c => Ink.Box(box.transform, new Vector2((c - (candles - 1) / 2f) * 26f, 0f), new Vector2(9f, 28f))).ToArray(),
        };
    }

    // Stone with teeth. The side is where the teeth point to: -1 is down.
    Image Jaw(float side)
    {
        Image jaw = Ink.Box(mouth, Vector2.zero, new Vector2(250f, 44f));
        jaw.color = Stone;
        for (int i = 0; i < 7; i++) Ink.Box(jaw.transform, new Vector2((i - 3) * 33f + side * 8f, side * 29f), new Vector2(15f, 14f)).color = Tooth;
        return jaw;
    }

    void Show(GambleState state, int me)
    {
        bool isChoosing = state.Now == GambleState.Phase.Choosing, isWaiting = state.Now == GambleState.Phase.Waiting, isShown = state.Now == GambleState.Phase.Shown;
        float gap = isShown && state.HasBitten ? Mathf.Lerp(Open, 0f, state.Since / 0.07f) : isWaiting ? Open - 12f * Mathf.PerlinNoise(state.Since * 9f, 0f) : Open;
        upper.rectTransform.anchoredPosition = new Vector2(0f, 30f + gap);
        lower.rectTransform.anchoredPosition = new Vector2(0f, -30f - gap);
        mouth.localRotation = Quaternion.Euler(0f, 0f, isWaiting ? (Mathf.PerlinNoise(state.Since * 14f, 5f) - 0.5f) * 5f : 0f);

        danger.text = isChoosing || isWaiting ? $"The chance that it bites: {state.Danger} in {GambleState.Sixths}" : "";
        danger.color = Color.Lerp(Ink.White, Ink.Red, (state.Danger - 1f) / (GambleState.Sixths - 1f));
        told.text = isChoosing ? Told(state, me) : "";
        caption.text = Caption(state);
        for (int i = 0; i < seats.Length; i++) ShowSeat(state, i);

        time.rectTransform.sizeDelta = new Vector2(isChoosing ? 640f * Mathf.Clamp01(1f - state.Since / GambleState.ChoosingTime) : 0f, 2f);
        bool canSay = isChoosing && state.Whispered == me && state.Claimed == null;
        Vector2 mouse = Mouse.current.position.ReadValue();
        for (int i = 0; i < buttons.Length; i++)
        {
            buttons[i].gameObject.SetActive(i < 2 ? isChoosing : canSay);
            bool isMine = state.HasDecided[me] && i == (state.IsPulling(me) ? 1 : 0);
            buttons[i].color = isMine || Ink.IsUnder(buttons[i], mouse) ? Ink.Lit : Ink.Night;
        }
        if (state.Face > 0) die.Show(state.Face, state.Now == GambleState.Phase.Rolling ? state.Since : Die.Length);
        else die.Hide();
    }

    void ShowSeat(GambleState state, int player)
    {
        Seat seat = seats[player];
        seat.Box.color = state.Now == GambleState.Phase.Choosing && state.Whispered == player || state.Loser == player ? Ink.Lit : Ink.Night;
        for (int c = 0; c < seat.Candles.Length; c++)
        {
            bool isLit = c < state.Left[player];
            seat.Candles[c].color = isLit ? Flame : Smoke;
            seat.Candles[c].rectTransform.sizeDelta = new Vector2(9f, isLit ? 28f : 14f);
        }
        seat.Does.color = state.Now == GambleState.Phase.Shown && state.Pulled[player] != state.HasBitten ? Ink.Red : Ink.White;
        int tied = Array.IndexOf(state.Tied, player);
        seat.Does.text = state.Now switch
        {
            GambleState.Phase.Choosing => state.HasDecided[player] ? "decided" : "...",
            GambleState.Phase.Shown => state.Pulled[player] ? "pulled out" : "stayed in",
            GambleState.Phase.Rolling => tied < 0 ? "" : "on " + Die.Faces(tied, state.Tied.Length),
            _ => "",
        };
    }

    static string Told(GambleState state, int me) => state.Whisper(me) switch
    {
        true => "It whispers, only to you: <b>\"I will bite.\"</b>",
        false => "It whispers, only to you: <b>\"I sleep.\"</b>",
        null => $"It whispers something to {Ink.Name(state.Players[state.Whispered])}",
    };

    static string Caption(GambleState state) => state.Now switch
    {
        GambleState.Phase.Shown => state.HasBitten ? "It bites." : "Nothing happens.",
        GambleState.Phase.Rolling => "One finger is enough. The die decides.",
        GambleState.Phase.Over => $"{Ink.Name(state.Players[state.Loser])} loses one {state.Stake.ToString().ToLower()}.",
        _ => state.Claimed == null ? "" : $"{Ink.Name(state.Players[state.Whispered])}: \"{(state.Claimed.Value ? "It bites." : "It sleeps.")}\"",
    };
}
