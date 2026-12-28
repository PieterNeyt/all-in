using UnityEngine;

// What moves on the gambling table: bones, skulls, wheel, coins and cards. What is in the air lies in the fingers of the pit boss: first this says where his hands have to be, and when they are there it lays everything in them.
// Everything in the space of the table, guests at +z. By the clock of GambleTable, so everybody sees the same.
public class GambleProps : MonoBehaviour
{
    const float High = 0.95f, DieHalf = 0.034f;
    // Seconds of a throw: he has them, he lets go. And where in the roll a bone hits the table.
    const float Takes = 0.5f, LetsGo = 1.45f;
    static readonly float[] lands = { 0.2f, 0.6f, 0.97f };
    // The part of a change in which his hands go to the two that it is about.
    const float Reaches = 0.34f;
    // Of a skull that is lifted, in metres and degrees.
    const float Lifts = 0.2f, Tips = 34f;
    // Of paying: before the first stack, and for every one. Of eating: the hand is there, it has them, he bites. And when everything is off the table.
    const float PaysFrom = 0.35f, PayLong = 0.62f, Sweeps = 0.35f, HasIt = 0.75f, Bites = 1.5f, GoneAt = 3.75f;
    // Of his cards: he has them, they are shuffled, cut, and then they go out one by one.
    const float Riffles = 0.6f, Cuts = 2.4f, Deals = 3.3f, DealLong = 0.75f, Slides = 0.6f, Idle = 28f, Done = 60f;

    // By the scene builder. Stakes: one coin, five, ten, everything, and a house chip.
    public Transform[] Dice, Skulls, Stakes, Pays, Cards, DeckHalves;
    // Chip: lies at the edge for whoever has one.
    public Transform Eye, Wheel, Pointer, Chip;
    public GamblePlate[] Slates, Picks;

