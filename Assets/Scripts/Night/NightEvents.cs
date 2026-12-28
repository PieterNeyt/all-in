using UnityEngine;

// The words of the event of a night, and what the guest says of it afterwards. What an event does stands with whoever does it: Night, NightClock, Bags, Hunter and NightThunder.
public class NightEvents : MonoBehaviour
{
    const float Tells = 6f;
    static NightState Now => Night.Now.State;

    float left;
    string told;
    int money;
    bool wasGuest;

    static string Room => House.Now.Rooms[Now.EventRoom].Name.ToLowerInvariant();
    static string Lost => Goods.Of(Bags.Now.Wanted(Now.Seed, Now.EventRoom)).Name.ToLowerInvariant();

    // What is different tonight in a few words, empty when nothing is. Also on the boards.
    public static string Name => Now.Event switch
    {
        NightEvent.Dark => "all lamps are out",
        NightEvent.Fast => "the clock runs fast",
        NightEvent.Rich => "one room is full of loot",
        NightEvent.Thunder => "a storm",
        NightEvent.Guest => "a guest lost something",
        _ => "",
    };

    // In one line, under the number of the night.
    public static string InShort => Now.Event switch
    {
        NightEvent.Dark => "Bring your own light. He sees less too.",
        NightEvent.Fast => $"{Night.Length / 60f / EventRules.FastPace:0} minutes until midnight. There is more to find.",
        NightEvent.Rich => $"It is the {Room}. He goes there first.",
        NightEvent.Thunder => "While it thunders he hears nothing.",
        NightEvent.Guest => $"Bring the {Lost} from the {Room} to your bedroom: {EventRules.Reward} coins.",
        _ => $"{Night.Length / 60f:0} minutes until midnight. He screams at every hour.",
    };

    // On the note under the door, and who wrote it.
    public static (string words, string by) OnNote => Now.Event switch
    {
        NightEvent.Dark => ("Dear guests,\n\nTonight I put out all the lamps.\nCandles are expensive, and I know the way.", "Your host"),
        NightEvent.Fast => ("Dear guests,\n\nThe great clock runs fast tonight. Nobody dares to tell it.\nI left out a little more, for the hurry.", "Your host"),
        NightEvent.Rich => ($"Dear guests,\n\nI put my best things in the {Room}.\nI will be there myself, to look at them.", "Your host"),
        NightEvent.Thunder => ("Dear guests,\n\nA storm tonight. When it thunders I hear nothing at all.\nPlease do not scream just then. I would miss it.", "Your host"),
        NightEvent.Guest => ($"To whoever has my room now,\n\nI left in a hurry. My {Lost} must still be in the {Room}.\nLay it in this room tonight: {EventRules.Reward} coins. I am not coming in.", "The guest before you"),
        _ => throw new System.InvalidOperationException("There is no note tonight."),
    };

    void Start() => Night.Now.Turned += Turn;

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Turned -= Turn;
    }

    void Turn(NightPhase phase)
    {
        if (phase != NightPhase.Home) return;
        // Nothing else pays at that moment, so the money says whether he got it.
        if (wasGuest) told = Now.Money > money ? $"The guest has it back. {EventRules.Reward} coins." : "The guest did not get it back. One star.";
        else if (Now.Event != NightEvent.None) told = "Somebody pushed a note under the door.";
        else return;
        left = Tells;
    }

    void Update()
    {
        if (Now.Phase is NightPhase.Out or NightPhase.Demon) (wasGuest, money, left) = (Now.Event == NightEvent.Guest, Now.Money, 0f);
        else if (Now.Phase != NightPhase.Home) wasGuest = false;
        if (left <= 0f || !Crew.Now.Mine.HasControl) return;
        left -= Time.deltaTime;
        Crew.Now.Mine.Tell(told);
    }
}
