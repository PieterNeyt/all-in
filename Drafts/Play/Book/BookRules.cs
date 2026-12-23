using System;
using System.Collections.Generic;
using UnityEngine;

// What a page on the right is about. The left one is always the plan.
public enum BookPage : byte { Found, Rules, Strange }

public enum BookPen : byte { Nerd, Driver, Host, Nobody }

// A room as it was drawn, in the castle itself.
[Serializable]
public struct BookRoom
{
    public int Room;
    public Vector3 Place;
    public float Turn;
    // It has moved since.
    public bool IsOld;
}

[Serializable]
public struct BookLine
{
    public BookPage Page;
    public BookPen Pen;
    public string Words;
}

// Everything another computer has to know about the book.
[Serializable]
public class BookState
{
    public const int Desk = -1;

    // 0 or 1, or on the desk.
    public int Holder = Desk;
    public bool IsOpen;
    // Which of the sheets on the right.
    public int Sheet;
    // Only goes up: somebody wrote while nobody looked.
    public int Scratches;
    public List<BookRoom> Rooms = new List<BookRoom>();
    public List<BookLine> Lines = new List<BookLine>();
}

// What may happen to the guest book. No scene and no network, so it can be tried without Unity.
public class BookRules
{
    public const string Moved = "It was here an hour ago.";
    public static float Soonest = 100f, Latest = 260f;
    public const float Moves = 0.05f, Turns = 1f;
    const int MostUninvited = 9;

    public static readonly string[] House =
    {
        "1. Breakfast is from seven. Everybody says so.",
        "2. Please do not count the doors. They are shy.",
        "3. If you hear your friend behind you, first look in front of you.",
        "4. Rooms may be moved. Kindly do not be in the way.",
        "5. There is nothing under the bed. Please do not disturb it.",
        "6. The bell is for guests. Somebody will come.",
        "7. (removed by a guest)",
        "8. You may leave at any time. Do tell me which one.",
    };

    // {0} is how often it was opened, {1} how many seconds it was read, {2} who read it last.
    static readonly string[] Uninvited =
    {
        "Opened {0} times. It is not that kind of book.", "{2} reads with moving lips. I like that.", "This page was warm when you came.", "You read for {1} seconds. Somebody stood behind you for eleven.",
        "Please press harder. I cannot read you.", "The other one is lying. About something small.", "Do not look up yet.", "There was a page between these two.", "I have corrected your spelling. And one name.",
        "Four of you signed. I count five.", "{2} holds this book like the last guest did. On the last evening.", "It is later than you wrote.", "Nobody wrote this.", "You skipped a room. It noticed.", "Lovely handwriting. May I keep it?",
    };

    public readonly BookState Now;
    readonly System.Random chance;
    readonly List<int> left = new List<int>();
    float untilLine, read;
    int opened, uninvited;
    string reader = "Somebody";

    public BookRules(BookState now, int seed)
    {
        (Now, chance) = (now, new System.Random(seed));
        for (int i = 0; i < Uninvited.Length; i++) left.Add(i);
        foreach (string rule in House) Now.Lines.Add(new BookLine { Page = BookPage.Rules, Pen = BookPen.Host, Words = rule });
        untilLine = Between(Soonest, Latest);
    }

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    // From the desk, or out of the hands of a body that nobody sits behind.
    public bool Take(int body, bool isNear, bool isOtherEmpty)
    {
        if (!isNear || Now.Holder == body || Now.Holder != BookState.Desk && !isOtherEmpty) return false;
        (Now.Holder, Now.IsOpen) = (body, false);
        return true;
    }

    // An open book stays open: the friend goes on reading where you were.
    public bool Give(int body, bool isNear, bool isOtherEmpty)
    {
        if (!isNear || Now.Holder != body) return false;
        (Now.Holder, Now.IsOpen) = (1 - body, Now.IsOpen && !isOtherEmpty);
        return true;
    }

    public bool Open(int body, bool isOpen, string name)
    {
        if (Now.Holder != body || Now.IsOpen == isOpen) return false;
        Now.IsOpen = isOpen;
        if (isOpen) (opened, reader) = (opened + 1, name);
        return true;
    }

    public bool Turn(int body, int sheet, int sheets)
    {
        if (Now.Holder != body || !Now.IsOpen || sheet < 0 || sheet >= sheets || sheet == Now.Sheet) return false;
        Now.Sheet = sheet;
        return true;
    }

    // Somebody stands in this room. Gives whether something had to be drawn.
    public bool Visit(int room, Vector3 place, float turn)
    {
        if (Now.Rooms.Exists(r => r.Room == room && !r.IsOld)) return false;
        Now.Rooms.Add(new BookRoom { Room = room, Place = place, Turn = turn });
        return true;
    }

    

    // The castle moves: the drawing stays where it is and is not right any more. Of every room only the last mistake is kept.
    public bool Check(int room, Vector3 place, float turn)
    {
        int i = Now.Rooms.FindIndex(r => r.Room == room && !r.IsOld);
        if (i < 0) return false;
        BookRoom drawn = Now.Rooms[i];
        if ((drawn.Place - place).magnitude < Moves && Mathf.Abs(Mathf.DeltaAngle(drawn.Turn, turn)) < Turns) return false;
        drawn.IsOld = true;
        Now.Rooms[i] = drawn;
        Now.Rooms.RemoveAll(r => r.Room == room && r.IsOld && !r.Equals(drawn));
        return true;
    }

    // The same words are never written twice.
    public bool Write(BookPage page, BookPen pen, string words)
    {
        if (Now.Lines.Exists(l => l.Words == words)) return false;
        Now.Lines.Add(new BookLine { Page = page, Pen = pen, Words = words });
        return true;
    }

    // Now and then there is a line that nobody wrote. It waits for as long as somebody looks.
    public bool Creep(float delta, bool isWatched)
    {
        if (Now.IsOpen) read += delta;
        untilLine -= delta;
        // Nothing is wrong with a book that nobody ever opened.
        if (untilLine > 0f || isWatched || opened == 0 || uninvited >= MostUninvited || left.Count == 0) return false;
        int pick = left[chance.Next(left.Count)];
        left.Remove(pick);
        Write(chance.Next(3) == 0 ? BookPage.Found : BookPage.Strange, BookPen.Nobody, string.Format(Uninvited[pick], opened, Mathf.RoundToInt(read), reader));
        uninvited++;
        Now.Scratches++;
        untilLine = Between(Soonest, Latest);
        return true;
    }
}
