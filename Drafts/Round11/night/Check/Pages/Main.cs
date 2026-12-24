using System;
using System.Globalization;
using System.IO;
using System.Linq;

// Only what HowPages asks of the real one.
public enum Do { Forward, Back, Left, Right, Run, Crouch, Jump, Use, Slot1, Slot2, Slot3, LastPage, NextPage, Put, Talk }
public static class Keys
{
    public static bool IsPad => false;
    public static string LookCap => "Mouse";
    public static string Cap(Do what) => what.ToString();
}

static class Program
{
    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        using var to = new StreamWriter(args[0]);
        for (int page = 0; page < HowPages.All.Length; page++)
        {
            Console.WriteLine($"{page}: {HowPages.All[page].Words} [{string.Join(" ", HowPages.All[page].Caps())}]");
            foreach (Ink ink in HowPages.Draw(page))
                to.WriteLine(string.Join(" ", ink.Triangles.Select(i => $"{ink.Points[i].x:0.0},{ink.Points[i].y:0.0},{ink.Colors[i].r:0.00},{ink.Colors[i].g:0.00},{ink.Colors[i].b:0.00}")));
        }
    }
}
