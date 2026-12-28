using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The scene Trip: the whole trip without a night. G, B, R and T eat a green, blue, red or rainbow one, Enter the next colour with the finale, 1 to 9 an act, F the finale, L the landing, 0 stop.
public class TripTry : MonoBehaviour
{
    static readonly TripWhat[] ByKey = { TripWhat.Fingers, TripWhat.Melt, TripWhat.Throat, TripWhat.Balloons, TripWhat.Paper, TripWhat.AllFaces, TripWhat.Fold, TripWhat.Tiny, TripWhat.Zipper };

    public TripPlan Plan;
    public Player Player;
    public Room Room;
    public TripWanderer[] Friends;

    // As in Doorway.hlsl.
    const int NumbersOfRooms = 15;

    List<TripTurn> turns = new List<TripTurn>();
    Text words;
    int said = -1;
    uint seed = 1;
    int first;
    bool isHeld;

    void Start()
    {
        // Flesh only grows on what belongs to a room; House says so in the night, and which doorway shows it.
        House.Mark(Room, 0);
        var planes = new Vector4[NumbersOfRooms * Sightlines.PerRoom];
        Sightlines.All(planes, 0, planes.Length);
        Shader.SetGlobalVectorArray("_DoorwaySides", planes);
        Shader.SetGlobalFloatArray("_DoorwayLights", System.Array.ConvertAll(new int[NumbersOfRooms], _ => 255f));
        Player.HasControl = true;
        Cursor.lockState = CursorLockMode.Locked;
        foreach (TripWanderer friend in Friends)
        {
            Walker walker = friend.Gait.Walker;
            Plan.Trip.Friends.Add(new TripFriend { Who = walker.Who, Root = walker.transform, Body = walker.Body, Head = walker.Head, Voice = () => friend.Loudness });
        }
        Canvas page = Paper.Screen("Trip words", 60);
        words = Paper.Write(page.transform, "", 18, new Vector2(0f, 330f), new Vector2(1100f, 50f), TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
    }

    void Update()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null)
        {
            for (int i = 0; i < ByKey.Length; i++) if (keys[Key.Digit1 + i].wasPressedThisFrame) Go(ByKey[i]);
            if (keys.fKey.wasPressedThisFrame) Go(TripWhat.Finale);
            if (keys.lKey.wasPressedThisFrame) Go(TripWhat.Landing);
            if (keys.gKey.wasPressedThisFrame) Begin(TripRules.ActsOf(TripKind.Green, false), 0f);
            if (keys.bKey.wasPressedThisFrame) Begin(TripRules.ActsOf(TripKind.Blue, false), 0f);
            if (keys.rKey.wasPressedThisFrame) Begin(TripRules.ActsOf(TripKind.Red, false), 0f);
            if (keys.tKey.wasPressedThisFrame) Begin(TripRules.ActsOf(TripKind.Rainbow, false), 0f);
            if (keys.enterKey.wasPressedThisFrame) Begin(TripRules.ActsOf((TripKind)(first++ % (int)TripKind.Rainbow), true), 0f);
            if (keys.digit0Key.wasPressedThisFrame) Plan.Stop();
        }
        Hold(Plan.Trip.IsOn && Plan.Trip.HasFinale && Plan.Trip.Seconds >= Plan.Trip.Ending);
        int now = Plan.Trip.IsOn ? (int)Plan.Trip.Seconds : -1;
        if (now == said) return;
        said = now;
        words.text = now < 0 ? "G green  B blue  R red  T rainbow   ENTER with the finale   1 fingers  2 melt  3 throat  4 balloons  5 paper  6 all faces  7 fold  8 tiny  9 zipper   F finale  L landing" : $"{now}  {NameAt(now)}";
    }

    // Straight to an act, in a trip that has it.
    public void Go(TripWhat what)
    {
        int acts = Acts(what);
        Begin(acts, TripRules.Turns(seed + 1, acts).Find(t => t.What == what).From);
    }

    // Of the first colour that has it.
    static int Acts(TripWhat what)
    {
        for (int kind = 0; kind < TripRules.Kinds; kind++)
        {
            int acts = TripRules.ActsOf((TripKind)kind, what != TripWhat.Landing);
            if (TripRules.Has(acts, (int)what)) return acts;
        }
        throw new System.ArgumentException($"No shroom has {what}.");
    }

    // Acts: with the finale, unless it says the landing.
    public void Begin(int acts, float at)
    {
        if (!TripRules.Has(acts, (int)TripWhat.Landing)) acts |= 1 << (int)TripWhat.Finale;
        Plan.Stop();
        turns = TripRules.Turns(++seed, acts);
        Plan.Begin(seed, turns, at);
    }

    string NameAt(float at)
    {
        foreach (TripTurn turn in turns)
            if (at >= turn.From && at < turn.From + turn.Length) return Plan.Acts[(int)turn.What] == null ? turn.What + " IS NOT MADE YET" : turn.What.ToString();
        return "They don't work.";
    }

    void Hold(bool isNow)
    {
        if (isNow == isHeld) return;
        isHeld = isNow;
        Player.HasControl = !isNow;
    }
}
