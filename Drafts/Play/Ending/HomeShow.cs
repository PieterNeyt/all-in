using System;
using UnityEngine;

// What the way home looks like: the mirror, the morning that comes slowly, and what can be heard from the back seat.
[DefaultExecutionOrder(30)]
public class HomeShow : MonoBehaviour
{
    const int Wide = 384, High = 128, MirrorEvery = 3;
    const float MostAside = 45f, HostHigh = 4.2f;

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

    RenderTexture picture;
    HomeSpot spot = (HomeSpot)(-1);
    Quaternion papersRest;

    void Start()
    {
        picture = new RenderTexture(Wide, High, 24) { name = "Mirror" };
        MirrorEye.targetTexture = picture;
        MirrorEye.enabled = false;
        Mirror.material.mainTexture = picture;
        papersRest = Papers.localRotation;
    }

    void OnDestroy() => picture.Release();

    void Update()
    {
        HomeSpot now = HomeGame.SpotAt(Game.Distance);
        if (now != spot && now == HomeSpot.BackSeat) Mixer.Here.Play("Cloth slides", Papers.position, 0.35f);
        spot = now;
        bool isBack = now == HomeSpot.BackSeat;
        (Hands.IsUnseen, Hands.Wave, Hands.Seat) = (now == HomeSpot.Gone, isBack ? 0 : 1, isBack ? BackSeat : null);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HomeGame.GateFrom, HomeGame.End, Game.Distance));
        (Sun.intensity, Sun.color) = (Mathf.Lerp(Night.Light, Morning.Light, t), Color.Lerp(Night.Sun, Morning.Sun, t));
        RenderSettings.ambientSkyColor = Color.Lerp(Night.Sky, Morning.Sky, t);
        RenderSettings.ambientEquatorColor = Color.Lerp(Night.Equator, Morning.Equator, t);
        RenderSettings.ambientGroundColor = Color.Lerp(Night.Ground, Morning.Ground, t);
        (Air.Mist, Air.Glow, Air.Density) = (Color.Lerp(Night.Mist, Morning.Mist, t), Color.Lerp(Night.Glow, Morning.Glow, t), Mathf.Lerp(Night.Density, Morning.Density, t));
        // The mist lies in the valley, not above the castle.
        Air.Floor = Game.Van.transform.position.y;
        Air.Set();
        // Somebody looks for the sandwich.
        Papers.localRotation = papersRest * Quaternion.Euler(0f, 0f, isBack ? Mathf.Sin(Time.time * 11f) * 3f * Mathf.PerlinNoise(Time.time * 2f, 0f) : 0f);
    }

    // It always finds him, and he is never any smaller. Nobody touched the mirror.
    void LateUpdate()
    {
        bool isDrawn = spot < HomeSpot.BackSeat && Time.frameCount % MirrorEvery == 0;
        if (MirrorEye.enabled != isDrawn) MirrorEye.enabled = isDrawn;
        if (!isDrawn) return;
        Transform van = Game.Van.transform;
        Vector3 to = Story.Spots[(int)spot].position + Vector3.up * 1.2f - MirrorEye.transform.position;
        float aside = spot == HomeSpot.Gone ? 0f : Mathf.Clamp(Vector3.SignedAngle(-van.forward, new Vector3(to.x, 0f, to.z), Vector3.up), -MostAside, MostAside);
        float up = spot == HomeSpot.Gone ? 0f : Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        Quaternion wanted = Quaternion.Euler(-up, Quaternion.LookRotation(-van.forward).eulerAngles.y + aside, 0f);
        MirrorEye.transform.rotation = Quaternion.Slerp(MirrorEye.transform.rotation, wanted, 0.25f);
        float zoom = spot == HomeSpot.Gone ? 26f : Mathf.Clamp(2f * Mathf.Atan(HostHigh / to.magnitude) * Mathf.Rad2Deg, 7f, 32f);
        MirrorEye.fieldOfView = Mathf.Lerp(MirrorEye.fieldOfView, zoom, 0.12f);
    }
}
