using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using static FilmTrack;

// The end: exactly those who got out walk through the hall, out of the great door, down the steps and into the morning. Then the sheet (EndPage) over the last picture.
// A prefab in Resources with its own ground, castle, sky and sun, far away from the rooms; the hall of the game comes to stand in it. Origin on the ground below the front of the castle, which looks to -z. Made by BombRunSetup.
[DefaultExecutionOrder(50)]
public class WalkOut : MonoBehaviour
{
    public const string Path = "Morning";
    // Its number for SkipVote.
    public const int Number = 42;
    // In seconds: when each shot begins. The last one goes on under the sheet.
    const float Near = 7.6f, Last = 11.4f, SheetAt = 14f, Whitens = 0.9f;
    const float Speed = 1.5f, Stops = 16f, Begins = -3.1f, EyeHigh = 1.62f;
    // The hinge of a leaf, in degrees: the wind blew them back, and flat against the walls of the way out.
    const float Ajar = 24f, Wide = 88f;
    // The steps of the castle, see its model: from where they go down, how deep and how high one is.
    const float Foot = -20.2f, Top = -15.58f, High = 3f, StepDeep = 0.42f;
    public static readonly Vector3 Away = new Vector3(4000f, 0f, 0f);
    // Where the hall stands behind the front of the castle, as in the opening.
    static readonly Vector3 HallAt = new Vector3(0f, 3.02f, -10.45f);
    // Whoever plays here in the middle, the others left and right of him where he sees them, and the last one ahead.
    static readonly Vector2[] Spots = { new Vector2(-0.95f, -1.25f), new Vector2(0.95f, -1.45f), new Vector2(-0.25f, -2.9f) };

    static ResourceRequest loading;
    static WalkOut ready;

    // Key: on their faces, because the wall of the yard keeps the sun off them.
    public Light Sun, Sky, Key;
    public Air Air;
    public Material Heaven;
    public Color SkyLight, SideLight, GroundLight;
    public UnityEngine.Rendering.Volume Look;

    readonly List<TripDouble> people = new List<TripDouble>();
    readonly List<Vector2> places = new List<Vector2>();
    TripDouble me;
    Renderer[] real;
    Puffs mist;
    UnityEngine.UI.Image white;
    float since;
    bool isLast;

    public bool IsLast => since >= SheetAt;

    // From when the chase begins, every frame: loading it at the bang stops the picture. Asleep until it is morning.
    public static void Prepare()
    {
        loading ??= Resources.LoadAsync<GameObject>(Path);
        if (ready != null || !loading.isDone) return;
        var asleep = new GameObject("Morning asleep");
        asleep.SetActive(false);
        ready = Instantiate((GameObject)loading.asset, Away, Quaternion.identity, asleep.transform).GetComponent<WalkOut>();
    }

    public static WalkOut Open(int outside)
    {
        Prepare();
        WalkOut scene = ready;
        scene.transform.SetParent(null, true);
        for (int body = 0; body < Crew.Most; body++)
        {
            if (!NightRules.Has(outside, body)) continue;
            var one = new TripDouble((Speaker)body);
            bool isMe = body == Crew.Now.Me;
            if (isMe) scene.me = one;
            scene.places.Add(isMe ? Vector2.zero : Spots[scene.people.Count - (scene.me == null ? 0 : 1)]);
            scene.people.Add(one);
        }
        return scene;
    }

    void Start()
    {
        foreach (TripDouble one in people) one.Root.transform.SetParent(transform, false);
        // The suns of the night would shine here too.
        foreach (Light one in FindObjectsByType<Light>()) if (one.type == LightType.Directional && one != Sun && one != Sky) one.enabled = false;
        House.Now.Stand(NightRing.Hall, transform.TransformPoint(HallAt), transform.rotation);
        House.Now.Air.enabled = false;
        // Dust between them and whoever looks.
        GreatDoor.Now.GetComponent<BangScene>().enabled = false;
        // Seen from inside it was the morning; now there is one.
        foreach (Renderer part in GreatDoor.Now.PorchSolid.transform.parent.GetComponentsInChildren<Renderer>()) part.enabled = false;
        real = FindObjectsByType<Player>(FindObjectsInactive.Include).SelectMany(p => p.GetComponentsInChildren<Renderer>(true)).ToArray();
        (RenderSettings.skybox, RenderSettings.sun, RenderSettings.ambientMode) = (Heaven, Sun, AmbientMode.Trilight);
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (SkyLight, SideLight, GroundLight);
        Camera view = Crew.Now.View;
        (view.clearFlags, view.farClipPlane) = (CameraClearFlags.Skybox, 1200f);
        mist = new Puffs(26, new Color(0.62f, 0.42f, 0.25f), 0.25f);
        // As in the films before it: only what comes over the picture stays.
        foreach (Canvas other in FindObjectsByType<Canvas>()) if (other.renderMode == RenderMode.ScreenSpaceOverlay && other.sortingOrder < 4) other.enabled = false;
        // Out of the light in the doorway.
        white = Paper.Block("White", Paper.Screen("Morning light", 40).transform, Vector2.zero, new Vector2(4000f, 2000f), new Color(1f, 0.93f, 0.8f, 1f));
        SkipVote.Now.Begin(Number);
        Mixer.Here.Prepare(new[] { "Morning birds" });
    }

