using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Plays the plan: everything follows from one clock, so any moment can be shown.
public class Opening : MonoBehaviour
{
    // Any less and the van drives through the right gate.
    const float GatesOpen = 88f;
    const float Hold = 0.7f;

    public Drive Van;
    public Camera Eye;
    public Transform[] Heads; // in the order of Speaker
    public Vector3[] HeadTurns;
    public Face[] Faces, WalkingFaces;
    public Walker[] Walkers;
    public GameObject[] Seated;
    public Transform Host, Tailgate;
    public Vector3 HostPlace, HostAtDoor;
    public Walker HostWalker;
    public Manners Manners;
    public Transform[] Doors;
    public Transform[] Gates; // left, right
    public Light[] Lamps;
    public Light[] Fires;
    public Transform[] Flames, Candles;
    public GameObject Hall;
    public UnityEngine.Rendering.Volume Look;
    public float LampLight;
    public Light PeopleLight;
    public float PeopleBright = 4.2f;
    public Text Words, Title;
    public Image Box, Black;
    public CanvasGroup Review;
    public AudioSource World, Voices;

    float time;

    void Start()
    {
        World.Play();
        Voices.Play();
    }

    void Update()
    {
        time += Time.deltaTime;
        // The sound leads when a slow frame makes the picture fall behind.
        if (World.isPlaying && Mathf.Abs(World.time - time) > 0.08f) time = World.time;
        Show(Mathf.Min(time, Plan.Duration));
    }

