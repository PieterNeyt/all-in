using UnityEngine;
using UnityEngine.UI;

// The note under the door of the bedroom: what is different in the night that comes. Everybody reads it for himself, and walks on when he likes.
public class NightNote : MonoBehaviour, IUsable
{
    const float Far = 1.9f;
    static readonly Vector2 Size = new Vector2(560f, 330f);

    public GameObject Model;

    Canvas page;
    Text words, by;
    bool isOpen;

    static bool IsHere => Night.Now.State.Event != NightEvent.None && Night.Now.State.Phase is NightPhase.Locked or NightPhase.Home;
    public string Prompt => isOpen ? "Put it back" : "Read the note";

    void Start()
    {
        page = Paper.Screen("Note under the door", 6);
        RectTransform card = Paper.Card(page.transform, Size, "UNDER YOUR DOOR");
        words = Paper.Write(card, "", 23, new Vector2(0f, -12f), new Vector2(Size.x - 60f, 180f), TextAnchor.UpperLeft, Paper.Ink);
        by = Paper.Write(card, "", 23, new Vector2(0f, -132f), new Vector2(Size.x - 60f, 30f), TextAnchor.MiddleRight, Paper.Faded);
        page.enabled = false;
    }

    public void Use(Player player)
    {
        isOpen = !isOpen;
        Mixer.Here.Play("Paper rustles", transform.position, 0.6f);
        if (isOpen) (words.text, by.text) = NightEvents.OnNote;
    }

    void Update()
    {
        bool isHere = IsHere;
        if (Model.activeSelf != isHere)
        {
            Model.SetActive(isHere);
            if (isHere && House.Now.IsPlaced(NightRing.Bedroom)) Mixer.Here.Play("Paper rustles", transform.position, 0.8f);
        }
        if (!isHere || Vector3.Distance(Crew.Now.Mine.transform.position, transform.position) > Far) isOpen = false;
        page.enabled = isOpen && Reading.May(Claim.Note);
    }
}
