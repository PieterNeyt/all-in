using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// What the way home looks like: the mirror, the mist in which the engine dies, who stands in the road, the morning after it, and who eats on the back seat.
// Everything follows from the distance, so both computers show the same.
[DefaultExecutionOrder(30)]
public class HomeShow : MonoBehaviour
{
    const int Wide = 384, High = 128, MirrorEvery = 3;
    const float MostAside = 45f, HostHigh = 4.2f, FaceZoom = 27f, BlackIn = 0.07f;
    // In metres along the road. It is black until Lit and again from Hit: in between he stands in the light, and after it nobody does.
    public const float MistFrom = 380f, Coughs = 438f, Dark = 462f, Lit = 479f, Hit = 496.5f, Over = 510f, Catches = 517f, StandsAt = 500f, TurnsAt = HomeGame.RustleAt + 78f;
    const float Silence = 1.55f, Thicker = 0.014f, BeforeLight = 0.3f, LightBy = 675f, ChewsFrom = HomeGame.RustleAt + 44f;

    [Serializable]
    public struct Weather
    {
        public Color Mist, Glow, Sky, Equator, Ground, Sun;
        public float Density, Light;
    }

    public HomeGame Game;
    public Home Story;
    public HostHands Hands;
    public Camera MirrorEye;
    public Renderer Mirror;
    public Transform Papers, BackSeat;
    public Air Air;
    public Light Sun;
    public Weather Night, Morning;
    public HostActor Actor;
    // In the middle of the road, with his face to the van.
    public Transform InTheRoad;
    // Between the front seats, for when the mirror shows who sits behind them.
    public Transform InsideEye;
    public Light[] Lamps;
    public Image Black;

    int rustles;
    RenderTexture picture;
    HomeSpot spot = (HomeSpot)(-1);
    Quaternion papersRest, mirrorRest;
    readonly List<(AudioSource source, AudioClip clip, Transform on)> riding = new List<(AudioSource, AudioClip, Transform)>();
    float[] power;
    float before, black, runs = 1f;
    float untilRustle;

    // The mist comes down and the music knows it. Not once he is gone.
    public static float DreadAt(float distance) => distance > MistFrom && distance < Hit ? 0.55f * Mathf.InverseLerp(MistFrom, Dark, distance) : 0f;

    void Start()
    {
        before = Game.Distance;
        power = Array.ConvertAll(Lamps, l => l.intensity);
        mirrorRest = Mirror.transform.parent.localRotation;
        picture = new RenderTexture(Wide, High, 24) { name = "Mirror" };
        MirrorEye.targetTexture = picture;
        MirrorEye.enabled = false;
        Mirror.material.mainTexture = picture;
        papersRest = Papers.localRotation;
        Mixer.Here.Place("Van");
    }

    void OnDestroy() => picture.Release();

