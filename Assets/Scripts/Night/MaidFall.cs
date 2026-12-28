using UnityEngine;

// One body that slips: the feet shoot away, it lies on its back for a moment and is up again. On the computer of whoever slips his eyes go along.
public class MaidFall
{
    public static readonly string[] Sounds = { "Step water", "Blow falls" };
    // Parts of the whole time: down, still, on his behind, and up.
    const float Down = 0.24f, Lies = 0.5f, Sits = 0.74f;
    // Of the eyes: how high they are on the floor, how far they look up and roll aside, and how deep they go with a calm camera.
    const float Low = 0.42f, LooksUp = 38f, Rolls = 9f, Calm = 0.45f;
    // Metres a second at most that he slides.
    const float Slides = 3.2f;

    readonly Player player;
    readonly Walker body;
    readonly Stance stands = new Stance(), lies = new Stance(), sits = new Stance(), now = new Stance();
    Vector3 slides;
    Quaternion faces;
    float gone;
    bool isMine, hasLanded;

    public bool IsOn { get; private set; }

    public MaidFall(Player player) => (this.player, body) = (player, player.GetComponentInChildren<Walker>(true));

    // Went is how fast he was. With isDown he begins on the floor.
    public void Begin(Vector3 went, bool isMine, bool isDown)
    {
        Vector3 flat = Vector3.ClampMagnitude(new Vector3(went.x, 0f, went.z), Slides);
        (this.isMine, slides, IsOn, gone, hasLanded) = (isMine, flat, true, isDown ? Down : 0f, false);
        faces = flat.sqrMagnitude > 0.01f ? Quaternion.LookRotation(flat) : Quaternion.Euler(0f, player.transform.eulerAngles.y, 0f);
        if (!isDown) Mixer.Here.Play("Step water", player.transform.position, 1f).pitch = 1.5f;
    }

    static float Ease(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));

    // Held: somebody else has this body now, and it does not get up.
    public void Step(float delta, bool isHeld)
    {
        if (!IsOn) return;
        gone += delta / MaidNumbers.Slips;
        if (isHeld || gone >= 1f || !player.gameObject.activeSelf)
        {
            IsOn = false;
            if (isMine && !isHeld) player.Seated = 0f;
            return;
        }
        if (gone >= Down && !hasLanded)
        {
            hasLanded = true;
            Mixer.Here.Play("Blow falls", player.transform.position, 0.6f);
        }
        if (isMine) Go(delta);
        Pose();
    }

    // The way he went, until he lies still; a wall stops him.
    void Go(float delta)
    {
        player.StepAside(slides * (Mathf.Clamp01(1f - gone / Lies) * delta));
        bool isCalm = Settings.CalmCamera.IsOn;
        float deep = Ease(0f, Down, gone) * (1f - Ease(Lies, 1f, gone));
        player.Seated = Mathf.Lerp(player.EyeHeight, Low, isCalm ? deep * Calm : deep);
        player.Place(player.transform.position, player.transform.eulerAngles.y, player.State.Up);
        if (!isCalm) player.Eye.localRotation = Quaternion.Euler(-Mathf.Min(80f, player.State.Up + LooksUp * deep), 0f, Rolls * Mathf.Sin(gone * Mathf.PI * 2f) * deep);
    }

    void Pose()
    {
        Vector3 feet = player.transform.position;
        stands.Read(body);
        MaidBody.Lie(lies, body, feet, faces, gone * 14f);
        MaidBody.SitsUp(sits, body, feet, faces);
        if (gone < Lies) now.Mix(stands, lies, Ease(0f, Down, gone));
        else if (gone < Sits) now.Mix(lies, sits, Ease(Lies, Sits, gone));
        else now.Mix(sits, stands, Ease(Sits, 1f, gone));
        now.Put(body);
        now.Ease(body);
    }
}
