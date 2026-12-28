using UnityEngine;

public enum HideKind : byte { Cupboard, Low, Gap }

// The rooms put these in the room prefabs, as children of Spots. Behind and under big things needs nothing: that is only sight.
// The transform is where the feet stand inside, z looks out. Low is only for the Driver, Gap only for the Nerd.
public class HidePlace : MonoBehaviour, IUsable
{
    const float Swings = 0.35f, Opens = 80f, StaysOpen = 0.5f;

    public HideKind Kind;
    // The way he looks out, and the leaf that opens; none for Low and Gap.
    public Transform Eye, Leaf;
    // One in how many times he opens it when he stands before it.
    public int OneIn = 5;
    // A cupboard whose back is loose on some nights.
    public DuctEnd Back;

    Quaternion shut;
    float open, openFor;

    public string Prompt
    {
        get
        {
            int me = Crew.Now.Me;
            if (Hunter.Now.IsHidden(me)) return "";
            if (LordHunt.IsOn) return Prompts.No("He built this house. He knows them all.");
            if (Kind == HideKind.Low && me != (int)Speaker.Driver) return Prompts.No("Too low for you. The big one fits.");
            if (Kind == HideKind.Gap && me != (int)Speaker.Nerd) return Prompts.No("Too narrow for you. The nerd fits.");
            if (Bags.Now.IsLaden(me)) return Prompts.No("Not with your arms full.");
            return Hunter.Now.IsTaken(this) ? Prompts.No("Somebody is in there.") : "Hide";
        }
    }

    public void Use(Player player)
    {
        if (Prompt == "Hide") Hunter.Now.Hide(this);
    }

    void Awake()
    {
        if (Leaf != null) shut = Leaf.localRotation;
    }

    // Somebody goes in or comes out, or he looks.
    public void Swing()
    {
        Mixer.Here.Play("Cloth slides", transform.position, 0.6f);
        if (Leaf != null) openFor = StaysOpen;
    }

    void Update()
    {
        if (openFor <= 0f && open == 0f) return;
        openFor -= Time.deltaTime;
        open = Mathf.MoveTowards(open, openFor > 0f ? 1f : 0f, Time.deltaTime / Swings);
        // Outwards, whichever side the hinge is on.
        float side = Mathf.Sign(transform.InverseTransformPoint(Leaf.position).x);
        Leaf.localRotation = shut * Quaternion.Euler(0f, side * Opens * Mathf.SmoothStep(0f, 1f, open), 0f);
    }
}
