using System;
using UnityEngine;

// Shows what they left behind. Everything is there already; it only goes on or off while nobody on this computer sees the room.
public class LodgeLook : MonoBehaviour
{
    // Strokes in a row and between the rows, in metres.
    const float Apart = 0.048f, GroupApart = 0.07f, RowHigh = 0.18f, High = 0.14f, Wide = 0.013f;
    const int Fives = 2, MostRows = 4;
    static readonly Pen chalk = new Pen { Color = new Color(0.62f, 0.6f, 0.54f), Shake = 0.2f }, blood = new Pen { Color = new Color(0.3f, 0.025f, 0.02f), Shake = 0.2f };

    public Lodge Lodge;
    public Room Bedroom, Hall;
    // One of each row at most is on. Corners is Levels per body, in the order of the bodies.
    public GameObject[] Steps, Changes, Corners, Sketches;
    // By body.
    public GameObject[] Ropes;
    public GameObject KnockedWall, KnockedDoor, Hat;
    // Of the hall.
    public GameObject[] Trophies, Tools, Posters, Candles;
    // From the middle of the first row.
    public MeshFilter Tally;

    int bedroomShown = -1, hallShown = -1, fresh = -1;
    Mesh tally;

    static void Only(GameObject[] row, int number)
    {
        for (int i = 0; i < row.Length; i++) row[i].SetActive(i == number - 1);
    }

    static void Bits(GameObject[] row, int bits)
    {
        for (int i = 0; i < row.Length; i++) row[i].SetActive((bits >> i & 1) != 0);
    }

    void OnDestroy() => Destroy(tally);

    void LateUpdate()
    {
        LodgeState now = Lodge.State;
        bool isFresh = fresh != Lodge.Fresh;
        if (isFresh || bedroomShown != now.Version && IsUnseen(Bedroom)) ShowBedroom(now);
        if (isFresh || hallShown != now.Version && IsUnseen(Hall)) ShowHall(now);
        fresh = Lodge.Fresh;
    }

    static bool IsUnseen(Room room) => !room.IsShown || Passage.IsShut;

    void ShowBedroom(LodgeState now)
    {
        bedroomShown = now.Version;
        Only(Steps, LodgeRules.StepOf(now));
        Only(Changes, LodgeRules.ChangeOf(now));
        for (int i = 0; i < Corners.Length; i++) Corners[i].SetActive(LodgeRules.LevelOf(now, i / LodgeRules.Levels) == i % LodgeRules.Levels + 1);
        Only(Sketches, LodgeRules.SketchOf(now));
        for (int body = 0; body < Ropes.Length; body++) Ropes[body].SetActive(LodgeRules.WasTied(now, body));
        KnockedWall.SetActive(now.HasKnocked);
        KnockedDoor.SetActive(now.HasKnocked);
        Hat.SetActive(now.Ate != 0);
        Count(now);
    }

    void ShowHall(LodgeState now)
    {
        hallShown = now.Version;
        for (int i = 0; i < Trophies.Length; i++) Trophies[i].SetActive((now.Opened >> Locks.All[i].Room & 1) != 0);
        Bits(Tools, now.Bought);
        Only(Posters, LodgeRules.PosterOf(now));
        Only(Candles, LodgeRules.CandlesOf(now));
    }

    // A stroke for every night, in fives. Red when he took somebody.
    void Count(LodgeState now)
    {
        var ink = new Ink(5);
        const int row = Fives * 5;
        int from = Math.Max(0, (now.Nights - 1) / row - MostRows + 1) * row;
        for (int i = from; i < now.Nights; i++)
        {
            int place = i % row, five = place / 5, stroke = place % 5;
            var at = new Vector2(five * (4f * Apart + GroupApart), -(i - from) / row * RowHigh);
            Pen pen = now.Taken[i] != 0 ? blood : chalk;
            if (stroke < 4) ink.Line(pen, at + new Vector2(stroke * Apart, High / 2f), at + new Vector2(stroke * Apart, -High / 2f), Wide, 0.004f);
            else ink.Line(pen, at + new Vector2(-0.02f, -High * 0.35f), at + new Vector2(3f * Apart + 0.02f, High * 0.35f), Wide, 0.004f);
        }
        Tally.sharedMesh = tally = ink.ToMesh(tally);
        Tally.gameObject.SetActive(now.Nights > 0);
    }
}
