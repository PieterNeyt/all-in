using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// He caught them all. Dinner is served in his own hall: the last of them comes on the table, he sits down, folds his napkin and laughs, until the bell of the front door rings. Then there are new guests, and he goes to let them in. After it everybody reads what now (EndPage).
public class LordDinner : LordFilm
{
    // When: the picture comes, the head stands and he lets go, he sits, the laugh, the bell, the lights of a car come, he sets his collar right, his words; the lights are out, he rises, sets a head straight, walks to the doors, they open, the last candle, and a laugh in the dark.
    const float Opens = 3f, Stands = 4.5f, Lets = 4.9f, Sits = 7.3f, Laughs = 9.9f, Bell = 14.4f, Lights = 15.1f, Tidies = 15.7f, Words = 16.5f, Out = 17.8f, Rises = 19f, Rights = 21.1f, Goes = 22.6f, Doors = 23.2f, Dark = 25.4f, Close = 26.5f, Ends = 28.2f;
    // In places of the hall. The end of the table where he sits, and the plates beside it, the last one first.
    const float TableHigh = 1f;
    static readonly Vector3 Sitting = new Vector3(0f, 0f, 10.55f);
    static readonly Vector3[] Places = { new Vector3(-0.93f, TableHigh, 8.53f), new Vector3(0.93f, TableHigh, 8.53f), new Vector3(-0.93f, TableHigh, 6.38f), new Vector3(0.93f, TableHigh, 6.38f) };
    // For the new ones a place is laid already.
    static readonly float[] Laid = { 4.23f, 2.08f, -0.07f, -2.22f };
    // The last of these keeps burning.
    static readonly Vector3[] Candles = { new Vector3(-0.42f, TableHigh, 5.1f), new Vector3(0.42f, TableHigh, 5.4f), new Vector3(0.45f, TableHigh, 7.3f), new Vector3(-0.45f, TableHigh, 7.5f), new Vector3(-1f, TableHigh, 9.6f), new Vector3(0.98f, TableHigh, 9.55f) };
    // What stands there in other nights, and the flames of the fire baskets.
    static readonly string[] Cleared = { "Flame 1", "Flame 2", "Flame 3", "Dining hall old place", "Dining hall candlestick", "Dining hall cover", "Chore plate", "Chore place candle", "Chair room guest" };

    // Nearly friendly at first, then too long, and at last too low for a man. The sound (BombRunSound) and his body both follow it.
    public static readonly DinnerLaugh.Ha[] Laugh =
    {
        H(0f, 0.13f, 116f, 0.12f), H(0.27f, 0.13f, 112f, 0.14f), H(0.54f, 0.13f, 106f, 0.12f),
        H(1.02f, 0.14f, 112f, 0.24f), H(1.26f, 0.14f, 108f, 0.3f), H(1.5f, 0.14f, 103f, 0.36f), H(1.74f, 0.15f, 98f, 0.42f),
        H(2.06f, 0.16f, 92f, 0.55f), H(2.31f, 0.16f, 86f, 0.65f), H(2.56f, 0.17f, 79f, 0.75f), H(2.82f, 0.18f, 72f, 0.85f), H(3.09f, 0.19f, 64f, 0.95f), H(3.38f, 0.2f, 56f, 1f),
        H(3.7f, 0.78f, 44f, 1f),
    };
    // Right behind whoever plays here.
    public static readonly DinnerLaugh.Ha[] Near = { H(0f, 0.26f, 52f, 0.5f), H(0.36f, 0.27f, 47f, 0.55f), H(0.76f, 0.6f, 41f, 0.6f) };
    static DinnerLaugh.Ha H(float at, float length, float pitch, float loud) => new DinnerLaugh.Ha { At = at, Length = length, Pitch = pitch, Loud = loud };

    public GameObject Plate, Candle, Napkin;

    protected override EndStage When => EndStage.Dinner;
    protected override float Lasts => Ends;
    protected override (float, string)[] Says => Array.Empty<(float, string)>();

    EndPage choice;

