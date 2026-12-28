using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Plays the plan with whoever is there: everything follows from one clock, so any moment can be shown. Intro lets it play in the game, film.sh records it.
public class Opening : MonoBehaviour
{
    // Any less and the van drives through the right gate.
    const float GatesOpen = 88f;
    const float Hold = 0.7f;
    // The music, the engine and the wind while somebody talks.
    const float UnderTalk = 0.5f;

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
    public AudioSource World;
    // The steps and cases of each of them, in the order of Speaker.
    public AudioSource[] Voices;
    // Everything that is said comes out of this one, in the order of DriveTalk.Lines.
    public AudioSource Speech;
    public AudioClip[] Said;
    public AudioClip Case;

    float time;
    // Who sits in the van, and in whose seat each of them sits.
    readonly bool[] isHere = { true, true, true, true, true };
    readonly int[] seats = { 0, 1, 2, 3, 4 };
    // The numbers of the lines that are said by those who are here.
    int[] said = Of(new[] { 0, 1, 2, 3 });
    int spoken = -1, moved;

    public float At => time;
    // It stands still from this second on, and here the sound stops.
    [NonSerialized] public float Last = Plan.Duration;
    [NonSerialized] public float Loudness = 1f;

    bool IsHere(Speaker who) => isHere[(int)who];

    // Only these are in the van. Before Play.
    public void Take(int[] crew)
    {
        for (int i = 0; i < Crew.Most; i++) isHere[i] = crew.Contains(i);
        said = Of(crew);
        // Somebody has to drive.
        if (!IsHere(Speaker.Driver))
        {
            int first = crew.Min();
            seats[first] = (int)Speaker.Driver;
            Transform driver = Seated[first].transform;
            driver.localPosition += Plan.Seats[0] - Plan.Seats[first];
            Rest(driver, true);
        }
        Show(0f);
    }

    Walker[] Unloading => Unpacking.Order(Walkers.Where(w => IsHere(w.Who)).ToArray());

    static int[] Of(int[] crew) => DriveTalk.For(crew).SelectMany(t => t.Lines).ToArray();

    // The arms of somebody who sits: at the wheel or in the lap.
    public static void Rest(Transform friend, bool isDriving)
    {
        foreach (string side in new[] { " L", " R" })
        {
            float inward = side == " L" ? 1f : -1f;
            Limb(friend, "Upper arm" + side).localRotation = Quaternion.Euler(isDriving ? -52f : -22f, 0f, inward * -4f);
            Limb(friend, "Lower arm" + side).localRotation = Quaternion.Euler(isDriving ? -30f : -50f, 0f, inward * 14f);
        }
    }

    static Transform Limb(Transform friend, string name) => friend.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    void Awake() => enabled = false;

    public void Play()
    {
        enabled = true;
        foreach (AudioSource voice in Voices) voice.Play();
        World.Play();
    }

    void Update()
    {
        time += Time.deltaTime;
        // The sound leads when a slow frame makes the picture fall behind.
        if (World.isPlaying && Mathf.Abs(World.time - time) > 0.08f) time = World.time;
        Show(Mathf.Min(time, Last));
        int line = LineAt(time);
        World.volume = Loudness * Mathf.Lerp(1f, UnderTalk, TalkAt(time));
        for (int i = 0; i < Voices.Length; i++) Voices[i].volume = isHere[i] ? Loudness : 0f;
        Speech.volume = Loudness;
        float[] cases = Unpacking.StartsOf(Unloading);
        if (moved < cases.Length && time >= Plan.Unload + cases[moved] / Unpacking.Pace)
        {
            moved++;
            Speech.PlayOneShot(Case);
        }
        if (line == spoken) return;
        spoken = line;
        Speech.PlayOneShot(Said[line]);
    }

    // How much somebody is talking, without hard edges.
    float TalkAt(float at)
    {
        float most = 0f;
        foreach (int i in said)
        {
            Line line = DriveTalk.Lines[i];
            most = Mathf.Max(most, Mathf.Min(Mathf.InverseLerp(line.Start - 0.35f, line.Start - 0.05f, at), Mathf.InverseLerp(line.Start + line.Length + 0.5f, line.Start + line.Length, at)));
        }
        return most;
    }

