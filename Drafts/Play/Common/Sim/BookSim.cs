using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public static class BookSim
{
    public static void Run(string folder)
    {
        var state = new BookState();
        var rules = new BookRules(state, 5);
        Sim.Is(!rules.Open(0, true, "a"), "nobody opens a book that lies on the desk");
        Sim.Is(!rules.Take(0, false, false) && rules.Take(0, true, false) && state.Holder == 0, "whoever is near takes it");
        Sim.Is(!rules.Take(1, true, false), "it is not pulled out of the hands of a person");
        Sim.Is(!rules.Open(1, true, "b") && rules.Open(0, true, "The tall one"), "only who has it opens it");
        Sim.Is(rules.Give(0, true, false) && state.Holder == 1 && state.IsOpen, "a friend reads on");
        Sim.Is(rules.Take(0, true, true) && !state.IsOpen, "the computer gives it back, shut");
        rules.Open(0, true, "The tall one");
        int sheets = BookPages.Sheets(state).Count;
        Sim.Is(!rules.Turn(0, sheets, sheets) && !rules.Turn(0, -1, sheets) && rules.Turn(0, 1, sheets), "no further than the last sheet");

        Sim.Is(rules.Visit(2, new Vector3(0f, 5.4f, 30f), 0f) && !rules.Visit(2, Vector3.zero, 0f), "a room is drawn once");
        Sim.Is(!rules.Check(2, new Vector3(0f, 5.4f, 30.01f), 0.2f) && rules.Check(2, new Vector3(20f, 5.4f, 30f), 90f) && !rules.Check(2, Vector3.zero, 0f), "a moved room is old, once");
        Sim.Is(rules.Visit(2, new Vector3(20f, 5.4f, 30f), 90f) && state.Rooms.Count == 2, "and is drawn again in its new place");
        rules.Check(2, Vector3.zero, 0f);
        Sim.Is(state.Rooms.Count == 1 && state.Rooms[0].IsOld && state.Rooms[0].Place.x == 20f, "only the last mistake stays");

        int before = state.Lines.Count;
        for (int i = 0; i < 100000; i++) Sim.Is(!rules.Creep(0.1f, true), "never while somebody looks");
        Sim.Is(rules.Creep(0.1f, false) && state.Lines.Count == before + 1 && state.Scratches == 1, "at once when they look away");
        float since = 0f, least = float.MaxValue;
        for (int i = 0; i < 100000; i++)
        {
            since += 0.1f;
            if (!rules.Creep(0.1f, false)) continue;
            (least, since) = (Math.Min(least, since), 0f);
        }
        Sim.Is(state.Lines.Count(l => l.Pen == BookPen.Nobody) == 9 && least >= BookRules.Soonest - 0.2f, "not often, and not without end");
        Sim.Is(!rules.Write(BookPage.Found, BookPen.Nerd, state.Lines[0].Words), "never twice the same");
        Sim.Is(state.Lines.All(l => l.Words.All(c => c == ' ' || Known(c))), "everything can be written by hand");
        foreach (string words in BookThings.All.SelectMany(t => new[] { t.nerd, t.driver }).Concat(BookThings.Seen)) Ink.Wide(words);

        for (int i = 0; i < 24; i++) rules.Write(BookPage.Found, i % 2 == 0 ? BookPen.Nerd : BookPen.Driver, i % 2 == 0 ? BookThings.All[i % BookThings.All.Length].nerd : BookThings.All[i % BookThings.All.Length].driver);
        Sim.Is(BookPages.Sheets(state).Sum(s => s.lines.Count) == state.Lines.Count, "no line falls off the paper");
        for (int i = 0; i < BookPages.Sheets(state).Count; i++)
        {
            state.Sheet = i;
            Ink right = BookPages.Right(state);
            Sim.Is(right.Points.All(p => Math.Abs(p.x) < BookPages.Wide / 2f + 0.012f && Math.Abs(p.y) < BookPages.High / 2f + 0.012f), $"sheet {i} stays on the paper");
            Console.WriteLine($"Sheet {i}: {right.Points.Count} points");
            if (folder != null) Sim.Draw(right, 0.235f, 0.305f, 3400f, Path.Combine(folder, $"right{i}.bmp"));
        }
        Ink left = BookPages.Left(Rooms());
        Console.WriteLine($"Plan: {left.Points.Count} points");
        Sim.Is(left.Points.All(p => Math.Abs(p.x) < 0.1175f && Math.Abs(p.y) < 0.1525f), "the plan stays on the paper");
        if (folder == null) return;
        Sim.Draw(left, 0.235f, 0.305f, 3400f, Path.Combine(folder, "left.bmp"));
        var all = new Ink(1);
        float y = 0.14f;
        foreach (Pen pen in new[] { Pen.Neat, Pen.Round, Pen.Host, Pen.Nobody, Pen.Faded }) y -= all.Write(pen, "The quick brown fox jumps over the lazy dog? 0123456789! ABCDEFGHIJKLM NOPQRSTUVWXYZ (it's: \"so-so\", a/b; no.)", new Vector2(-0.1f, y), 0.00092f, BookPages.Wide) + 0.006f;
        Sim.Draw(all, 0.235f, 0.305f, 3400f, Path.Combine(folder, "pens.bmp"));
    }

    static bool Known(char c)
    {
        Ink.Wide(c.ToString());
        return true;
    }

    // Hall, two corridors and a bedroom, more or less as they stand.
    static List<BookSketch> Rooms()
    {
        BookSketch Box(string name, float x, float y, float wide, float high, bool isOld = false)
        {
            var room = new BookSketch { Name = name, Middle = new Vector2(x, y), IsOld = isOld };
            var c = new[] { new Vector2(x - wide / 2f, y - high / 2f), new Vector2(x - wide / 2f, y + high / 2f), new Vector2(x + wide / 2f, y + high / 2f), new Vector2(x + wide / 2f, y - high / 2f) };
            for (int i = 0; i < 4; i++) room.Walls.Add((c[i], c[(i + 1) % 4]));
            return room;
        }
        var hall = Box("Hall", 0f, 13.5f, 26f, 27f);
        hall.IsHere = true;
        var corridor = Box("Arched corridor", 5.5f, 48f, 4f, 20f);
        corridor.Unknown.Add((new Vector2(7.5f, 50f), Vector2.right));
        return new List<BookSketch> { hall, Box("Entrance corridor", 5.5f, 34f, 4f, 14f), corridor, Box("Bedroom of the friends", -3f, 48f, 10f, 12f), Box("Bedroom", 5.5f, 64f, 12f, 10f, true), Box("Bedroom", 24f, 30f, 12f, 10f) };
    }
}
