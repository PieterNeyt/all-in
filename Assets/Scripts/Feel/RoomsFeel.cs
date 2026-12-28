using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// The rooms that are seen feel him before anybody sees him: flames bow away and lamps shiver, what hangs trembles, glass rings and dust falls at his steps.
// Nothing is sent; it follows from where he is. After everything that moves these things or sets the lamps itself.
[DefaultExecutionOrder(48)]
public class RoomsFeel : MonoBehaviour
{
    // Seconds in which a room begins to feel him and forgets him.
    const float Begins = 0.8f, Forgets = 2f;
    // Of a flame: degrees, how much its way strays, and how much of it and of the light is lost.
    const float Bows = 100f, Lowest = 76f, Strays = 35f, Sinks = 0.35f, Dims = 1.5f, Darkest = 0.85f, Bounces = 0.7f;
    // After a step: how fast the tremble dies, how much of it is there without one, and how often something rings.
    const float Calms = 2.2f, Always = 0.3f, RingRest = 0.45f, RingLeast = 0.1f, TrickleRest = 2.6f;
    // Softer than his steps.
    const float RingSoft = 0.1f, RingLoud = 0.42f, DustLoud = 0.4f;

    // How one room feels him. From: where it comes from, him or the door he is behind; Before: the metres he has to walk to there.
    class Felt
    {
        public Vector3 From;
        public float Before, Now, Luck = 1f;
        public RoomLight Bounced;
        public bool IsMoved;
    }

    // By number of the room; null where there is none.
    public FeelPlaces[] Rooms;
    public Mesh Dust;
    public Material Clay;

    Felt[] felt;
    HunterHeard heard;
    readonly FallingDust falling = new FallingDust();
    Light[] shivering;
    float[] less, own;
    int count;
    float shake, untilRing, untilTrickle;

    static float Danger => Night.Now.Danger;

    void Awake()
    {
        felt = Array.ConvertAll(Rooms, r => r == null ? null : new Felt());
        int most = 0;
        foreach (FeelPlaces room in Rooms) if (room != null) most += room.Lamps.Length;
        (shivering, less, own) = (new Light[most], new float[most], new float[most]);
    }

    void Start()
    {
        for (int i = 0; i < Rooms.Length; i++) if (Rooms[i] != null) felt[i].Bounced = Rooms[i].GetComponent<RoomLight>();
        Mixer.Here.Prepare(new[] { "Glass trembles", "Iron trembles", "Dust trickle" });
        heard = Hunter.Now.GetComponent<HunterHeard>();
        heard.Stepped += Step;
        House.Now.Him.Stepped += Step;
        Tune.Text("Night/The rooms feel him", () => $"{felt[House.Now.Here].Now:0.00}, from {felt[House.Now.Here].Before:0.0} m", this);
    }

    void OnDestroy()
    {
        if (heard != null) heard.Stepped -= Step;
        if (House.Now != null && House.Now.Him != null) House.Now.Him.Stepped -= Step;
    }

    // The lamps have owners of their own (clock, midnight, dread), so they are only less while the picture is made.
    void OnEnable()
    {
        RenderPipelineManager.beginContextRendering += Take;
        RenderPipelineManager.endContextRendering += GiveBack;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginContextRendering -= Take;
        RenderPipelineManager.endContextRendering -= GiveBack;
    }

