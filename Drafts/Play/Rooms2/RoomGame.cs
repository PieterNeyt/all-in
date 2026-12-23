using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Something in a room that can be touched. The game of the room decides what that means.
public interface IHandled
{
    // For whoever plays on this computer. Nothing to do here: "".
    string PromptOf(int handle);
    void Use(int handle);
}

public class Handle : MonoBehaviour, IUsable
{
    public Component Owner;
    public int Number;

    public string Prompt => ((IHandled)Owner).PromptOf(Number);

    public void Use(Player player) => ((IHandled)Owner).Use(Number);
}

// What the rooms want to have said, as a group in the lines. Only on the computer that decides; the Teller of the castle listens.
public static class RoomTalk
{
    public static event Action<string> Wanted;

    public static void Say(string group) => Wanted?.Invoke(group);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Wanted = null;
}

// Keeps a body in one place, on a small floor of its own, while its eyes stay free. Everything solid in the room lets it through.
public class Perch
{
    const float Thick = 0.1f;

    readonly Player who;
    readonly CharacterController body;
    readonly BoxCollider floor;
    readonly Collider[] solid;

    public Perch(Player who, Player other, Room room)
    {
        (this.who, body) = (who, who.GetComponent<CharacterController>());
        solid = room.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).ToArray();
        foreach (Collider thing in solid) Physics.IgnoreCollision(thing, body);
        // No ray may end on it.
        var small = new GameObject("Perch") { layer = 2 };
        small.transform.SetParent(room.transform, false);
        floor = small.AddComponent<BoxCollider>();
        floor.size = new Vector3(0.5f, Thick, 0.5f);
        Physics.IgnoreCollision(floor, other.GetComponent<CharacterController>());
    }

    public void Keep(Vector3 feet)
    {
        floor.transform.position = feet + Vector3.down * (Thick / 2f);
        body.Move(feet - who.transform.position + Vector3.up * 0.02f);
        body.Move(Vector3.down * 0.05f);
    }

    public void End(Vector3? exit)
    {
        foreach (Collider thing in solid)
            if (thing != null) Physics.IgnoreCollision(thing, body, false);
        UnityEngine.Object.Destroy(floor.gameObject);
        if (exit != null) who.Place(exit.Value, who.transform.eulerAngles.y, who.State.Up);
    }
}

// The game of one room. It sits on the room and thinks in the measures of the room, because rooms move.
public abstract class RoomGame<TState, TAsk> : Post<TState, TAsk>, IRoomPuzzle, IHandled where TState : class, new() where TAsk : struct
{
    static float HintAfter = 35f;
    const float HintLasts = 5f, Deepest = 2f;

    public Room Room;

    readonly Perch[] perches = new Perch[2];
    readonly Vector3[] came = new Vector3[2];
    readonly HashSet<string> said = new HashSet<string>();
    bool hasHostSpoken, isJudge;
    float sinceStep;
    int lastStep = -1;

    public abstract bool IsDone { get; }
    public abstract string PromptOf(int handle);
    public abstract void Use(int handle);

    // Goes up with everything that is achieved.
    protected abstract int Progress { get; }
    // What this player can do now, in a few words.
    protected abstract string Hint(Player me);
    protected virtual void Decide(float delta) { }
    protected abstract void Show(float delta);
    // For the menu of the makers: one step further.
    protected abstract void Skip();
    // Where the feet of a body are kept, in the room. Null: it walks by itself.
    protected virtual Vector3? Seat(int body) => null;
    protected virtual Vector3 Exit(int body) => came[body];

    protected override string Line => "room " + Room.Name;

    protected static Player BodyOf(int body) => Stage.Bodies[body];
    protected static int BodyOf(Speaker who) => Array.FindIndex(Stage.Bodies, b => b.Who == who);
    protected static int Thin => BodyOf(Speaker.Nerd);
    protected static int Strong => BodyOf(Speaker.Driver);
    protected static bool IsComputer(int body) => IsAlone && body != Me;
    protected static bool IsMine(int body) => body == Me || IsAlone;

    protected Vector3 At(Player who) => Room.transform.InverseTransformPoint(who.transform.position);
    protected Vector3 World(Vector3 place) => Room.transform.TransformPoint(place);
    protected bool IsHere(int body)
    {
        Vector3 at = At(BodyOf(body));
        // The bounds begin at the floor, and a bath lies below it.
        return at.y > -Deepest && Room.Bounds.Contains(new Vector3(at.x, Mathf.Max(at.y, 0f) + 0.3f, at.z));
    }
    protected bool IsAnybodyHere => IsHere(0) || IsHere(1);
    protected static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    protected static bool Looks(Player who, Vector3 place, float degrees) => Vector3.Angle(who.Eye.forward, place - who.Eye.position) < degrees;
    // Only where both can see it: nobody of the two has it before the eyes.
    protected static bool IsUnseen(Vector3 place) => !Looks(BodyOf(0), place, 65f) && !Looks(BodyOf(1), place, 65f);

    // The host says something about a room only once.
    protected void Host(string group)
    {
        if (hasHostSpoken) return;
        hasHostSpoken = true;
        RoomTalk.Say(group);
    }

    // A body only talks when nobody sits behind it.
    protected void Friend(int body, string group)
    {
        if (IsComputer(body) && said.Add(group)) RoomTalk.Say(group);
    }

    protected virtual void Start()
    {
        // A guest whose host is gone decides nothing here any more: he is on his way to the menu.
        isJudge = Decides;
        Tune.Slider("Rooms/Hint after (s)", () => HintAfter, v => HintAfter = v, 5f, 120f);
        Tune.Button($"Rooms/{Room.Name}/One step further", () =>
        {
            if (!isJudge) return;
            Skip();
            Changed();
        }, this);
        Tune.Text($"Rooms/{Room.Name}/Now", () => JsonUtility.ToJson(State), this);
    }

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        if (delta <= 0f || !Room.IsShown && !IsAnybodyHere && Seat(0) == null && Seat(1) == null) return;
        if (isJudge) Decide(delta);
        Show(delta);
        if (Progress != lastStep) (lastStep, sinceStep) = (Progress, 0f);
        if (IsDone || !IsHere(Me)) return;
        sinceStep += delta;
        if (sinceStep < HintAfter) return;
        sinceStep = 0f;
        Tell(Hint(Stage.Me), HintLasts);
    }

    // Before the legs find out where they stand.
    protected virtual void LateUpdate()
    {
        for (int i = 0; i < 2; i++)
        {
            // Somebody who is put elsewhere is not pulled back.
            Vector3? seat = IsMine(i) && IsHere(i) ? Seat(i) : null;
            if (seat == null)
            {
                if (perches[i] == null) continue;
                perches[i].End(IsMine(i) && IsHere(i) ? World(Exit(i)) : (Vector3?)null);
                perches[i] = null;
                continue;
            }
            if (perches[i] == null) (came[i], perches[i]) = (At(BodyOf(i)), new Perch(BodyOf(i), BodyOf(1 - i), Room));
            perches[i].Keep(World(seat.Value));
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        foreach (Perch perch in perches) perch?.End(null);
    }

    protected static AudioSource Sound(string name, Vector3 place, float loudness = 1f, float pitch = 1f)
    {
        AudioSource source = Mixer.Here.Play(name, place, loudness);
        source.pitch = pitch;
        return source;
    }
}
