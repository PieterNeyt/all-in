using UnityEngine;

// The key of the bedroom, seen as soon as somebody looked in the right place. Whoever takes it has it for everybody.
public class NightKey : MonoBehaviour, IUsable
{
    // By number.
    public KeySpot[] Spots;
    public GameObject Model;

    bool wasFound;

    public string Prompt => Model.activeSelf ? "Take the key" : "";

    public void Use(Player player) => Night.Now.TakeKey();

    void Awake() => Model.SetActive(false);

    void Update()
    {
        NightState state = Night.Now.State;
        bool isFound = state.HasKey && state.Phase == NightPhase.Locked;
        if (isFound && !wasFound) Mixer.Here.Play("Key picked up", transform.position, 0.9f);
        wasFound = isFound;
        if (isFound && Crew.Now.IsIn) Crew.Now.Mine.Tell("The key is found. It fits the door.");
        bool isSeen = !state.HasKey && NightRules.Has(state.Searched, state.KeyPlace);
        if (isSeen == Model.activeSelf) return;
        transform.SetParent(Spots[state.KeyPlace].Rest, false);
        Model.SetActive(isSeen);
    }
}