    protected override void Start()
    {
        base.Start();
        LastDay.Now.Begun += Chooses;
    }

    void OnDestroy()
    {
        if (LastDay.Now != null) LastDay.Now.Begun -= Chooses;
    }

    // Nothing is given back before somebody chose.
    void Chooses(EndStage stage)
    {
        if (stage == EndStage.Lost) choice = EndPage.OpenLost();
        else if (choice != null)
        {
            Destroy(choice.gameObject);
            (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
        }
    }

    protected override Sound[] Sounds => new[]
    {
        new Sound(0.35f, "Gerald step", 0.7f, 0.9f), new Sound(0.6f, "Shoe pat", 0.5f, 0.6f), new Sound(1.25f, "Gerald step", 0.85f, 0.9f), new Sound(1.5f, "Shoe pat", 0.6f, 0.55f), new Sound(2.15f, "Gerald step", 1f, 0.9f), new Sound(2.4f, "Shoe pat", 0.7f, 0.6f),
        new Sound(Stands, "Plate", 0.8f, 0.7f), new Sound(Stands + 0.02f, "Wet slap", 0.4f, 0.7f), new Sound(Lets + 0.3f, "Cloth slides", 0.4f),
        new Sound(Sits + 0.3f, "Cloth slides", 0.5f, 1.2f), new Sound(Sits + 1.1f, "Cloth slides", 0.4f, 1.4f),
        new Sound(Laughs, "Lord laughs", 1f),
        new Sound(DiesAt(0), "Candle dies", 0.5f), new Sound(DiesAt(3), "Candle dies", 0.5f), new Sound(DiesAt(6), "Candle dies", 0.5f), new Sound(DiesAt(8), "Candle dies", 0.6f), new Sound(DiesAt(10), "Candle dies", 0.6f),
        new Sound(Bell, "Bell", 1f), new Sound(Out - 3.3f, "Guests arrive", 0.9f), new Sound(Tidies + 0.1f, "Cloth slides", 0.6f, 1.1f), new Sound(Rises, "Chair scrapes", 0.7f, 0.9f), new Sound(Rises + 1.5f, "Chair scrapes", 0.5f, 1.05f), new Sound(Rights + 0.55f, "Plate", 0.4f, 0.8f), new Sound(Goes + 0.1f, "Gerald step", 0.8f), new Sound(Goes + 0.75f, "Gerald step", 0.65f), new Sound(Goes + 1.4f, "Gerald step", 0.5f), new Sound(Goes + 2.05f, "Gerald step", 0.4f),
        new Sound(Doors, "Door opens", 0.8f), new Sound(Dark, "Candle dies", 0.9f), new Sound(Close, "Lord laughs close", 1f),
    };

    Transform hall, napkin, left, right, last, chair;
    Vector3 chairAt;
    Quaternion lastTurn;
    // The flames that go out one after the other: first those on his chair, then those on the table.
    readonly List<Transform> flames = new List<Transform>();
    readonly List<Renderer> cleared = new List<Renderer>();
    readonly List<(Light lamp, float bright)> lamps = new List<(Light, float)>();
    Light[] glows;
    Light car, warm, beyond;
    RoomLight bounced;
    float power, lastTop;
    Image black;
    Text words;

    Vector3 W(Vector3 at) => hall.TransformPoint(at);
    Vector3 W(float x, float y, float z) => hall.TransformPoint(x, y, z);
    float Heading => hall.eulerAngles.y + 180f;

    // The one that stays is the last of the list.
    static float DiesAt(int i) => Laughs + 1.1f + i * 0.27f;

    protected override void Rooms(float t)
    {
        int behind = House.Now.Behind(NightRing.Dining, NightRing.ToHall, out int own);
        House.Now.Fly(NightRing.Dining, t < Doors ? Array.Empty<int>() : new[] { NightRing.DoorId(NightRing.Dining, NightRing.ToHall), NightRing.DoorId(behind, own) });
    }

    protected override void Set()
    {
        Room room = House.Now.Rooms[NightRing.Dining];
        hall = room.transform;
        foreach (Transform thing in room.GetComponentsInChildren<Transform>(true)) if (Cleared.Contains(thing.name)) cleared.AddRange(thing.GetComponentsInChildren<Renderer>(true));
        foreach (Light lamp in room.GetComponentsInChildren<Light>()) lamps.Add((lamp, lamp.intensity));
        bounced = room.GetComponent<RoomLight>();
        power = bounced.Power;
        flames.AddRange(room.GetComponentsInChildren<Transform>().Where(f => f.name == "Candle" && f.parent.name == "Dining hall host chair"));
        foreach (Vector3 at in Candles) flames.Add(Put(Candle, at, 0f).GetComponentsInChildren<Transform>().First(f => f.name == "Flame"));

        chair = room.GetComponentsInChildren<Transform>().First(f => f.name == "Dining hall host chair");
        chairAt = chair.localPosition;
        foreach (float z in Laid) foreach (float side in new[] { -1f, 1f }) Put(Plate, new Vector3(0.93f * side, TableHigh, z), side < 0f ? 90f : -90f);

        IReadOnlyList<int> served = LastDay.Now.State.Served;
        for (int i = 0; i < served.Count; i++)
        {
            Vector3 place = Places[i];
            Put(Plate, place, place.x < 0f ? 90f : -90f);
            Transform one = Serve(served[served.Count - 1 - i], place);
            if (i == 0) last = one;
        }
        lastTurn = last.rotation;
        lastTop = last.GetComponentInChildren<Renderer>().bounds.max.y - last.position.y;
        napkin = Put(Napkin, Vector3.zero, 0f);
        (left, right) = (napkin.Find("Half L"), napkin.Find("Half R"));

        glows = Array.ConvertAll(new[] { 5.3f, 7.4f, 9.4f }, z => Lamp(LightType.Point, W(0f, TableHigh + 0.55f, z), new Color(1f, 0.6f, 0.28f), 5.5f));
        car = Lamp(LightType.Spot, W(-6.4f, 3.4f, 3f), new Color(1f, 0.95f, 0.82f), 22f);
        (car.spotAngle, car.innerSpotAngle) = (26f, 14f);
        warm = Lamp(LightType.Spot, W(0f, 2.7f, -15f), new Color(1f, 0.72f, 0.42f), 40f);
        (warm.spotAngle, warm.innerSpotAngle) = (70f, 20f);
        warm.transform.rotation = Quaternion.LookRotation(W(0f, 0.6f, 2f) - warm.transform.position);
        House.MarkLamp(warm, NightRing.Dining);
        // What one sees through the open doors.
        beyond = Lamp(LightType.Point, W(0f, 3f, -34f), new Color(1f, 0.75f, 0.45f), 30f);
        House.MarkLamp(beyond, House.Now.Behind(NightRing.Dining, NightRing.ToHall, out _));
        // Nobody says it, so it is there without subtitles as well.
        words = Paper.Write(Paper.Screen("New guests", 5).transform, $"<size=18><color={Plan.Colors[(int)Speaker.Gerald]}>{Plan.Names[(int)Speaker.Gerald]}</color></size>\nNew guests.", 24, new Vector2(0f, -314f), new Vector2(600f, 70f), TextAnchor.MiddleCenter, Color.white);
        black = Paper.Block("Black", Paper.Screen("Dark", 3).transform, Vector2.zero, new Vector2(4000f, 2000f), Color.black);
        House.Mark(Stage, -1);
    }

    Transform Put(GameObject what, Vector3 at, float turn)
    {
        Transform one = Instantiate(what, Stage).transform;
        one.SetPositionAndRotation(W(at), hall.rotation * Quaternion.Euler(0f, turn, 0f));
        return one;
    }

    Light Lamp(LightType kind, Vector3 at, Color color, float range)
    {
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.SetParent(Stage, false);
        lamp.transform.position = at;
        (lamp.type, lamp.color, lamp.range, lamp.intensity) = (kind, color, range, 0f);
        return lamp;
    }

    // Upright on its plate, with the face to where he sits. Without blood it is a shoe of theirs.
    Transform Serve(int body, Vector3 place)
    {
        LordHeads.Trophy his = Him.Heads.Trophies[body];
        Transform one = new GameObject("Served").transform;
        one.SetParent(Stage, false);
        Transform thing = Instantiate((IsGory ? his.Head : his.Shoe).gameObject, one).transform;
        thing.gameObject.SetActive(true);
        thing.SetLocalPositionAndRotation(Vector3.zero, IsGory ? Quaternion.identity : Quaternion.Euler(-90f, 0f, 0f));
        one.rotation = hall.rotation * Quaternion.LookRotation(new Vector3(-Mathf.Sign(place.x) * 0.75f, 0f, IsGory ? 1f : 0.15f));
        one.position = W(place);
        Bounds all = thing.GetComponentInChildren<Renderer>().bounds;
        one.position += new Vector3(one.position.x - all.center.x, one.position.y + 0.014f - all.min.y, one.position.z - all.center.z);
        return one;
    }

    protected override void Clear()
    {
        foreach (Renderer part in cleared) part.forceRenderingOff = false;
        foreach ((Light lamp, float bright) in lamps) lamp.intensity = bright;
        foreach (Transform flame in flames) if (flame != null) foreach (Renderer part in flame.GetComponentsInChildren<Renderer>()) part.forceRenderingOff = false;
        bounced.Power = power;
        chair.localPosition = chairAt;
        cleared.Clear();
        lamps.Clear();
        flames.Clear();
        Destroy(black.canvas.gameObject);
        Destroy(words.canvas.gameObject);
    }

    // ---- What happens

    protected override void Play(float t, float delta)
    {
        foreach (Renderer part in cleared) part.forceRenderingOff = true;
        black.color = new Color(0f, 0f, 0f, 1f - Rise(t, Opens, 0.5f) + Rise(t, Dark, 0.12f));
        words.canvasRenderer.SetAlpha(Rise(t, Words, 0.4f) * (1f - Rise(t, Words + 1.6f, 2.2f)));
        if (t < Sits) Serves(t);
        else if (t < Rises) Dines(t);
        else if (t < Rights) Gets(t);
        else if (t < Goes) SetsRight(t);
        else Leaves(t);
        Burns(t);
    }

    static LordStance Rests => LordPoses.Of(LordPose.Stand, 0f, 0f, 0f, 0f, 0f);

    // From the side of the table: only his arm is there, and what he puts down.
    void Serves(float t)
    {
        float down = Rise(t, Opens, Stands - Opens), away = Rise(t, Lets, 0.9f);
        LordStance s = Rests;
        (s.Lean, s.Belly, s.Chest, s.Nod, s.Lids) = (26f, 12f, 12f, 16f, 0.2f);
        s = s.Right(new Vector3(-0.1f, -0.62f, 1.12f), new Vector3(-0.1f, -0.75f, 0.7f), new Vector3(-0.3f, -0.8f, -0.4f), Mathf.Lerp(0.85f, 0.12f, Rise(t, Lets - 0.1f, 0.3f)));
        Vector3 plate = W(Places[0]);
        Him.Prey = plate;
        Him.Show(s, W(-2.5f, 0f, 8.9f), hall.eulerAngles.y + 92f, 0f);
        Vector3 top = last.position + Vector3.up * lastTop, holds = top + Vector3.up * (0.03f + 0.34f * (1f - down) + 0.42f * away) + hall.TransformDirection(new Vector3(-0.12f * (1f - down) - 0.5f * away, 0f, 0f));
        Him.transform.position += holds - Him.GrabHand.position;
        // It comes along in his hand until it stands.
        last.GetChild(0).localPosition = last.InverseTransformVector(Vector3.up * (0.34f * (1f - down)) + hall.TransformDirection(new Vector3(-0.12f * (1f - down), 0f, 0f)));
        napkin.gameObject.SetActive(false);
    }

    void Dines(float t)
    {
        float laugh = t - Laughs, stops = Rise(t, Bell, 0.05f), kind = Rise(t, Tidies + 0.35f, 0.9f), tidies = Rise(t, Tidies, 0.45f) * (1f - Rise(t, Tidies + 1.35f, 0.4f));
        float beat = 0f, strong = Rise(laugh, 0.8f, 2.6f) * (1f - stops);
        foreach (DinnerLaugh.Ha ha in Laugh) if (laugh >= ha.At && laugh < ha.At + ha.Length + 0.06f) beat = Mathf.Max(beat, ha.Loud * Mathf.Clamp01(1f - (laugh - ha.At) / (ha.Length + 0.06f)));
        beat *= 1f - stops;
        LordStance s = Rests;
        // On his chair, with his feet under the table.
        (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest) = (0.72f, -0.5f, -2f - 7f * strong, 6f - 4f * strong + 5f * beat, 8f - 10f * strong + 8f * beat);
        // Along the table, one after the other.
        float looks = 26f * (Rise(t, Sits + 1.5f, 0.4f) - 2f * Rise(t, Sits + 2f, 0.5f) + Rise(t, Laughs + 0.2f, 0.7f));
        (s.Turn, s.Nod, s.Tilt) = (looks, Mathf.Lerp(14f, 4f, Rise(t, Sits + 1.3f, 0.4f)) - 16f * strong + 7f * beat, 9f * strong * Mathf.Sin(laugh * 1.7f) + 7f * stops * (1f - kind) + 9f * kind);
        (s.Jaw, s.Split, s.Beg, s.Lids) = (0.04f * (1f - kind) + 0.3f * strong + 0.6f * beat, strong * (0.05f + 0.13f * beat), kind + 0.35f * Rise(t, Laughs - 0.2f, 0.4f) * (1f - strong) * (1f - stops), 0.12f * (1f - stops) + 0.3f * kind);
        s.Looks = stops;
        Him.Pinned = Mathf.Lerp(0.35f, 1f, stops * (1f - kind));
        Him.Prey = View.transform.position;
        // The napkin first, then his hands on the edge of the table, and at last his collar.
        float folds = Rise(t, Sits + 0.35f, 0.75f), lays = Rise(t, Sits + 1.15f, 0.35f);
        Vector3 cloth = new Vector3(Mathf.Lerp(0.17f, 0.1f, folds), -0.42f - 0.14f * lays, 0.72f), rests = new Vector3(0.16f, -0.56f, 0.72f), collar = new Vector3(-0.15f, -0.08f, 0.36f);
        Vector3 hands = Vector3.Lerp(Vector3.Lerp(cloth, rests, Rise(t, Sits + 1.55f, 0.35f)), collar, tidies) + new Vector3(0f, 0.012f * beat, 0f);
        s = s.Hands(hands, Vector3.Slerp(new Vector3(-0.25f, -0.25f, 1f), new Vector3(-0.8f, 0.55f, 0.2f), tidies), Vector3.Slerp(new Vector3(-0.35f, -1f, 0f), new Vector3(0f, 0.1f, -1f), tidies), Mathf.Lerp(0.3f + 0.3f * strong, 0.62f, tidies));
        Him.Show(s, W(Sitting), Heading, 0f);

        napkin.gameObject.SetActive(true);
        Vector3 between = (Him.HandAt(0) + Him.HandAt(1)) / 2f + hall.TransformDirection(new Vector3(0f, 0f, -0.2f)), laid = W(0f, TableHigh + 0.008f, 9.62f);
        napkin.SetPositionAndRotation(Vector3.Lerp(new Vector3(between.x, Mathf.Max(between.y, laid.y), between.z), laid, lays), hall.rotation);
        left.localRotation = Quaternion.Euler(0f, 0f, -14f * (1f - folds));
        right.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(14f, 176f, folds));
    }