    void Take(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < count; i++)
        {
            own[i] = shivering[i].intensity;
            shivering[i].intensity = own[i] * (1f - less[i]);
        }
    }

    void GiveBack(ScriptableRenderContext context, List<Camera> cameras)
    {
        for (int i = 0; i < count; i++) shivering[i].intensity = own[i];
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        shake *= Mathf.Exp(-Calms * delta);
        (count, untilRing, untilTrickle) = (0, untilRing - delta, untilTrickle - delta);
        falling.Step(delta);
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            bool isShown = House.Now.Rooms[i].IsShown;
            felt[i].Now = !isShown ? 0f : IsNear(i, felt[i]) ? Mathf.MoveTowards(felt[i].Now, 1f, delta / Begins) : Mathf.MoveTowards(felt[i].Now, 0f, delta / Forgets);
            if (isShown) falling.Draw(House.Now.Rooms[i], i, Dust, Clay);
            if (felt[i].Now > 0f)
            {
                Bow(Rooms[i], felt[i]);
                float lost = Shiver(Rooms[i], felt[i]);
                // NightClock sets it again in every frame, but not in the bedroom.
                if (i != Night.Now.Bedroom) felt[i].Bounced.Power *= 1f - Bounces * lost;
                Tremble(Rooms[i], felt[i], shake);
                felt[i].IsMoved = true;
            }
            else if (felt[i].IsMoved)
            {
                Tremble(Rooms[i], felt[i], 0f);
                // Not every time from the same place on.
                (felt[i].IsMoved, felt[i].Luck) = (false, Random.Range(0.85f, 1.15f));
            }
        }
    }

    // In this room, or behind one of its doors.
    static bool IsNear(int room, Felt felt)
    {
        HunterState him = Hunter.Now.State;
        if (him.Mood == HunterMood.Away) return false;
        if (him.At.Room == room)
        {
            (felt.From, felt.Before) = (him.At.At, 0f);
            return true;
        }
        bool isNear = false;
        for (int port = 0; port < House.Ports(room); port++)
        {
            if (House.Now.Behind(room, port, out int behind) != him.At.Room) continue;
            float before = Vector3.Distance(House.Now.PortOf(him.At.Room, behind).At, him.At.At) + (House.Now.IsDoorOpen(room, port) ? 0f : FeelRules.ShutDoor);
            if (before > FeelRules.Reach(Danger) * felt.Luck || isNear && before > felt.Before) continue;
            (felt.From, felt.Before, isNear) = (House.Now.PortOf(room, port).At, before, true);
        }
        return isNear;
    }

    static float Strength(Felt felt, Vector3 at)
    {
        Vector3 way = at - felt.From;
        way.y = 0f;
        return felt.Now * FeelRules.Strength((felt.Before + way.magnitude) / felt.Luck, Danger);
    }

    // Comes and goes, as breath against it.
    static float Gust(float seed) => 0.45f + 0.75f * Mathf.PerlinNoise(Time.time * 0.9f, seed);

    // Over what Flicker did in this frame.
    static void Bow(FeelPlaces room, Felt felt)
    {
        for (int i = 0; i < room.Fires.Length; i++)
        {
            float strength = Strength(felt, room.Fires[i].At);
            if (strength == 0f) continue;
            Vector3 way = room.transform.TransformDirection(room.Fires[i].At - felt.From);
            way.y = 0f;
            float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg + (Mathf.PerlinNoise(Time.time * 0.5f, i * 9f) * 2f - 1f) * Strays;
            Transform[] flames = room.Fires[i].Flicker.Flames;
            for (int k = 0; k < flames.Length; k++)
            {
                float lick = Mathf.PerlinNoise(Time.time * 7f, i * 7f + k * 3f), bow = strength * Gust(i * 7f + k * 0.4f) * (0.7f + 0.6f * lick);
                flames[k].rotation = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(Mathf.Min(bow * Bows, Lowest), 0f, 0f) * Quaternion.Euler(0f, -turn, 0f) * flames[k].rotation;
                flames[k].localScale *= 1f - Sinks * strength * lick;
            }
        }
    }

    // Gives how much of the light of the room is gone.
    float Shiver(FeelPlaces room, Felt felt)
    {
        float lost = 0f;
        for (int i = 0; i < room.Lamps.Length; i++)
        {
            float strength = Strength(felt, room.Lamps[i].At);
            if (strength == 0f) continue;
            float flutter = Mathf.PerlinNoise(Time.time * 9f, i * 5f);
            (shivering[count], less[count]) = (room.Lamps[i].Lamp, Mathf.Min(strength * Gust(i * 7f) * (0.35f + 0.9f * flutter) * Dims, Darkest));
            lost += less[count++];
        }
        return room.Lamps.Length == 0 ? 0f : lost / room.Lamps.Length;
    }

    static void Tremble(FeelPlaces room, Felt felt, float shake)
    {
        for (int i = 0; i < room.Hangs.Length; i++)
        {
            FeelPlaces.Hanging one = room.Hangs[i];
            float much = one.Swing * Strength(felt, one.At) * (Always + (1f - Always) * shake), at = Time.time * one.Pace + i * 1.7f;
            float across = Mathf.Sin(at) * 0.7f + Mathf.Sin(at * 1.73f) * 0.3f, along = Mathf.Sin(at * 1.31f + 1f) * 0.5f;
            if (one.IsCloth) (across, along) = (-0.5f - 0.5f * across, along * 0.3f);
            one.On.localRotation = one.Rest * Quaternion.Euler(much * across, 0f, much * along);
        }
    }

    // On every computer, also from a room that does not stand here.
    void Step()
    {
        shake = 1f;
        int here = House.Now.Here;
        if (Rooms[here] == null || felt[here].Now == 0f) return;
        FeelPlaces room = Rooms[here];
        if (room.Rings.Length > 0) Ring(here, room);
        Vector4 top = room.Ceiling[Random.Range(0, room.Ceiling.Length)];
        float strength = Strength(felt[here], top);
        if (Random.value > strength) return;
        falling.Fall(here, top, strength);
        if (untilTrickle > 0f) return;
        Mixer.Here.Play("Dust trickle", House.Now.World(new RoomSpot(here, top)), DustLoud * strength);
        untilTrickle = TrickleRest;
    }

    void Ring(int here, FeelPlaces room)
    {
        FeelPlaces.Ringing ring = room.Rings[Random.Range(0, room.Rings.Length)];
        float strength = Strength(felt[here], ring.At);
        if (untilRing <= 0f && strength > RingLeast && Random.value < 0.3f + strength)
        {
            AudioSource source = Mixer.Here.Play(ring.IsGlass ? "Glass trembles" : "Iron trembles", House.Now.World(new RoomSpot(here, ring.At)), Mathf.Lerp(RingSoft, RingLoud, strength));
            source.pitch = Random.Range(0.92f, 1.08f);
            untilRing = RingRest;
        }
    }
}