    public void Show(float at)
    {
        int index = Plan.ShotIndex(at);
        Shot shot = Plan.Shots[index];
        float distance = Plan.DistanceAt(at), shake = Plan.PaceAt(at);
        Van.Place(distance, shake);
        Eye.fieldOfView = shot.Zoom;
        if (shot.View == View.Behind) Van.Follow(Eye.transform, distance, shake);
        else
        {
            float through = Mathf.InverseLerp(shot.Start, index + 1 < Plan.Shots.Length ? Plan.Shots[index + 1].Start : Plan.Duration, at);
            Vector3 from = Vector3.Lerp(shot.From, shot.FromEnd, through), to = shot.ToEnd == Vector3.zero ? shot.To : Vector3.Lerp(shot.To, shot.ToEnd, Mathf.SmoothStep(0f, 1f, through * 1.4f));
            if (shot.View == View.Van) (from, to) = (Van.transform.TransformPoint(from), Van.transform.TransformPoint(to));
            // In the van the camera leans along with the van, otherwise everybody seems to shiver.
            Eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from, shot.View == View.Van ? Van.transform.up : Vector3.up));
        }
        for (int i = 0; i < 2; i++) Gates[i].localRotation = Quaternion.Euler(0f, (i == 0 ? GatesOpen : -GatesOpen) * (1f - Plan.GateAt(at)), 0f);
        for (int i = 0; i < 2; i++) Doors[i].localRotation = Quaternion.Euler(0f, (i == 0 ? 1f : -1f) * Plan.DoorsAt(at), 0f);
        Tailgate.localRotation = Quaternion.Euler(-Plan.TailgateAt(at), 0f, 0f);
        // The lamps at the door lose their courage for a second.
        bool isFailing = at > Plan.LightsFail && at < Plan.LightsFail + 1.3f;
        foreach (Light lamp in Lamps) lamp.intensity = LampLight * (isFailing ? Mathf.PerlinNoise(at * 14f, 3f) > 0.52f ? 0.9f : 0.06f : 0.92f + 0.16f * Mathf.PerlinNoise(at * 5f, 1f));
        PeopleLight.intensity = PeopleBright * (isFailing && Mathf.PerlinNoise(at * 14f, 3f) <= 0.52f ? 0.2f : 1f);
        for (int i = 0; i < Candles.Length; i++)
        {
            // A draught: all of them duck together with the lamps, each in its own way.
            bool isDucking = isFailing && Mathf.PerlinNoise(at * 14f, 3f) + (Mathf.PerlinNoise(at * 20f, i * 3.7f) - 0.5f) * 0.3f < 0.52f;
            float lick = Mathf.PerlinNoise(at * 6f, i * 5f), high = isDucking ? 0.12f : 0.8f + lick * 0.5f;
            Candles[i].localScale = new Vector3(isDucking ? 0.35f : 1.05f - lick * 0.15f, high, isDucking ? 0.35f : 1.05f - lick * 0.15f);
            Candles[i].localRotation = Quaternion.Euler(isFailing ? -38f * Mathf.PerlinNoise(at * 9f, i) : Mathf.PerlinNoise(at * 3f, i) * 14f - 7f, 0f, Mathf.PerlinNoise(at * 3f, i * 2f) * 14f - 7f);
        }
        // Larger than the castle around it, so it is only there while the camera looks at the doors from close by.
        Hall.SetActive(at > Plan.EngineOff && at < Plan.DoorsShut);
        for (int i = 0; i < Fires.Length; i++) Fires[i].intensity = 6f + 7f * Mathf.PerlinNoise(at * 6f, i * 7f);
        for (int i = 0; i < Flames.Length; i++)
        {
            float lick = Mathf.PerlinNoise(at * 7f, i * 5f);
            Flames[i].localScale = new Vector3(1.1f - lick * 0.25f, 0.75f + lick * 0.7f, 1.1f - lick * 0.25f);
            Flames[i].localRotation = Quaternion.Euler(Mathf.PerlinNoise(at * 3f, i) * 16f - 8f, at * 160f + i * 70f, 0f);
        }
        if (Look.sharedProfile.TryGet(out DepthOfField blur))
        {
            blur.active = shot.Focus > 0f;
            blur.focusDistance.value = Vector3.Distance(shot.From, shot.To) * shot.Focus - (shot.Focus == 1f ? Vector3.Distance(shot.From, shot.FromEnd) * Mathf.InverseLerp(shot.Start, index + 1 < Plan.Shots.Length ? Plan.Shots[index + 1].Start : Plan.Duration, at) : 0f);
        }
        Move(at);
        Walk(at);
        Write(at);
        Title.color = new Color(1f, 0.93f, 0.8f, Mathf.Clamp01(at - 1.4f) * Mathf.Clamp01(5.3f - at));
        float shown = Ease((at - Plan.ReviewShown) / 0.3f) * Ease((Plan.ReviewGone - at) / 0.3f);
        Review.alpha = shown;
        var card = (RectTransform)Review.transform;
        card.anchoredPosition = new Vector2(300f, 200f + 40f * (1f - shown));
        card.localScale = Vector3.one * 1.4f;
        Black.color = new Color(0f, 0f, 0f, at < Plan.DoorsShut ? Mathf.Clamp01(1f - at / 1.8f) : 1f);
    }

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // Where everybody turns to for everybody else, in degrees: driver, nerd, tourist, bro, host. Fixed, because whoever sits right behind you is as much to the left as to the right.
    static readonly float[,] Looks =
    {
        { 0f, 22f, 13f, 18f, 0f },
        { -32f, 0f, -34f, -28f, 0f },
        { 6f, 24f, 0f, 38f, 5f },
        { -24f, -6f, -38f, 0f, -5f },
        { 0f, 0f, 0f, 0f, 0f },
    };

    static float Chance(float seed) => Mathf.Abs(Mathf.Sin(seed * 127.1f + 3.7f) * 43758.5453f) % 1f;

    // Eyes jump and then rest. Never a slide.
    static Vector2 Dart(float at, float seed)
    {
        float t = at / 1.15f + seed * 0.37f, n = Mathf.Floor(t), arrived = Ease((t - n) * 16f);
        Vector2 Spot(float k) => Chance(k + seed * 9f) < 0.45f ? Vector2.zero : new Vector2(Chance(k * 1.7f + seed) * 14f - 7f, Chance(k * 2.3f + seed) * 7f - 4f);
        return Vector2.Lerp(Spot(n - 1f), Spot(n), arrived);
    }

    static float Blink(float at, float seed)
    {
        float t = at + seed * 1.3f, n = Mathf.Floor(t / 2.9f), since = t - n * 2.9f - Chance(n + seed) * 2.2f;
        return Ease(since / 0.06f) * Ease((0.2f - since) / 0.1f);
    }

    // Whoever talks opens the mouth on every syllable; the eyes of the rest go to them first, the heads follow.
    void Move(float at)
    {
        int line = Plan.LineAt(at);
        for (int i = 0; i < Heads.Length; i++)
        {
            float talk = 0f, since = 0f, seed = i * 13f, look = 0f, target = 0f, open = 0f, round = 0f;
            bool isHost = i == (int)Speaker.Host;
            if (line >= 0)
            {
                Line now = Plan.Lines[line];
                since = at - now.Start;
                float before = line == 0 ? 0f : Looks[i, (int)Plan.Lines[line - 1].Who], after = Looks[i, (int)now.Who];
                look = Mathf.Lerp(before, after, Ease((since - 0.1f) / 0.75f));
                target = Mathf.Lerp(before, after, Ease(since / 0.12f));
                if ((int)now.Who == i)
                {
                    talk = Ease((since + 0.2f) / 0.4f) * Ease((now.Length + 0.4f - since) / 0.5f);
                    (open, round) = Plan.MouthAt(line, since);
                }
            }
            var idle = new Vector3(Mathf.PerlinNoise(at * 0.35f, seed) - 0.5f, Mathf.PerlinNoise(at * 0.3f, seed + 5f) - 0.5f, Mathf.PerlinNoise(at * 0.3f, seed + 9f) - 0.5f);
            // The host tilts further than a neck should.
            float tilt = isHost ? 22f * Ease(Mathf.InverseLerp(Plan.Midnight - 0.3f, Plan.Unload - 0.4f, at)) * (at < Plan.Unload ? 1f : 0.35f) : talk * Mathf.Sin(since * 2.1f) * 4f, nod = talk * Mathf.Sin(since * 3.3f) * 2.5f;
            Heads[i].localRotation = Quaternion.Euler(0f, look, 0f) * Quaternion.Euler(HeadTurns[i]) * Quaternion.Euler(idle.x * 4f + nod, idle.y * 7f, idle.z * 4f + tilt);
            Vector2 eyes = isHost ? Vector2.zero : Dart(at, seed) + new Vector2(Mathf.Clamp(target - look, -22f, 22f) + Mathf.Clamp(target * 0.3f, -9f, 9f), 0f);
            // The host does not blink. Not once.
            Faces[i].Show(open, round, isHost ? talk * 0.6f : talk * (0.35f + 0.5f * Mathf.Abs(Mathf.Sin(since * 1.9f))) + (since < 1.2f && line >= 0 && Plan.Lines[line].Text.EndsWith("?") ? 0.4f : 0f), eyes, isHost ? 0f : Blink(at, seed));
        }
        ShowHost(at);
    }

    void ShowHost(float at)
    {
        Walk way = System.Array.Find(Plan.Walks, w => w.Who == Speaker.Host);
        Host.gameObject.SetActive(at < Plan.DoorsShut);
        if (at >= way.Start) HostWalker.Show(way, at);
        else
        {
            Vector3 place = at >= Plan.Stairs ? HostAtDoor : HostPlace;
            // Turns to the door before the first step.
            float leaving = Ease((at - way.Start + 0.7f) / 0.7f);
            Quaternion heading = Quaternion.Slerp(Quaternion.Euler(0f, at >= Plan.Stairs ? 262f : 180f, 0f), Quaternion.LookRotation(way.At(0.3f) - way.At(-0.3f)), leaving);
            HostWalker.Stand(place, heading, place + heading * Vector3.left * 0.09f, place + heading * Vector3.right * 0.09f, Quaternion.identity);
            // The head follows everybody who walks past, a little too far.
            if (at >= Plan.Leave) HostWalker.Head.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-35f, 78f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Plan.Leave, way.Start - 0.7f, at))) * (1f - leaving), 0f) * HostWalker.Head.localRotation;
        }
        Manners.Show(at);
    }

    // Out of the van and into the castle. Others play this: the ones in the van stay seated.
    void Walk(float at)
    {
        bool isSeen = at >= Plan.Unload && at < Plan.DoorsShut, isUnpacking = at < Plan.Stairs;
        foreach (GameObject friend in Seated) friend.SetActive(at < Plan.Unload);
        foreach (Walker walker in Walkers)
        {
            walker.gameObject.SetActive(isSeen);
            foreach (Transform item in walker.Cases) item.gameObject.SetActive(isSeen);
        }
        if (!isSeen) return;
        Walker Of(Speaker who) => System.Array.Find(Walkers, w => w.Who == who);
        if (isUnpacking) Unpacking.Show(Of(Speaker.Driver), Of(Speaker.Bro), Of(Speaker.Tourist), Of(Speaker.Nerd), Tailgate, at - Plan.Unload);
        int line = Plan.LineAt(at);
        for (int i = 0; i < Walkers.Length; i++)
        {
            Walker walker = Walkers[i];
            if (!isUnpacking)
            {
                walker.Show(System.Array.FindLast(Plan.Walks, w => w.Who == walker.Who && w.Start <= at), at);
                walker.Head.localRotation = Quaternion.Euler(-10f + Mathf.Sin(at * 0.9f + i * 2f) * 4f, Mathf.Sin(at * 0.7f + i * 1.7f) * 16f, Mathf.Sin(at * 0.8f + i) * 3f);
            }
            (float open, float round) = Plan.Lines[line].Who == walker.Who ? Plan.MouthAt(line, at - Plan.Lines[line].Start) : (0f, 0f);
            WalkingFaces[i].Show(Mathf.Max(open, 0.1f), round, isUnpacking ? 0f : 0.7f, Dart(at, i * 5f + 2f), Blink(at, i * 5f + 2f));
        }
    }

    void Write(float at)
    {
        int line = Plan.LineAt(at);
        bool isShown = line >= 0 && at < Plan.Lines[line].Start + Plan.Lines[line].Length + Hold;
        Words.enabled = Box.enabled = isShown;
        if (!isShown) return;
        Line now = Plan.Lines[line];
        // The rest of the sentence is already there, unseen, so nothing jumps.
        int shown = Mathf.Clamp(Mathf.CeilToInt((at - now.Start) / now.Length * now.Text.Length), 0, now.Text.Length);
        Words.text = $"<size=17><b><color={Plan.Colors[(int)now.Who]}>{Plan.Names[(int)now.Who]}</color></b></size>\n{now.Text.Substring(0, shown)}<color=#00000000>{now.Text.Substring(shown)}</color>";
    }
}