    // Out of his chair, aside, and the chair back in its place.
    void Gets(float t)
    {
        float up = Rise(t, Rises + 0.1f, 1f), aside = Rise(t, Rises + 1f, 0.6f), pushes = Rise(t, Rises + 1.5f, 0.45f);
        LordStance s = Rests;
        (s.Sink, s.Ahead, s.Beg, s.Lids, s.Jaw, s.Looks) = (Mathf.Lerp(0.72f, s.Sink, up), Mathf.Lerp(-0.5f, 0f, up), 1f, 0.35f, 0f, 0f);
        (s.Lean, s.Belly, s.Chest) = (20f * Mathf.Sin(up * Mathf.PI) + 3f, 6f, 8f);
        // One hand along on the back of the chair.
        s = s.Left(Vector3.Lerp(s.HandL, new Vector3(0.75f, -0.35f, -0.1f), aside), Vector3.Slerp(s.FingersL, new Vector3(0.6f, -0.2f, -0.4f), aside), Vector3.Slerp(s.PalmL, new Vector3(0f, -1f, 0f), aside), 0.3f);
        Him.Show(s, W(Sitting + new Vector3(-1.35f * aside, 0f, 0.1f * aside)), Heading, aside is > 0f and < 1f ? 1.2f : 0f);
        chair.localPosition = chairAt + new Vector3(0f, 0f, 0.3f * up - 0.75f * pushes);
    }

