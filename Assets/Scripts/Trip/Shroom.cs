using UnityEngine;

// One in the drug room. Trips knows who may eat; what somebody eats is only gone for himself, and only as long as his trip.
public class Shroom : MonoBehaviour, IUsable
{
    public int Number;
    public TripKind Kind;
    public GameObject Model;

    public string Prompt => Trips.Now.PromptFor(this);
    public void Use(Player player) => Trips.Now.Eat(this);

    public bool IsHere
    {
        get => Model.activeSelf;
        set { if (Model.activeSelf != value) Model.SetActive(value); }
    }
}
