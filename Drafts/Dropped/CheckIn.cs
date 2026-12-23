using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// The first minutes with the host: names in the book, and then the deposit. Starts at the desk bell.
public class CheckIn : MonoBehaviour
{
    const float Hold = 0.9f, AtTable = 2.6f;
    const int YouRang = 0, Names = 1, FirstReaction = 2, Deposit = 5, Where = 6, Mouth = 7, Thanks = 8;

    static Line Says(string text) => new Line { Who = Speaker.Host, Text = text };

    // The voices are made from these, in the same order.
    public static readonly Line[] Lines =
    {
        Says("You rang. That is very brave."),
        Says("Your names, please. For the book."),
        // One for each answer.
        Says("Of course. You are already in it."),
        Says("More Geralds. He will be so pleased."),
        Says("Thank you. We will keep them."),
        Says("There is only a small deposit. One finger, for all of you together."),
        Says("The table is behind the stairs. After you."),
        Says("Please, put one finger in the mouth. It is mostly asleep."),
        Says("Thank you. You will hardly miss it."),
    };

    static readonly Answer[] Book =
    {
        new Answer { Text = "May we read the book first?", Courage = 0, Fun = 1 },
        new Answer { Text = "Gerald. All of us.", Courage = 1, Fun = 3 },
        new Answer { Text = "Our real names. In capitals.", Courage = 3, Fun = 0 },
    };

    public Player Player;
    public Speaker Me = Speaker.Driver;
    public Speaker[] Everybody = { Speaker.Driver, Speaker.Nerd, Speaker.Tourist, Speaker.Bro };
    // On the host, one clip for every line.
    public AudioSource Voice;
    public AudioClip[] Clips;
    public Transform Table;

    public event Action<Speaker, BodyPart> Lost;
    public event Action Finished;

    // Which answer is in the guest book, -1 as long as nothing is.
    public int BookAnswer { get; private set; } = -1;

    ChoiceView choice;
    GambleView gamble;
    GameObject page;
    Text words;
    bool hasBegun, isSitting;

    void Awake()
    {
        choice = gameObject.AddComponent<ChoiceView>();
        gamble = gameObject.AddComponent<GambleView>();
        page = Ink.Page("Subtitles", transform, 5);
        Ink.Box(page.transform, new Vector2(0f, -286f), new Vector2(780f, 82f));
        words = Ink.Letters(page.transform, 27, new Vector2(0f, -286f), new Vector2(980f, 82f));
        page.SetActive(false);
    }

    // Ringing again does nothing: the host is already here.
    public void Begin()
    {
        if (hasBegun) return;
        hasBegun = true;
        StartCoroutine(Run());
    }

    // The body comes to a stop, also when it was still in the air.
    void Update()
    {
        if (isSitting) Player.Move(Vector2.zero, false, false, Time.deltaTime);
    }

    IEnumerator Run()
    {
        int me = Array.IndexOf(Everybody, Me), seed = Environment.TickCount;
        yield return Say(YouRang);
        yield return Say(Names);

        var question = new ChoiceState("What do we write in the guest book?", Book, Everybody, 20f, seed);
        Sit(true);
        yield return choice.Ask(question, me, seed + 1);
        Sit(false);
        BookAnswer = question.Result;
        yield return Say(FirstReaction + BookAnswer);

        yield return Say(Deposit);
        yield return Say(Where);
        while (Vector3.Distance(Player.transform.position, Table.position) > AtTable) yield return null;

        yield return Say(Mouth);
        var mouth = new GambleState(Everybody, BodyPart.Finger, seed + 2);
        mouth.Lost += (who, part) => Lost?.Invoke(who, part);
        Sit(true);
        yield return gamble.Play(mouth, me, seed + 3);
        Sit(false);
        yield return Say(Thanks);
        Finished?.Invoke();
    }

    // The player hides the cursor again by itself.
    void Sit(bool isDown)
    {
        isSitting = isDown;
        Player.HasControl = !isDown;
    }

    // The same subtitles as in the film.
    IEnumerator Say(int index)
    {
        Line line = Lines[index];
        Voice.PlayOneShot(Clips[index]);
        page.SetActive(true);
        for (float t = 0f; t < line.Length + Hold; t += Time.deltaTime)
        {
            int shown = Mathf.Clamp(Mathf.CeilToInt(t / line.Length * line.Text.Length), 0, line.Text.Length);
            words.text = $"<size=17><b>{Ink.Name(line.Who)}</b></size>\n{line.Text.Substring(0, shown)}<color=#00000000>{line.Text.Substring(shown)}</color>";
            yield return null;
        }
        page.SetActive(false);
    }
}