    // In passing: with two fingers on top, until it looks at the door.
    void SetsRight(float t)
    {
        float turns = Rise(t, Rights + 0.45f, 0.6f), away = Rise(t, Rights + 1.1f, 0.5f);
        LordStance s = Rests;
        (s.Lean, s.Belly, s.Chest, s.Nod, s.Lids, s.Beg) = (26f, 12f, 12f, 16f, 0.2f, 1f);
        s = s.Right(new Vector3(-0.1f, -0.62f, 1.12f), new Vector3(-0.1f, -0.75f, 0.7f), new Vector3(-0.3f, -0.8f, -0.4f), 0.45f - 0.3f * away);
        Him.Prey = last.position;
        Him.Show(s, W(-2.5f, 0f, 8.9f), hall.eulerAngles.y + 92f, 0f);
        last.rotation = Quaternion.Slerp(lastTurn, hall.rotation * Quaternion.LookRotation(new Vector3(0.45f, 0f, -1f)), turns);
        Vector3 holds = last.position + Vector3.up * (lastTop + 0.03f + 0.4f * away) - hall.TransformDirection(new Vector3(0.4f * away, 0f, 0f));
        Him.transform.position += holds - Him.GrabHand.position;
    }

    // Behind the chairs, to whoever is at the door.
    void Leaves(float t) => Him.Show(LordPose.Walk, W(-2.7f, 0f, 6.6f - 2.1f * (t - Goes)), Heading, 2.1f);