    void OnDestroy()
    {
        mist?.Gone();
        loading = null;
    }

    static float Ground(float z) => z <= Foot ? 0f : z >= Top ? High : Mathf.Ceil((z - Foot) / (Top - Foot) * 11f) / 11f * High;
    static float Slope(float z) => Mathf.Lerp(0f, High, (z - Foot + StepDeep * 0.5f) / (Top - Foot));

    void LateUpdate()
    {
        since += Time.deltaTime;
        if (since < Last && SkipVote.Now.IsSkipped) since = Last;
        if (since >= Last && !isLast)
        {
            isLast = true;
            SkipVote.Now.End();
        }
        Crew.Now.Mine.HasControl = false;
        Mixer.Here.Hold(1f);
        // The own body and those of the others wait in the doorway, unseen.
        Crew.Now.Mine.Place(GreatDoor.Now.transform.TransformPoint(0f, 0.05f, -2f), 180f, 0f);
        foreach (Renderer part in real) if (part != null) part.forceRenderingOff = true;
        Swing();
        View();
        for (int i = 0; i < people.Count; i++) Walk(people[i], i);
        float isOut = Outdoors;
        Look.weight = isOut;
        bool isMet = since >= Near && since < Last;
        float middle = Begins - Speed * since;
        Key.enabled = since < Last;
        Key.transform.localPosition = isMet ? new Vector3(2.2f, Ground(middle) + 2.6f, middle - 5f) : new Vector3(0f, High + 3.4f, Mathf.Max(middle + 1.5f, HallAt.z + 1.5f));
        (Air.Indoors, Sky.enabled) = (isOut < 0.5f, isOut >= 0.5f);
        Air.Set();
        Mixer.Here.Place(isOut < 0.5f ? null : "Yard");
        Mixer.Here.Keep("Morning birds", Crew.Now.View.transform, Mathf.Lerp(0.25f, 0.8f, isOut) * Rise(since, 0.6f, 2f));
        if (!isMet) Mist();
        white.color = new Color(1f, 0.93f, 0.8f, 1f - Rise(since, 0.1f, Whitens));
    }