    void Update()
    {
        float at = Game.Distance;
        HomeSpot now = HomeGame.SpotAt(at);
        spot = now;
        bool isBack = now == HomeSpot.BackSeat, isInRoad = at >= Dark && at < Over;
        Actor.Elsewhere = isInRoad ? new HostActor.Standing { At = InTheRoad.position, Turn = InTheRoad.eulerAngles.y } : (HostActor.Standing?)null;
        Meet(at);
        Hear(isBack);
        before = at;
        (Hands.IsUnseen, Hands.Wave, Hands.Seat, Hands.IsEating) = (now == HomeSpot.Gone && !isInRoad, isBack ? 0 : 1, isBack ? BackSeat : null, isBack);
        // Until they met him it stays night. After it the sun comes, as if nothing happened.
        float t = at < Over ? BeforeLight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HomeGame.GateFrom, Over, at)) : Mathf.Lerp(BeforeLight, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Over, LightBy, at)));
        float thick = at < Over ? Mathf.InverseLerp(MistFrom, Dark, at) : 1f - Mathf.InverseLerp(Over, Over + 40f, at);
        (Sun.intensity, Sun.color) = (Mathf.Lerp(Night.Light, Morning.Light, t), Color.Lerp(Night.Sun, Morning.Sun, t));
        RenderSettings.ambientSkyColor = Color.Lerp(Night.Sky, Morning.Sky, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(Night.Equator, Morning.Equator, t);
        RenderSettings.ambientGroundColor = Color.Lerp(Night.Ground, Morning.Ground, t);
        (Air.Mist, Air.Glow, Air.Density) = (Color.Lerp(Night.Mist, Morning.Mist, t), Color.Lerp(Night.Glow, Morning.Glow, t), Mathf.Lerp(Night.Density, Morning.Density, t) + Thicker * thick);
        // The mist lies in the valley, not above the castle.
        Air.Floor = Game.Van.transform.position.y;
        Air.Set();
        // Somebody looks for the sandwich.
        Papers.localRotation = papersRest * Quaternion.Euler(0f, 0f, isBack ? Mathf.Sin(Time.time * 11f) * 3f * Mathf.PerlinNoise(Time.time * 2f, 0f) : 0f);
    }

    // Just now, by driving. Not by a jump.
    bool Passed(float place) => before < place && Game.Distance >= place && Game.Distance - before < 20f;

    // The van gives up in the mist. When its lights come back he stands there, and then he does not.
    void Meet(float at)
    {
        if (Passed(Coughs)) Ride("Van coughs", Mirror.transform);
        if (Passed(Dark)) Mixer.Here.Frighten("Scare jumps", Silence);
        if (Passed(Hit + 3f)) Ride("Van door", Papers);
        if (Passed(Over - 9f)) Ride("Van starts", Mirror.transform);
        bool isBlack = at >= Dark && at < Lit || at >= Hit && at < Over;
        float was = black;
        black = Mathf.MoveTowards(black, isBlack ? 1f : 0f, Time.deltaTime / BlackIn);
        // Before and after this the picture belongs to HomeScreen.
        if (black > 0f || was > 0f) (Black.enabled, Black.color) = (black > 0f, new Color(0f, 0f, 0f, black));
        // Three slow dips, never a flicker.
        float dips = at >= Coughs && at < Dark ? 1f - 0.75f * Mathf.Pow(Mathf.Sin(Mathf.InverseLerp(Coughs, Dark, at) * Mathf.PI * 3f), 2f) : 1f;
        for (int i = 0; i < Lamps.Length; i++) Lamps[i].intensity = power[i] * dips;
        bool isRunning = at < Dark || at >= Catches;
        runs = Mathf.MoveTowards(runs, isRunning ? dips : 0f, Time.deltaTime * (isRunning ? 1.2f : 3f));
        if (at >= Over && at < Over + 30f) Mixer.Here.Hold(0.5f);
        riding.RemoveAll(r => !r.source.isPlaying || r.source.clip != r.clip);
        foreach (var (source, _, on) in riding) source.transform.position = on.position;
    }

    // A sound of the mixer stays where it began, and the van would leave it behind.
    void Ride(string sound, Transform on)
    {
        AudioSource source = Mixer.Here.Play(sound, on.position);
        riding.Add((source, source.clip, on));
    }

    // The engine, and only when nobody waves any more a tune that is right for once, until the mist. Then paper.
    void Hear(bool isBack)
    {
        Mixer mixer = Mixer.Here;
        float speed = Game.State.IsDriving ? HomeGame.SpeedAt(Game.Distance) : 0f;
        mixer.Keep("Van engine", Game.Van.transform, (isBack ? 0.45f : 0.7f) * runs, Mathf.Lerp(0.72f, 1.25f, speed / 11f) * Mathf.Lerp(0.6f, 1f, runs));
        mixer.Keep("Van rolls", Game.Van.transform, Mathf.InverseLerp(0f, 11f, speed) * (isBack ? 0.4f : 0.75f) * runs, Mathf.Lerp(0.8f, 1.1f, speed / 11f));
        mixer.Piece(spot == HomeSpot.Gone && (Game.Distance < MistFrom || Game.Distance >= Over) || isBack ? "Music safe" : null);
        if (!isBack) return;
        untilRustle -= Time.deltaTime;
        // Not with a full mouth.
        if (untilRustle > 0f || Mixer.IsTalking()) return;
        Ride(Game.Distance > ChewsFrom ? "Somebody chews" : "Paper rustles", Papers);
        untilRustle = rustles++ == 0 ? 2.2f : UnityEngine.Random.Range(1.8f, 4f);
    }

    // It always finds him, and he is never any smaller. Nobody touched the mirror.
    void LateUpdate()
    {
        float turning = Mathf.InverseLerp(TurnsAt, TurnsAt + 6f, Game.Distance);
        Mirror.transform.parent.localRotation = mirrorRest * Quaternion.Euler(Mathf.Sin(turning * Mathf.PI) * 9f, 0f, Mathf.Sin(turning * Mathf.PI * 2f) * 4f);
        bool isDrawn = Time.frameCount % MirrorEvery == 0;
        if (MirrorEye.enabled != isDrawn) MirrorEye.enabled = isDrawn;
        if (!isDrawn) return;
        Transform van = Game.Van.transform;
        if (Game.Distance >= TurnsAt)
        {
            MirrorEye.transform.SetPositionAndRotation(InsideEye.position, Quaternion.LookRotation(Hands.Gait.Walker.Head.position + van.up * 0.03f - InsideEye.position, van.up));
            MirrorEye.fieldOfView = FaceZoom;
            return;
        }
        // Whoever sits right behind them is not in it yet.
        bool isEmpty = spot >= HomeSpot.Gone;
        Vector3 to = Story.Spots[(int)spot].position + Vector3.up * 1.2f - MirrorEye.transform.position;
        float aside = isEmpty ? 0f : Mathf.Clamp(Vector3.SignedAngle(-van.forward, new Vector3(to.x, 0f, to.z), Vector3.up), -MostAside, MostAside);
        float up = isEmpty ? 0f : Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        Quaternion wanted = Quaternion.Euler(-up, Quaternion.LookRotation(-van.forward).eulerAngles.y + aside, 0f);
        MirrorEye.transform.rotation = Quaternion.Slerp(MirrorEye.transform.rotation, wanted, 0.25f);
        float zoom = isEmpty ? 26f : Mathf.Clamp(2f * Mathf.Atan(HostHigh / to.magnitude) * Mathf.Rad2Deg, 7f, 32f);
        MirrorEye.fieldOfView = Mathf.Lerp(MirrorEye.fieldOfView, zoom, 0.12f);
    }
}