    // One flame after the other, and with them what they light. The hall itself is nearly dark.
    void Burns(float t)
    {
        foreach ((Light lamp, float bright) in lamps) lamp.intensity = bright * (lamp.name == "Moon behind the host" ? 0.8f : 0.12f);
        bounced.Power = power * 0.16f;
        var lit = new float[glows.Length];
        for (int i = 0; i < flames.Count; i++)
        {
            bool isLast = i == flames.Count - 1;
            float goes = isLast ? Dark : DiesAt(i), burns = Mathf.Clamp01((goes - t) * 9f), licks = 0.85f + 0.3f * Mathf.PerlinNoise(t * 5f, i * 5f);
            flames[i].localScale = new Vector3(1f, licks, 1f) * Mathf.Max(burns, 0.001f);
            foreach (Renderer part in flames[i].GetComponentsInChildren<Renderer>()) part.forceRenderingOff = burns <= 0f;
            int own = i - (flames.Count - Candles.Length);
            if (own >= 0) lit[own / 2] += 0.5f * burns * licks;
        }
        for (int i = 0; i < glows.Length; i++) glows[i].intensity = 2.6f * lit[i];

        // They come up the drive: through the windows of the one side, over him, and there they stay until they are switched off.
        float by = 0.72f * Rise(t, Lights, 1.7f);
        car.intensity = t < Out ? 700f * Mathf.Sin(by * Mathf.PI) : 0f;
        float opens = Rise(t, Doors + 0.1f, 1.4f) * (t < Dark ? 1f : 0f);
        (warm.intensity, beyond.intensity) = (3200f * opens, t < Dark ? 1500f : 0f);
        car.transform.rotation = Quaternion.LookRotation(W(Mathf.Lerp(-3.4f, 3f, by), 1.9f, 11.2f) - car.transform.position);

        Vector3 face = Him.Face;
        if (t < Sits)
        {
            (Key.transform.position, Key.color, Key.range, Key.intensity) = (W(-0.2f, 1.75f, 9.3f), new Color(1f, 0.66f, 0.36f), 4f, 1.5f);
            (Him.Sheen.intensity, Him.Rim.intensity) = (0f, 1.2f);
            Him.Rim.transform.position = W(-1.6f, 2f, 7.6f);
            return;
        }
        // From below, as the candles before him do, and cold from the window behind him.
        float left = Mathf.Lerp(0.35f, 1f, lit[2]) * (1f - Rise(t, Dark, 0.1f));
        (Key.transform.position, Key.color, Key.range, Key.intensity) = (W(0.4f, 1.6f, 9.4f), new Color(1f, 0.62f, 0.32f), 4.5f, 3.6f * left);
        (Him.Sheen.transform.position, Him.Sheen.intensity) = (face + hall.TransformDirection(new Vector3(-0.8f, 0.1f, -0.9f)), 2.4f * left);
        (Him.Rim.transform.position, Him.Rim.intensity) = (face + hall.TransformDirection(new Vector3(0.7f, 0.6f, 0.7f)), t < Doors ? 4.5f : 3f);
    }

