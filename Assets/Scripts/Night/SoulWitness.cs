using UnityEngine;

// The demon where the soul flies past: a copy, as in a blow. He has seen nothing like it for a very long time, and shrinks from it.
public class SoulWitness
{
    // Metres along the way where the soul passes him.
    public readonly float Passes;
    readonly RoomSpot at;
    readonly BlowDemon he;
    readonly DemonLook look;
    Vector3 looks;
    bool hasLooked, isHeard;

    public Vector3 HeadAt => he.HeadAt;
    public bool IsSeen => look.gameObject.activeSelf;

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    // How much the eye goes to whoever stands there, by the seconds since the soul was there.
    public static float Nears(float gone) => Ease(-1.1f, -0.35f, gone) * (1f - Ease(0.1f, 0.7f, gone));

    public SoulWitness(RoomSpot at, float passes)
    {
        (this.at, Passes) = (at, passes);
        look = Object.Instantiate(Hunter.Now.Look);
        look.name = "The demon sees the soul";
        he = new BlowDemon(look) { Danger = 1f };
        House.Mark(look, at.Room);
        he.Show(false);
    }

    public void Leave() => Object.Destroy(look.gameObject);

    public void Show(float gone, Vector3 soul, Vector3 view, float delta)
    {
        bool isSeen = House.Now.IsPlaced(at.Room) && House.Now.Rooms[at.Room].IsShown;
        he.Show(isSeen);
        if (!isSeen) return;
        he.Delta = delta;
        Quaternion heading = House.Now.Rooms[at.Room].transform.rotation * Quaternion.Euler(0f, at.Turn, 0f);
        Vector3 floor = House.Now.World(at);
        // First he only hears it; then he goes down and back with an arm before his eyes; and long after it he still does not stand up.
        float hears = Ease(-1.9f, -1.4f, gone), shrinks = Ease(-0.9f, -0.25f, gone) * (1f - 0.55f * Ease(0.9f, 2.6f, gone)), shakes = Mathf.Sin(gone * 41f) * 0.012f * shrinks;
        he.Shape(0.12f + 0.45f * shrinks);
        he.Stand(floor - heading * Vector3.forward * (0.22f * shrinks) + heading * Vector3.right * shakes, heading, 0.3f * shrinks, Quaternion.Euler(Mathf.Lerp(8f, -17f, shrinks), 24f * shrinks, 0f));
        Vector3 wanted = Vector3.Lerp(floor + heading * new Vector3(-1.6f, 1.2f, 2.4f), soul, hears);
        looks = hasLooked ? Vector3.Lerp(looks, wanted, 1f - Mathf.Exp(-9f * delta)) : wanted;
        hasLooked = true;
        he.Look(looks, 16f * shrinks);
        if (shrinks > 0.01f)
        {
            Vector3 face = he.HeadAt, to = (soul - face).normalized, before = face + to * 0.42f + heading * new Vector3(0.12f, 0.1f, 0f);
            he.Claw(1, Vector3.Lerp(he.Wrist(1), before, shrinks), Vector3.Slerp(heading * new Vector3(0f, -1f, 0.25f), heading * new Vector3(-0.55f, 0.85f, 0.1f), shrinks), Vector3.Slerp(heading * Vector3.back, to, shrinks));
            he.Claw(0, Vector3.Lerp(he.Wrist(0), floor + heading * new Vector3(-0.62f, 0.75f, 0.1f), shrinks), heading * new Vector3(-0.5f, -0.7f, 0.4f), heading * Vector3.back);
        }
        he.Light(view, Vector3.zero, 0f);
        if (isHeard || gone < -0.7f) return;
        isHeard = true;
        Mixer.Here.Play("Soul shies", he.HeadAt, 0.8f);
    }
}