    // 0 in the hall, 1 past the way through the wall.
    float Outdoors => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HallAt.z, Top + 1.5f, transform.InverseTransformPoint(Crew.Now.View.transform.position).z));

    // The great door itself, out into the morning.
    void Swing()
    {
        GreatDoor door = GreatDoor.Now;
        float wide = Mathf.Lerp(Ajar, Wide, Rise(since, 0.8f, 1.7f));
        (door.LeafL.localRotation, door.LeafR.localRotation, door.Flash.enabled) = (Quaternion.Euler(0f, wide, 0f), Quaternion.Euler(0f, -wide, 0f), false);
    }

    // Everybody stops at last at the foot of the steps, and looks at the sun.
    void Walk(TripDouble who, int i)
    {
        // Through his own eyes until everybody is outside.
        who.Root.SetActive(who != me || since >= Near);
        Vector2 spot = places[i];
        float late = 0.25f * i, gone = Speed * Mathf.Min(since, Stops), begins = Begins + spot.y;
        float leg = who.Walker.Legs[0].Lower.localPosition.magnitude + who.Walker.Legs[0].End.localPosition.magnitude, stride = leg * 1.2f, moving = 1f - Rise(since, Stops - 0.6f, 0.6f), wave = gone / stride * 2f * Mathf.PI;
        Vector3 At(float far) => new Vector3(spot.x, 0f, begins - far);
        Vector3 On(Vector3 at) => transform.TransformPoint(new Vector3(at.x, Ground(at.z), at.z));
        Quaternion heading = Quaternion.LookRotation(Vector3.back);
        var feet = new Vector3[2];
        var heels = new float[2];
        for (int k = 0; k < 2; k++)
        {
            float phase = gone / stride + k * 0.5f, n = Mathf.Floor(phase), t = Mathf.Clamp01((phase - n) / 0.42f);
            Vector3 side = heading * Vector3.right * who.Walker.Apart(k);
            Vector3 Plant(float step) => On(At((step + 0.71f - k * 0.5f) * stride) + side);
            Vector3 from = Plant(n - 1f), to = Plant(n);
            feet[k] = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * (0.1f * leg + 0.5f * Mathf.Abs(from.y - to.y)));
            heels[k] = 34f * moving * (phase - n < 0.42f ? 1f - Mathf.SmoothStep(0f, 1f, t / 0.7f) : Mathf.SmoothStep(0f, 1f, (phase - n - 0.62f) / 0.38f));
            feet[k] += (Vector3.back * 0.07f + Vector3.up * 0.075f) * (heels[k] / 45f);
        }
        Vector3 at = At(gone);
        Vector3 place = transform.TransformPoint(new Vector3(at.x, Mathf.Clamp(Slope(at.z), 0f, High), at.z));
        // Tired, and out of breath.
        float breath = Mathf.Sin(since * 3.1f + i * 2f);
        who.Walker.Stand(place, heading, feet[0], feet[1], Quaternion.Euler(7f - 5f * Rise(since, Near + 1f, 1.5f) + breath, Mathf.Sin(wave) * 4f * moving, Mathf.Cos(wave) * 2f * moving), 0.004f * breath);
        for (int k = 0; k < 2; k++)
        {
            who.Walker.Legs[k].End.rotation *= Quaternion.Euler(heels[k], 0f, 0f);
            who.Walker.Open(k);
            who.Walker.Hand(k, who.Walker.Hanging(k) + Vector3.back * (Mathf.Sin(wave + k * Mathf.PI) * -0.15f * moving));
        }
        // One hand before the sun.
        float shades = Rise(since, Near + 0.3f + 0.35f * i, 0.7f) * (1f - Rise(since, Last + 1.2f + 0.3f * i, 0.8f));
        Vector3 brow = who.Head.TransformPoint(0.05f, 0.27f, 0.2f);
        if (shades > 0f) who.Walker.Has(1, Vector3.Lerp(who.Walker.Hanging(1), brow, shades), Quaternion.Slerp(heading, heading * Quaternion.LookRotation(new Vector3(0f, 0.3f, 1f), new Vector3(0.9f, 0f, 0.2f)), shades), false);
        // Inside he looks aside at whoever comes along, and then at the sun.
        if (since < Near) who.LookAt(Crew.Now.View.transform.position, 0.85f * Glance(spot.x));
        else who.LookAt(who.Head.position - Sun.transform.forward * 20f + Vector3.up * (1f - shades), 0.8f * Rise(since, Near + 0.4f + late, 1.4f));
    }

    // First the one on the left and then the one on the right.
    float Glance(float side)
    {
        float from = side < 0f ? 2.6f : 4.6f;
        return Rise(since, from, 0.6f) * (1f - Rise(since, from + 1.1f, 0.6f));
    }

    void View()
    {
        Vector3 at, looks;
        float wide, middle = Begins - Speed * since;
        if (since < Near)
        {
            float bob = Settings.CalmCamera.IsOn ? 0f : 0.022f * Mathf.Sin(since * 11f), aside = Settings.CalmCamera.IsOn ? 0f : 0.45f;
            float around = 0f;
            foreach (Vector2 place in places) if (Mathf.Abs(place.x) > 0.5f) around += Mathf.Sign(place.x) * aside * Glance(place.x);
            at = new Vector3(0f, High + EyeHigh + bob, middle);
            (looks, wide) = (at + new Vector3(Mathf.Sin(around), -0.03f, -Mathf.Cos(around)), 62f);
        }
        else if (since < Last)
        {
            float t = (since - Near) / (Last - Near), up = Mathf.SmoothStep(0f, 1f, t);
            // Before them and back up to the door, with the hall behind it.
            (at, looks, wide) = (new Vector3(1.1f - 0.5f * t, 2.3f + 1.9f * up, -24.5f - 4f * t), new Vector3(0f, Mathf.Lerp(4.1f, 3.6f, up), -14f), 40f);
        }
        else
        {
            float t = 1f - Mathf.Exp(-(since - Last) * 0.16f);
            // Over their shoulders to where they go.
            (at, looks, wide) = (new Vector3(-1.9f + 0.7f * t, 4.1f + 0.7f * t, -16.4f + 0.6f * t), new Vector3(0.4f, 1.6f + 1.9f * t, -44f), 50f);
        }
        Camera view = Crew.Now.View;
        Vector2 hand = Settings.CalmCamera.IsOn ? Vector2.zero : new Vector2(Mathf.Sin(since * 0.9f) + 0.5f * Mathf.Sin(since * 2.1f), Mathf.Sin(since * 1.1f + 1f)) * 0.16f;
        view.transform.SetPositionAndRotation(transform.TransformPoint(at), Quaternion.LookRotation(looks - at) * Quaternion.Euler(hand.x, hand.y, 0f));
        view.fieldOfView = wide;
    }

    // Low over the yard.
    void Mist()
    {
        Camera view = Crew.Now.View;
        mist.Draw(view, -1, i =>
        {
            float a = Own(i, 3f), b = Own(i, 4f);
            return (transform.TransformPoint(new Vector3((a - 0.5f) * 34f + 0.5f * Mathf.Sin(since * 0.2f + i), 0.5f + 0.5f * b, -23f - 20f * b)), 6f + 4f * a, 0.32f);
        });
    }
}