    // ---- From where it is seen

    protected override void Shot(float t, out Vector3 at, out Quaternion turn, out float wide)
    {
        Vector3 looks;
        if (t < Sits)
        {
            // Close to the last one, and then back until the others are there too.
            float back = Rise(t, Lets + 0.3f, Sits - Lets - 0.5f);
            (at, looks, wide) = (Vector3.Lerp(new Vector3(-0.3f, 1.34f, 9.75f), new Vector3(0.05f, 1.62f, 10.5f), back), Vector3.Lerp(new Vector3(-0.92f, 1.2f, 8.5f), new Vector3(0f, 1.1f, 7.6f), back), Mathf.Lerp(38f, 46f, back));
        }
        else if (t < Bell)
        {
            float near = Rise(t, Sits, Bell - Sits);
            (at, looks, wide) = (Vector3.Lerp(new Vector3(0.05f, 1.85f, 4.5f), new Vector3(0.02f, 2.05f, 8.1f), near), new Vector3(0f, Mathf.Lerp(1.8f, 2.25f, near), 10.9f), Mathf.Lerp(36f, 33f, near));
        }
        else if (t < Rises) (at, looks, wide) = (new Vector3(0.06f, 2.2f, 8.95f), new Vector3(0f, 2.16f, 10.9f), 42f);
        else if (t < Rights) (at, looks, wide) = (new Vector3(0.35f, 1.8f, 5.7f), new Vector3(-0.35f, Mathf.Lerp(1.75f, 2.05f, Rise(t, Rises + 0.1f, 1f)), 10.9f), 48f);
        else if (t < Goes) (at, looks, wide) = (new Vector3(-0.3f, 1.34f, 9.75f), new Vector3(-0.92f, 1.2f, 8.5f), 38f);
        // It stays behind at the table.
        else (at, looks, wide) = (Vector3.Lerp(new Vector3(0f, 1.62f, 10.4f), new Vector3(0f, 1.58f, 10.15f), Rise(t, Goes, Dark - Goes)), new Vector3(-0.55f, 1.25f, -8f), 37f);
        (at, turn) = (W(at), Quaternion.LookRotation(W(looks) - W(at)));
    }
}
