using UnityEngine;

// The upper half of the lid of a coffin where somebody sleeps, on hinges along one side. Pushed shut it holds him for a while; he can be heard below it.
public class CoffinLid : MonoBehaviour, IUsable
{
    public CryptSleepers Crypt;
    public int Which;
    // Degrees around z that it stands open.
    public float Open;

    const float Falls = 0.42f, Lifts = 0.5f, KnocksFrom = 3f, KnockLasts = 0.22f;

    float angle, knocked = 1f, untilKnock;
    bool isShut, hasShown;

    public string Prompt => Crypt.CanShut(Which) ? "Push the lid shut" : "";
    public void Use(Player player) => Crypt.ShutLid(Which);

    // Since: how long it has been so.
    public void Show(bool isDown, float since, bool isSeen)
    {
        float delta = Time.deltaTime;
        if (!hasShown) (hasShown, isShut, angle) = (true, isDown, isDown ? 0f : 1f);
        if (isDown != isShut)
        {
            isShut = isDown;
            (knocked, untilKnock) = (1f, KnocksFrom);
            if (isSeen) Mixer.Here.Play(isDown ? "Coffin lid falls" : "Coffin lid opens", transform.position, 1f);
        }
        // It falls faster and faster, and comes up with a push.
        angle = Mathf.MoveTowards(angle, isDown ? 0f : 1f, delta / (isDown ? Falls : Lifts));
        float open = isDown ? 1f - Mathf.Pow(1f - angle, 2f) : Mathf.Sin(angle * Mathf.PI / 2f), jump = 0f;
        if (isDown && angle == 0f)
        {
            untilKnock -= delta;
            knocked += delta / KnockLasts;
            if (untilKnock <= 0f)
            {
                // More and more often, so that everybody hears how long it still holds.
                (untilKnock, knocked) = (Mathf.Lerp(3.4f, 0.55f, since / VampireRules.ShutFor), 0f);
                if (isSeen) Mixer.Here.Play("Coffin bangs", transform.position, Mathf.Lerp(0.5f, 1f, since / VampireRules.ShutFor));
            }
            jump = Mathf.Sin(Mathf.Clamp01(knocked) * Mathf.PI) * Mathf.Lerp(1.2f, 5f, since / VampireRules.ShutFor);
        }
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sign(Open) * Mathf.Max(Mathf.Abs(Open) * open, jump));
    }
}