    int LineAt(float at)
    {
        int last = Array.FindLastIndex(said, line => DriveTalk.Lines[line].Start <= at);
        return last < 0 ? -1 : said[last];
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
        // Beside the driver, or small between the two in front: never over a face.
        bool isTwoInFront = IsHere(Speaker.Driver) && IsHere(Speaker.Nerd);
        card.anchoredPosition = new Vector2(isTwoInFront ? -10f : -300f, (isTwoInFront ? 262f : 200f) + 40f * (1f - shown));
        card.localScale = Vector3.one * (isTwoInFront ? 1f : 1.4f);
        Black.color = new Color(0f, 0f, 0f, at < Plan.DoorsShut ? 0f : 1f);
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

    // The radio is in the middle in front, and only talks with whoever drives alone.
    float Toward(int from, Speaker who) => who == Speaker.Radio ? Looks[0, 1] : Looks[seats[from], seats[(int)who]];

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
        int line = LineAt(at), before = said.LastOrDefault(l => l < line);
        for (int i = 0; i < Heads.Length; i++)
        {
            float talk = 0f, since = 0f, seed = i * 13f, look = 0f, target = 0f, open = 0f, round = 0f;
            bool isHost = i == (int)Speaker.Host;
            if (line >= 0)
            {
                Line now = DriveTalk.Lines[line];
                since = at - now.Start;
                float from = line == said[0] ? 0f : Toward(i, DriveTalk.Lines[before].Who), after = Toward(i, now.Who);
                look = Mathf.Lerp(from, after, Ease((since - 0.1f) / 0.75f));
                target = Mathf.Lerp(from, after, Ease(since / 0.12f));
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
            Faces[i].Show(open, round, isHost ? talk * 0.6f : talk * (0.35f + 0.5f * Mathf.Abs(Mathf.Sin(since * 1.9f))) + (since < 1.2f && line >= 0 && DriveTalk.Lines[line].Text.EndsWith("?") ? 0.4f : 0f), eyes, isHost ? 0f : Blink(at, seed));
        }
        ShowHost(at);
    }

    void ShowHost(float at)
    {
        Walk way = Plan.HostWalk;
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
        for (int i = 0; i < Seated.Length; i++) Seated[i].SetActive(isHere[i] && at < Plan.Unload);
        foreach (Walker walker in Walkers)
        {
            bool isShown = isSeen && IsHere(walker.Who);
            walker.gameObject.SetActive(isShown);
            foreach (Transform item in walker.Cases) item.gameObject.SetActive(isShown);
        }
        if (!isSeen) return;
        if (isUnpacking) Unpacking.Show(Unloading, Tailgate, at - Plan.Unload);
        int place = 0, count = Walkers.Count(w => IsHere(w.Who));
        int line = LineAt(at);
        for (int i = 0; i < Walkers.Length; i++)
        {
            Walker walker = Walkers[i];
            if (!IsHere(walker.Who)) continue;
            if (!isUnpacking)
            {
                int mine = Plan.PlaceInRow(place++, count);
                walker.Show(at < Plan.Leave ? Plan.Climb(mine) : Plan.Enter(mine), at);
                walker.Head.localRotation = Quaternion.Euler(-10f + Mathf.Sin(at * 0.9f + i * 2f) * 4f, Mathf.Sin(at * 0.7f + i * 1.7f) * 16f, Mathf.Sin(at * 0.8f + i) * 3f);
            }
            (float open, float round) = line >= 0 && DriveTalk.Lines[line].Who == walker.Who ? Plan.MouthAt(line, at - DriveTalk.Lines[line].Start) : (0f, 0f);
            WalkingFaces[i].Show(Mathf.Max(open, 0.1f), round, isUnpacking ? 0f : 0.7f, Dart(at, i * 5f + 2f), Blink(at, i * 5f + 2f));
        }
    }

    void Write(float at)
    {
        int line = LineAt(at);
        bool isShown = line >= 0 && at < DriveTalk.Lines[line].Start + DriveTalk.Lines[line].Length + Hold;
        Words.enabled = Box.enabled = isShown;
        if (!isShown) return;
        Line now = DriveTalk.Lines[line];
        // The rest of the sentence is already there, unseen, so nothing jumps.
        int shown = Mathf.Clamp(Mathf.CeilToInt((at - now.Start) / now.Length * now.Text.Length), 0, now.Text.Length);
        Words.text = $"<size=17><b><color={Plan.Colors[(int)now.Who]}>{Plan.Names[(int)now.Who]}</color></b></size>\n{now.Text.Substring(0, shown)}<color=#00000000>{now.Text.Substring(shown)}</color>";
    }
}