    GambleTable table;
    PitBossBody boss;
    readonly Vector3[] dieFrom = new Vector3[2], cardFrom = new Vector3[Crew.Most];
    readonly float[] dealt = new float[Crew.Most];
    readonly int[] slots = new int[GambleRules.Skulls];
    float deck = Done, untilIdle = 12f, wheelFrom, wheelAt, flick, held;
    const int Styles = 3;
    int style, swap = -1, peg, words = -1, laid = -1, cards;
    Vector3 coins;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float In(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    static float Hump(float t) => Mathf.Sin(Mathf.PI * Mathf.Clamp01(t));
    static bool Passes(float at, float now, float delta) => now > at && now - delta <= at;

    GambleState State => table.State;
    static float GameX(GambleGame game) => game == GambleGame.Bones ? 1.95f : game == GambleGame.Wheel ? -1.95f : 0f;
    static Vector3 SlotAt(int slot) => V(0.4f * (1 - slot), High, -0.08f);
    // Between the games, two behind each other.
    static Vector3 SeatOf(int body) => V(body % 2 == 0 ? 0.98f : -0.98f, High + 0.002f, body < 2 ? 0.42f : 0.17f);
    static readonly Vector3 deckAt = V(0.92f, High, -0.42f), shuffleAt = V(0f, High + 0.17f, -0.36f);
    // On a plate they lie beside the words, and at the skulls where none of those comes by.
    static Vector3 StakeAt(GambleGame game, int pick) => game == GambleGame.Skulls ? V(0.3f, High, 0.26f) : pick < 0 ? V(GameX(game), High, 0.24f) : game == GambleGame.Bones ? V(GameX(game) + 0.2f - 0.66f * pick, High + 0.01f, 0.17f) : V(GameX(game) + 0.24f - 0.34f * pick, High + 0.01f, 0.17f);
    // Which of his four hands works here, and which one helps.
    static int HandAt(GambleGame game) => game == GambleGame.Bones ? 1 : game == GambleGame.Wheel ? 0 : 3;
    static int OtherAt(GambleGame game) => game == GambleGame.Bones ? 3 : 2;

    // Where the coins lie that he may not lose.
    public Vector3 Coins => coins;

    public void Begin(GambleTable own, PitBossBody body) => (table, boss) = (own, body);

    // Which way an elbow goes. The short arms stay between his neck and the long arms: straight up, but aside where his head leans over their side.
    public Vector3 Elbow(int arm)
    {
        float side = arm % 2 == 0 ? -1f : 1f;
        return arm < 2 ? V(side * 0.8f, 0.8f, -0.4f) : State.Step != GambleStep.Open && State.Game != GambleGame.Skulls && OtherAt(State.Game) == arm ? V(side, 0.6f, -0.5f) : Vector3.up;
    }

    // Around something on the table, from above.
    public void Over(int arm, Vector3 at, float shut, float speed = 11f) => boss.Hands[arm] = new PitBossBody.Hand { Grip = at, Fingers = V(0f, -0.5f, 0.87f), Palm = V(0f, -0.87f, -0.5f), Pole = Elbow(arm), Shut = shut, Speed = speed };

    // From straight above with the fingers on the crown of a skull, to slide it: so narrow that another one passes before it.
    void Slide(int arm, Vector3 at, float speed = 30f)
    {
        float side = arm % 2 == 0 ? -1f : 1f;
        boss.Hands[arm] = new PitBossBody.Hand { Grip = at + V(-0.02f * side, 0.155f, -0.01f), Fingers = V(0f, -1f, arm == 3 ? -0.15f : 0.55f).normalized, Palm = V(-side, 0f, 0f), Pole = Vector3.Lerp(V(side * 0.8f, 0.8f, -0.4f), Vector3.up, In(-0.2f, 0.3f, side * at.x)), Shut = 0.6f, Speed = speed };
    }

    static Vector3 Lifted(float lift) => V(0f, Lifts * lift, -0.09f * lift);

    void Sound(string name, Vector3 at, float loud, float pitch = 1f) => Mixer.Here.Play(name, transform.TransformPoint(at), loud).pitch *= pitch;

    static void Show(Transform thing, bool isThere)
    {
        if (thing.gameObject.activeSelf != isThere) thing.gameObject.SetActive(isThere);
    }

    // ---- Where his hands go

    public void AskHands(float delta)
    {
        bool mayDeal = State.Step <= GambleStep.Picked && State.Fear == GambleFear.None && !State.IsShut && !Throw(out _, out _);
        if (mayDeal && (IsDealing || State.Step == GambleStep.Open)) Deal(delta);
        else deck = Done;
        if (table.IsInspecting) Inspect(table.Since);
        if (Throw(out float t, out _)) ThrowBones(t);
        if (State.Game == GambleGame.Skulls && State.Step is GambleStep.Runs or GambleStep.Points) Shuffle(State.Step == GambleStep.Runs ? table.Since : float.PositiveInfinity);
        if (State.Step == GambleStep.Shows) Finish(table.Since - table.Teases);
        if (State.IsShut) TurnCards(table.Since);
    }

    // The time in a throw, and whether it is the one that counts.
    bool Throw(out float t, out bool counts)
    {
        counts = State.Step == GambleStep.Runs && State.Game == GambleGame.Bones;
        t = counts ? table.Since : table.SinceRound;
        return t < GambleTable.ThrowLong && !State.IsShut && (counts || State.Step <= GambleStep.Picked);
    }

    void ThrowBones(float t)
    {
        // Every time another way: low over the felt, beside his ear, slow or as fast as he can.
        uint own = EventRules.Mixed((uint)State.Round * 2 + (State.Step == GambleStep.Runs ? 1u : 0u));
        float high = own % 4 / 3f, fast = 0.75f + own / 4 % 5 * 0.12f, wide = 0.06f - 0.012f * (own / 20 % 3);
        Vector3 at = V(GameX(GambleGame.Bones), High + DieHalf, -0.17f), up = at + V(-0.12f * high, 0.26f + 0.28f * high, -0.14f - 0.08f * high);
        if (t < Takes + 0.12f) Over(1, at, t < Takes - 0.1f ? 0.15f : 0.33f, 12f);
        else if (t < Takes + 0.32f) Over(1, up, 0.33f, 14f);
        else if (t < LetsGo) Over(1, up + V(wide * Mathf.Sin(t * 31f * fast), wide * Mathf.Sin(t * 37f * fast), 0.03f * Mathf.Sin(t * 23f * fast)), 0.33f, PitBossBody.Follows);
        else if (t < LetsGo + 0.4f) Over(1, at + V(0f, 0.2f, -0.1f), 0f, 13f);
    }

    void Shuffle(float t)
    {
        float each = GambleRules.SwapTime(State.Stake);
        int first = GambleRules.EyeFirst(table.Seed, State.Round);
        if (t < GambleTable.Shown - 0.2f)
        {
            if (t > 1.2f) Beside(first == 2 ? 3 : 2);
            Look(first == 2 ? 2 : 3, first, LiftFirst(t), t, 0.35f, 1.85f);
            return;
        }
        float at = SwapAt(t);
        int which = Mathf.FloorToInt(at), last = GambleRules.Swaps(State.Stake) - 1;
        if (which > last)
        {
            // Straight up from the last two, and off the table: everybody sees that he does nothing.
            float since = t - GambleTable.Shown - GambleRules.Swaps(State.Stake) * each;
            bool wasOne = TakesOne(last, out _, out _);
            (int from, int onto) = GambleRules.Swap(table.Seed, State.Round, last);
            for (int arm = 2; arm < 4; arm++)
                if (since < 0.2f) Slide(arm, SlotAt((arm == 3) == wasOne ? onto : from) + Vector3.up * ((arm == 3 ? 0.45f : 0.25f) * In(0f, 0.2f, since)));
                else Beside(arm, arm == 3 ? 0.3f * (1f - In(0.2f, 0.6f, since)) : 0f);
            return;
        }
        (int one, int other) = GambleRules.Swap(table.Seed, State.Round, which);
        bool isOne = TakesOne(which, out int right, out int left);
        (Vector3 a, Vector3 b) = Pair(one, other, at - which, isOne);
        // First they go to the next two, and then those move.
        float to = (at - which) / Reaches;
        if (which == 0) for (int arm = 2; arm < 4; arm++) Slide(arm, ((arm == 3) == isOne ? a : b) + Vector3.up * (0.2f * (1f - In(0f, 0.8f, to))), at > which ? 30f : 12f);
        else
        {
            Hop(3, SlotAt(right), isOne ? a : b, to);
            Hop(2, SlotAt(left), isOne ? b : a, to);
        }
    }

    // Above the table, beside the outer skulls.
    void Beside(int arm, float higher = 0f) => Slide(arm, SlotAt(arm == 2 ? 2 : 0) + V(arm == 2 ? -0.12f : 0.12f, 0.24f + higher, -0.12f), 8f);

    // From one skull to another, over what stands between them.
    void Hop(int arm, Vector3 from, Vector3 at, float t)
    {
        float high = (from - at).sqrMagnitude < 0.001f ? 0f : 0.14f;
        Slide(arm, t >= 1f ? at : Vector3.Lerp(from, at, In(0f, 1f, t)) + Vector3.up * (high * Hump(t)));
    }

    // One skull is lifted, with the fingers over its face and the thumb behind it: down on it, up with it, and off it again.
    void Look(int arm, int slot, float lift, float t, float from, float until)
    {
        float off = 1f - In(from - 0.15f, from, t) + In(until, until + 0.2f, t);
        Over(arm, SlotAt(slot) + V(0f, 0.1f + 0.2f * off, -0.05f) + Lifted(lift), 0.1f, t < from - 0.15f ? 12f : 26f);
    }

    // Whether hand 3 takes the first of the two in this change, and where both hands were: they stay on their own side of each other, so they need not cross only to begin.
    bool TakesOne(int which, out int right, out int left)
    {
        (right, left) = (0, 2);
        for (int i = 0; ; i++)
        {
            (int one, int other) = GambleRules.Swap(table.Seed, State.Round, i);
            bool isOne = right < left == one < other;
            if (i == which) return isOne;
            (right, left) = isOne ? (other, one) : (one, other);
        }
    }

    static float LiftFirst(float t) => In(0.35f, 0.75f, t) * (1f - In(1.45f, 1.85f, t));
    static float LiftPicked(float t) => In(0.5f, 0.8f, t) * (1f - In(1.9f, 2.2f, t));
    static float LiftReal(float t) => In(1.05f, 1.4f, t) * (1f - In(1.9f, 2.2f, t));

    // How many changes are done, with the one that goes on behind the dot.
    float SwapAt(float t) => Mathf.Clamp((t - GambleTable.Shown) / GambleRules.SwapTime(State.Stake), 0f, GambleRules.Swaps(State.Stake));

    // From 0 to 1: the lamp over the skulls goes out while they go around, and he goes on.
    public float Darkness
    {
        get
        {
            if (State.Step != GambleStep.Runs || State.Game != GambleGame.Skulls) return 0f;
            float at = SwapAt(table.Since) - GambleRules.DarkAfter(State.Stake);
            return In(0f, 0.25f, at) * (1f - In(GambleRules.DarkSwaps - 0.4f, GambleRules.DarkSwaps, at));
        }
    }

    // Two that go around each other, and around the third. The one of hand 3 goes in front.
    static (Vector3, Vector3) Pair(int one, int other, float t, bool isOneFront)
    {
        t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Reaches, 1f, t));
        float wide = Mathf.Abs(one - other) == 2 ? 0.205f : 0.15f;
        Vector3 a = SlotAt(one), b = SlotAt(other), aside = V(0f, 0f, (isOneFront ? wide : -wide) * Mathf.Sin(Mathf.PI * t));
        return (Vector3.Lerp(a, b, t) + aside, Vector3.Lerp(b, a, t) - aside);
    }

    // ---- A house chip: he takes it, holds it to the light, bites it, and lays it back

    // Seconds: he has it, it is at the lamp, it is between his teeth, it is back.
    const float ChipHas = 0.6f, ChipLight = 1f, ChipTeeth = 2.4f, ChipBites = 2.95f, ChipBack = 3.4f, ChipLies = 4.1f;
    static readonly Vector3 chipLight = V(-1.35f, High + 1.3f, -0.1f);
    bool HasChip => table.IsInspecting && table.Since is > ChipHas and < ChipLies;
    // Where he looks meanwhile, or nothing when he looks at you.
    public Vector3? ChipSeen => table.IsInspecting && table.Since < ChipTeeth ? coins : null;

    void Inspect(float t)
    {
        const int arm = 0;
        Vector3 lies = StakeAt(GambleGame.Wheel, -1) + V(0f, 0.022f, 0f);
        if (t < ChipHas || t > ChipBack) Over(arm, t > ChipLies ? lies + V(0f, 0.14f, -0.12f) : lies, t < ChipHas - 0.15f || t > ChipLies ? 0.08f : 0.42f, 12f);
        else if (t > ChipLight && t < ChipTeeth) boss.Hands[arm] = new PitBossBody.Hand { Grip = chipLight + V(0.012f * Mathf.Sin(t * 5f), 0f, 0f), Fingers = V(0.2f, 0.85f, 0.45f).normalized, Palm = V(0.6f, -0.2f, 0.75f), Pole = V(-1f, 0.3f, 0f), Shut = 0.42f, Speed = 8f };
        else if (t >= ChipTeeth) boss.Hands[arm] = new PitBossBody.Hand { Grip = boss.Mouth + boss.Ahead * 0.065f, Fingers = V(0.35f, 0.15f, -1f).normalized, Palm = V(0f, 1f, 0.15f), Pole = V(-1f, 0.6f, 0.2f), Shut = 0.42f, Speed = 10f };
        else Over(arm, lies + V(0f, 0.2f, 0f), 0.42f, 12f);
    }

    // ---- He pays or he eats

    int Stacks => Mathf.Clamp(Mathf.CeilToInt(State.Gain / 5f), 1, Pays.Length);
    Vector3 PayAt(int which) => StakeAt(State.Game, State.Pick) + V(-0.085f - 0.07f * which, 0f, -0.012f * (which % 2));
    // Beside the slate, on his own side.
    Vector3 BankOf(int arm) => State.Game == GambleGame.Skulls ? V(arm == 3 ? 0.52f : -0.52f, High, -0.4f) : V(GameX(State.Game) + (State.Game == GambleGame.Bones ? -0.52f : 0.52f), High, -0.4f);
    int Payer(int stack) => stack % 2 == 0 ? HandAt(State.Game) : OtherAt(State.Game);
    int Eater => HandAt(State.Game);

    void Finish(float since)
    {
        float t = since - (table.LaterFor - table.Teases);
        if (State.Game == GambleGame.Skulls && since < 2.4f)
        {
            for (int each = 2; each < 4; each++) Beside(each);
            // The one that was pointed at, and then where it really was.
            int eye = GambleRules.EyeAt(table.Seed, State.Round, State.Stake), arm = State.Pick == eye ? eye == 2 ? 2 : 3 : State.Pick < eye ? 3 : 2;
            if (State.Pick >= 0) Look(arm, State.Pick, LiftPicked(since), since, 0.5f, 2.2f);
            if (State.Pick != eye && since > 0.6f) Look(5 - arm, eye, LiftReal(since), since, 1.05f, 2.2f);
            return;
        }
        if (State.Gain > 0) Pay(t);
        else if (t > 0f && t < Bites + 0.8f) Eat(t);
    }

    void Pay(float t)
    {
        for (int i = 0; i < Stacks; i++)
        {
            float own = t - PaysFrom - i * PayLong;
            // At the skulls high over them.
            bool isHigh = State.Game == GambleGame.Skulls;
            float high = isHigh ? 0.34f : 0.12f, way = (own - 0.2f) / 0.4f;
            int arm = Payer(i);
            if (own > -0.3f && own < 0.2f) Over(arm, BankOf(arm) + V(0f, 0.02f, 0f), own < 0.08f ? 0.12f : 0.4f, 12f);
            else if (own >= 0.2f && own < 0.62f) Over(arm, PayAt(i) + V(0f, 0.02f + high * (isHigh ? 1f - In(0.55f, 0.95f, way) : Hump(way)), 0f), 0.4f, 15f);
            else if (own >= 0.62f && own < 0.8f) Over(arm, PayAt(i) + V(0f, high, -0.1f), 0.1f, 9f);
        }
    }

    void Eat(float t)
    {
        Vector3 lies = StakeAt(State.Game, State.Pick) + V(0f, 0.022f, 0f);
        float side = Eater % 2 == 0 ? -1f : 1f;
        if (t < Sweeps + 0.1f) Over(Eater, lies, 0.05f, 12f);
        else if (t < HasIt) Over(Eater, lies, 0.42f, 14f);
        // Back around his slate and not through it.
        else if (t > Bites + 0.3f) Over(Eater, V(side * (State.Game == GambleGame.Skulls ? 0.66f : 1.3f), High + 0.42f, 0.02f), 0.1f, 8f);
        else boss.Hands[Eater] = new PitBossBody.Hand { Grip = boss.Mouth + boss.Ahead * 0.08f, Fingers = V(-0.35f * side, 0.15f, -1f).normalized, Palm = V(0f, 1f, 0.15f), Pole = V(side, 0.6f, 0.2f), Shut = t > Bites ? 0f : 0.42f, Speed = 8f };
    }

    // From 0 to 1, how far his mouth has to be open for what comes.
    public float Hunger
    {
        get
        {
            if (table.IsInspecting) return 0.75f * In(ChipTeeth, ChipBites - 0.15f, table.Since) * (1f - In(ChipBites - 0.05f, ChipBites + 0.05f, table.Since));
            float t = table.Since - table.LaterFor;
            if (State.Step != GambleStep.Shows || State.Gain > 0) return 0f;
            float chews = t > Bites + 0.12f && t < Bites + 1.4f ? 0.2f * Mathf.Max(0f, Mathf.Sin((t - Bites) * 13f)) : 0f;
            return (t < Bites ? In(HasIt, Bites - 0.25f, t) : 0f) + chews;
        }
    }

    // ---- His cards

    public bool IsDealing => deck < Done;
    // Nothing on the table asks for his hands.
    public bool IsFree => !IsDealing && !Throw(out _, out _);

    // Who has none yet, or -1.
    int NextCard()
    {
        for (int body = 0; body < Crew.Most; body++) if ((State.Cards >> body & 1) != 0 && (cards >> body & 1) == 0) return body;
        return -1;
    }

    void Deal(float delta)
    {
        if (!IsDealing)
        {
            untilIdle -= delta;
            if (NextCard() < 0 && untilIdle > 0f) return;
            (deck, untilIdle, style) = (0f, Random.Range(0.7f, 1.4f) * Idle, (style + Random.Range(1, Styles)) % Styles);
        }
        deck += delta;
        if (deck < Riffles)
        {
            Over(3, deckAt + V(0f, 0.02f, 0f), deck < 0.4f ? 0.1f : 0.4f, 12f);
            Over(2, shuffleAt + V(-0.1f, 0f, 0f), 0.35f, 10f);
        }
        else if (deck < Deals)
        {
            // Bent against each other, apart, and again; and then one half on top of the other.
            float cut = Hump((deck - Cuts) / (Deals - Cuts)), apart = deck < Cuts ? 0.055f + 0.06f * Mathf.Abs(Mathf.Sin((deck - Riffles) * 3.4f)) : 0.05f + 0.1f * cut, shivers = 0.06f * Mathf.Sin(deck * 40f);
            Vector3 roll = V(0f, 0f, 0.02f * Mathf.Sin(deck * 5f)), right = V(apart, 0f, 0f) + roll, left = V(-apart, deck < Cuts ? 0f : 0.07f * cut, 0f) - roll;
            if (deck < Cuts && style == 1)
            {
                // From above, a few cards at a time.
                float chop = Mathf.Abs(Mathf.Sin((deck - Riffles) * 7f));
                (right, left) = (V(0.06f, 0.13f * chop, 0f), V(-0.06f, 0f, 0f));
            }
            else if (deck < Cuts && style == 2)
            {
                // Pulled far apart and back, in a bow.
                float pull = Hump(Mathf.Repeat((deck - Riffles) / 0.9f, 1f));
                (right, left) = (V(0.055f + 0.2f * pull, 0.12f * pull, 0f), V(-0.055f - 0.2f * pull, 0.12f * pull, 0f));
            }
            Over(3, shuffleAt + right, 0.4f + shivers, 18f);
            Over(2, shuffleAt + left, 0.4f - shivers, 18f);
            if (Passes(Riffles + 0.1f, deck, delta) || Passes(Riffles + 1f, deck, delta)) Sound("Gamble riffle", shuffleAt, 0.7f);
            if (Passes(Cuts + 0.45f, deck, delta)) Sound("Gamble card", shuffleAt, 0.8f, 0.8f);
        }
        else DealOut(delta);
    }

    // From the deck in one hand, with the fingers of the other, over the felt.
    void DealOut(float delta)
    {
        Over(3, shuffleAt + V(0.06f, 0f, 0f), 0.4f, 12f);
        int next = NextCard();
        float own = Mathf.Repeat(deck - Deals, DealLong);
        if (own < 0.35f && next >= 0) Over(2, shuffleAt + V(-0.05f, 0.03f, 0f), 0.4f, 16f);
        else Over(2, V(-0.2f, High + 0.24f, -0.12f), 0.05f, 13f);
        if (next >= 0 && Passes(0.35f, own, delta))
        {
            (cards, dealt[next], cardFrom[next]) = (cards | 1 << next, 0f, boss.Held(2));
            Sound("Gamble card", SeatOf(next), 0.9f);
        }
        else if (next < 0 && own > 0.6f) deck = Done;
    }

    // When the house is closed he turns them all over, two with every long hand.
    static float TurnsAt(int body) => body < 2 ? 0.4f : 1.25f;

    void TurnCards(float t)
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            float own = t - TurnsAt(body);
            if ((cards >> body & 1) != 0 && own > -0.4f && own < 0.75f) Over(body % 2 == 0 ? 1 : 0, SeatOf(body) + V(0f, 0.015f + 0.13f * Hump(own / 0.5f), 0f), own < -0.05f ? 0.1f : 0.42f, 13f);
        }
    }

    // ---- Where everything is, now that his hands are there

    public void Place(float delta)
    {
        PlaceDice(delta);
        PlaceSkulls(delta);
        PlaceWheel(delta);
        PlaceCoins(delta);
        PlaceCards(delta);
        Write();
    }

    void PlaceDice(float delta)
    {
        bool isThrown = Throw(out float t, out bool counts), isResult = counts || (State.Step == GambleStep.Shows || State.IsShut) && State.Game == GambleGame.Bones;
        // When it is over they stay as they fell.
        int round = State.IsShut ? State.Round - 1 : State.Round;
        (int one, int other) = isResult ? GambleRules.Dice(table.Seed, round) : GambleRules.Last(table.Seed, round);
        for (int i = 0; i < 2; i++)
        {
            uint own = EventRules.Mixed((uint)(round * 4 + i + (isResult ? 2 : 0)));
            float side = i == 0 ? 1f : -1f;
            Vector3 lies = V(GameX(GambleGame.Bones) + side * (0.07f + own / 360 % 40 / 1000f), High + DieHalf, -0.17f + (own / 14400 % 80 - 40f) / 1000f);
            Quaternion rest = Quaternion.Euler(0f, own % 360, 0f) * FaceUp(i == 0 ? one : other);
            if (!isThrown) Dice[i].SetLocalPositionAndRotation(lies, rest);
            else if (t >= Takes && t < LetsGo)
            {
                Vector3 inHand = boss.Held(1) + boss.HeldTurn(1) * V(0f, side * 0.012f, side * 0.034f);
                float has = Mathf.InverseLerp(Takes, Takes + 0.15f, t);
                Dice[i].localPosition = Vector3.Lerp(Dice[i].localPosition, inHand, has);
                if (has >= 1f) Dice[i].localRotation = Quaternion.Slerp(Dice[i].localRotation, boss.HeldTurn(1) * Quaternion.Euler(200f * Mathf.Sin(t * 33f), i * 90f, 0f), ChoreKit.Near(20f, delta));
                dieFrom[i] = Dice[i].localPosition;
            }
            else if (t >= LetsGo)
            {
                float lasts = GambleTable.Thrown - 0.12f * i, u = Mathf.InverseLerp(LetsGo, lasts, t), left = (1f - u) * (1f - u);
                Vector3 at = Vector3.Lerp(lies, dieFrom[i], left);
                at.y = lies.y + (dieFrom[i].y - lies.y) * left * Mathf.Abs(Mathf.Cos(u * Mathf.PI * 2.5f)) + 0.014f * Hump(u);
                Dice[i].SetLocalPositionAndRotation(at, Quaternion.Euler(left * 940f, left * side * 520f, 0f) * rest);
                foreach (float land in lands) if (u >= land && Mathf.InverseLerp(LetsGo, lasts, t - delta) < land) Sound("Gamble bones land", at, 0.9f - 0.5f * land);
            }
        }
        if (isThrown && Passes(Takes + 0.2f, t, delta)) Sound("Gamble bones shaken", Dice[0].localPosition, 0.8f);
    }

    // As GambleThings cut them: one up, two to +z, three to +x.
    static Quaternion FaceUp(int count) => Quaternion.FromToRotation(count switch { 1 => Vector3.up, 2 => Vector3.forward, 3 => Vector3.right, 4 => Vector3.left, 5 => Vector3.back, _ => Vector3.down }, Vector3.up);

    void PlaceSkulls(float delta)
    {
        bool isOn = State.Game == GambleGame.Skulls && State.Step >= GambleStep.Runs, isRunning = isOn && State.Step == GambleStep.Runs, isShown = isOn && State.Step == GambleStep.Shows;
        float shown = table.Since - table.Teases, t = isRunning ? table.Since : float.PositiveInfinity, at = isOn ? SwapAt(t) : 0f;
        int swaps = GambleRules.Swaps(State.Stake), done = isOn ? Mathf.FloorToInt(Mathf.Min(at, swaps)) : 0, first = GambleRules.EyeFirst(table.Seed, State.Round), eye = -1, real = isShown ? GambleRules.EyeAt(table.Seed, State.Round, State.Stake) : -1;
        for (int k = 0; k < slots.Length; k++) slots[k] = k;
        for (int i = 0; i < done; i++)
        {
            (int one, int other) = GambleRules.Swap(table.Seed, State.Round, i);
            for (int k = 0; k < slots.Length; k++) slots[k] = slots[k] == one ? other : slots[k] == other ? one : slots[k];
        }
        for (int k = 0; k < slots.Length; k++)
        {
            Vector3 place = SlotAt(slots[k]);
            float lift = isRunning && k == first ? LiftFirst(t) : isShown && slots[k] == State.Pick ? LiftPicked(shown) : isShown && slots[k] == real ? LiftReal(shown) : 0f;
            if (lift > 0f && (isRunning || slots[k] == real)) eye = slots[k];
            if (isRunning && done < swaps)
            {
                (int one, int other) = GambleRules.Swap(table.Seed, State.Round, done);
                (Vector3 a, Vector3 b) = Pair(one, other, at - done, TakesOne(done, out _, out _));
                place = slots[k] == one ? a : slots[k] == other ? b : place;
            }
            Skulls[k].SetLocalPositionAndRotation(place + Lifted(lift), Quaternion.Euler(-Tips * lift, 0f, 0f));
        }
        Show(Eye, eye >= 0);
        if (eye >= 0) Eye.localPosition = SlotAt(eye);
        if (isRunning && t > GambleTable.Shown && done != swap && done < swaps) Sound("Gamble skull slides", SlotAt(1), 0.8f);
        swap = isOn ? done : -1;
        if (isRunning && Passes(1.8f, t, delta) || isShown && Passes(2.15f, shown, delta)) Sound("Gamble skull set", SlotAt(1), 0.8f);
    }

    void PlaceWheel(float delta)
    {
        const float part = 360f / GambleRules.Parts;
        bool isTurning = State.Game == GambleGame.Wheel && State.Step == GambleStep.Runs;
        if (isTurning)
        {
            // Never close to the edge of a part, so nobody has to ask what it is.
            float off = (EventRules.Mixed((uint)State.Round) % 100 / 100f - 0.5f) * 0.66f, whole = 5f * 360f - (GambleRules.Stop(table.Seed, State.Round) + off) * part - wheelFrom, left = 1f - Mathf.Clamp01(table.Since / (GambleTable.SpinLong - 0.5f));
            wheelAt = wheelFrom + whole * (1f - left * left * left);
        }
        else wheelFrom = wheelAt = Mathf.Repeat(wheelAt, 360f);
        Wheel.localRotation = Quaternion.Euler(0f, 0f, wheelAt);
        int now = Mathf.FloorToInt(wheelAt / part + 0.5f);
        if (now != peg && isTurning)
        {
            flick = 1f;
            Sound("Gamble wheel ticks", transform.InverseTransformPoint(Pointer.position), 0.75f);
        }
        peg = now;
        flick = Mathf.MoveTowards(flick, 0f, delta * 9f);
        Pointer.localRotation = Quaternion.Euler(0f, 0f, 24f * flick);
    }

    void PlaceCoins(float delta)
    {
        bool isShown = State.Step == GambleStep.Shows, isWon = isShown && State.Gain > 0, isLost = isShown && State.Gain <= 0, isChip = State.Chip >= 0;
        float t = isShown ? table.Since - table.LaterFor : 0f, goes = isWon ? In(GoneAt - 0.45f, GoneAt - 0.05f, t) : 0f;
        int which = isChip ? 4 : State.Stake <= 1 ? 0 : State.Stake <= 7 ? 1 : State.Stake <= 15 ? 2 : 3, now = State.Step == GambleStep.Open ? -1 : State.Round * 1000 + (int)State.Game * 100 + which;
        Vector3 lies = StakeAt(State.Game, State.Pick);
        if (now != laid && now >= 0)
        {
            // Whoever lays them pushes them from the edge.
            coins = isChip ? Chip.localPosition : lies + V(0f, 0f, 0.2f);
            Sound("Gamble coins laid", coins, 0.9f);
        }
        laid = now;
        coins = Vector3.MoveTowards(coins, lies, delta * 1.6f);
        held = isLost && t >= HasIt || HasChip ? Mathf.MoveTowards(held, 1f, delta * 8f) : 0f;
        if (held > 0f) coins = Vector3.Lerp(coins, boss.Held(Eater) - V(0f, 0.022f, 0f), held);
        for (int i = 0; i < Stakes.Length; i++) Show(Stakes[i], now >= 0 && i == which && !(isLost && t > Bites) && !(isWon && t > GoneAt));
        // A house chip stays with the house.
        Stakes[which].localPosition = isChip ? Vector3.Lerp(coins, BankOf(0), goes) : ToEdge(coins, goes);
        if (isChip) Stakes[which].localRotation = Quaternion.Euler(HasChip ? 90f * In(ChipHas, ChipLight, table.Since) * (1f - In(ChipBack, ChipLies - 0.1f, table.Since)) : 0f, 0f, 0f);
        if (table.IsInspecting && Passes(ChipBites, table.Since, delta)) Sound("Gamble coins laid", boss.Mouth, 0.9f, 1.5f);
        Show(Chip, GambleTable.IsNight && !State.IsShut && !isChip && Visitors.HasChip(Crew.Now.Me));
        for (int i = 0; i < Pays.Length; i++)
        {
            float own = t - PaysFrom - i * PayLong;
            bool isOut = isWon && i < Stacks && own > 0.12f && t < GoneAt;
            Show(Pays[i], isOut);
            if (!isOut) continue;
            Vector3 at = Vector3.Lerp(Vector3.Lerp(BankOf(Payer(i)), boss.Held(Payer(i)) - V(0f, 0.018f, 0f), In(0.12f, 0.24f, own)), PayAt(i), In(0.5f, 0.62f, own));
            Pays[i].localPosition = ToEdge(at, goes);
            if (Passes(0.58f, own, delta)) Sound("Gamble coins laid", at, 0.8f);
        }
        if (isWon && Passes(GoneAt - 0.3f, t, delta)) Sound("Gamble coins taken", coins, 0.9f);
        if (isLost && Passes(Bites, t, delta)) Sound("Gamble bites", boss.Mouth, 1f);
        if (isLost && Passes(Bites + 0.35f, t, delta)) Sound("Gamble chews", boss.Mouth, 0.9f);
    }

    // Into the purse of whoever stands there.
    static Vector3 ToEdge(Vector3 at, float goes) => Vector3.Lerp(at, V(at.x, High + 0.02f, 0.66f), goes);

    void PlaceCards(float delta)
    {
        // Nobody is here any more: they are back in the deck.
        if (State.Cards == 0) cards = 0;
        for (int i = 0; i < Cards.Length; i++)
        {
            bool isOut = (cards >> i & 1) != 0;
            Show(Cards[i], isOut);
            if (!isOut) continue;
            dealt[i] += delta;
            float left = 1f - Mathf.Clamp01(dealt[i] / Slides), turned = State.IsShut ? In(TurnsAt(i), TurnsAt(i) + 0.5f, table.Since) : 0f;
            Vector3 seat = SeatOf(i), at = Vector3.Lerp(seat, cardFrom[i], left * left * left);
            if (turned > 0f && turned < 1f) at = Vector3.Lerp(seat, boss.Held(i % 2 == 0 ? 1 : 0), Hump(turned));
            Cards[i].SetLocalPositionAndRotation(at, Quaternion.Euler(0f, left * left * left * 220f + i * 9f - 12f, 180f * turned));
            if (State.IsShut && Passes(TurnsAt(i) + 0.45f, table.Since, delta)) Sound("Gamble card", seat, 1f, 0.8f);
        }
        bool isInHand = IsDealing && deck > 0.45f, isApart = isInHand && deck > Riffles && deck < Deals;
        for (int i = 0; i < DeckHalves.Length; i++)
        {
            Vector3 one = V(0f, 0.011f * i, 0f), wanted = isApart ? boss.Held(i == 0 ? 3 : 2) : isInHand ? boss.Held(3) + one : deckAt + one;
            DeckHalves[i].localPosition = Vector3.Lerp(DeckHalves[i].localPosition, wanted, ChoreKit.Near(isInHand ? 24f : 9f, delta));
            float bend = isApart && deck < Cuts ? (i == 0 ? -26f : 26f) : 0f;
            DeckHalves[i].localRotation = Quaternion.Slerp(DeckHalves[i].localRotation, Quaternion.Euler(0f, 0f, bend), ChoreKit.Near(12f, delta));
        }
    }

    // ---- What can be read on the table

    void Write()
    {
        // While his hands are before the middle slate there is nothing on it to read.
        bool isCovered = State.Game == GambleGame.Skulls && (State.Step == GambleStep.Runs || State.Step == GambleStep.Shows && table.Since - table.Teases < 2.3f);
        int money = Night.Now.State.Money, now = System.HashCode.Combine(money, State.Round, State.Step, State.IsShut, State.Game, State.Stake, State.Pick, (isCovered ? 3 : GambleTable.IsNight ? 2 : 1) + (State.Chip >= 0 ? 4 : 0));
        if (now == words) return;
        words = now;
        string purse = $"Purse: {money}";
        bool isChosen = State.Step is GambleStep.Laid or GambleStep.Picked;
        for (int i = 0; i < Slates.Length; i++)
        {
            var game = (GambleGame)i;
            Slates[i].Write(!GambleTable.IsNight || State.IsShut ? "THE HOUSE IS CLOSED"
                : State.Step == GambleStep.Open || State.Game != game && isChosen ? $"{Rule(game)}\n{purse}"
                : State.Game != game ? "One game at a time"
                : isCovered ? ""
                : State.Step == GambleStep.Shows ? State.Gain > 0 ? $"YOU WIN {State.Gain}\n{purse}" : State.Chip >= 0 ? $"NOTHING LOST\n{purse}" : $"YOU LOSE {-State.Gain}\n{purse}"
                : $"{(State.Chip >= 0 ? "ON THE HOUSE" : $"STAKE: {State.Stake}")}\n{Odds(game)}\n{(isChosen ? purse : State.Step == GambleStep.Points ? "Point at a skull" : "No more bets")}");
        }
        string Wins(GambleGame game, int pick) => !isChosen || State.Game != game ? "" : table.ProfitOf(pick) < 1 ? "\nbet more" : $"\nwins {table.ProfitOf(pick)}";
        Picks[0].Write("HIGHER" + Wins(GambleGame.Bones, GambleRules.Higher));
        Picks[1].Write("LOWER" + Wins(GambleGame.Bones, GambleRules.Lower));
        Picks[2].Write("MEAT" + Wins(GambleGame.Wheel, GambleRules.Red));
        Picks[3].Write("BONE" + Wins(GambleGame.Wheel, GambleRules.Bone));
        Picks[4].Write("EYE" + Wins(GambleGame.Wheel, GambleRules.Eye));
    }

    string Rule(GambleGame game) => game switch
    {
        GambleGame.Bones => $"HIGHER OR LOWER THAN {table.LastSum}?\nThe same is for the house",
        GambleGame.Skulls => "FOLLOW THE EYE\nIt pays two for one",
        _ => "WHERE DOES IT STOP?\nThe eye pays 11 for 1",
    };

    string Odds(GambleGame game) => game switch
    {
        GambleGame.Bones => $"There lay {table.LastSum}. Higher or lower?",
        GambleGame.Skulls => $"Find the eye and win {table.ProfitOf(0)}",
        _ => State.Step == GambleStep.Laid ? "Choose, then spin" : State.Step == GambleStep.Picked ? "Now spin the wheel" : $"Wins {table.ProfitOf(State.Pick)}",
    };
}
