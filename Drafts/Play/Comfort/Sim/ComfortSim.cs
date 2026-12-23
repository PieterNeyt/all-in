using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;

// The keys, the memory and the pointing without Unity. With a file name behind it, it also draws all pages of How to play there, as HTML.
public static class ComfortSim
{
    static int checks;

    public static void Main(string[] args)
    {
        TryKeys();
        TryChapters();
        TryPointing();
        TryPages();
        if (args.Length > 0) File.WriteAllText(args[0], Show(args[1]));
        Console.WriteLine($"All right: {checks} checks.");
    }

    static void Is(bool isSo, string what)
    {
        checks++;
        if (!isSo) throw new Exception("Not so: " + what);
    }

    static void Start(Type type) => type.GetMethod("Begin", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    static readonly Do[] all = (Do[])Enum.GetValues(typeof(Do));

    static void TryKeys()
    {
        (Keyboard.current, Mouse.current) = (new Keyboard(true), new Mouse());
        Start(typeof(Keys));
        Is(Keys.Count == all.Length, "every deed has its keys");
        foreach (Do what in all)
            for (int slot = 0; slot < Keys.Slots; slot++) Is(Keys.Conflict(what, slot) == null, $"{what} {slot} is not used twice by itself");
        Is(Keys.Cap(Do.Forward) == "Z" && Keys.Cap(Do.Left) == "Q" && Keys.Cap(Do.Point) == "Wheel click", "the names are those of an azerty keyboard");

        Keyboard.current["w"].isPressed = true;
        Is(Keys.Walk == new Vector2(0f, 1f), "forward is forward");
        Keyboard.current["w"].isPressed = false;
        Keyboard.current["upArrow"].isPressed = Keyboard.current["d"].isPressed = true;
        Is(Keys.Walk == new Vector2(1f, 1f), "arrows as well");
        Keyboard.current["upArrow"].isPressed = Keyboard.current["d"].isPressed = false;

        Keyboard.current["r"].wasPressedThisFrame = true;
        string chosen = Keys.Pressed(false);
        Is(chosen == "Keyboard/r", "a pressed key is found");
        Keys.Choose(Do.Jump, 0, chosen);
        Is(Keys.Down(Do.Jump) && Keys.Conflict(Do.Jump, 0) == Keys.NameOf(Do.Tug) && Keys.Conflict(Do.Tug, 0) == Keys.NameOf(Do.Jump), "one key for two things is seen from both sides");
        Keyboard.current["r"].wasPressedThisFrame = false;
        Keyboard.current["escape"].wasPressedThisFrame = true;
        Is(Keys.Pressed(false) == null && Keys.ChangedMind, "escape cannot be chosen");
        Is(Press.Back, "escape goes back");
        Keys.IsChoosing = true;
        Is(!Press.Back && !Press.Pause, "but not while somebody chooses");
        Keys.IsChoosing = false;
        Is(!Press.Back, "nor right after it");
        Time.frameCount += 2;
        Is(Press.Back, "and then again");
        Keyboard.current["escape"].wasPressedThisFrame = false;

        Start(typeof(Keys));
        Is(Keys.Cap(Do.Jump) == "R", "it is remembered");
        Keyboard.current = new Keyboard(false);
        Is(Keys.Cap(Do.Forward, 0) == "W" && Keys.Cap(Do.Jump) == "R", "another keyboard is found by itself");
        Keys.Choose(Do.Jump, 0, "");
        Is(Keys.Cap(Do.Jump, 0) == "-" && !Keys.Down(Do.Jump) && Keys.Conflict(Do.Jump, 0) == null, "no key at all is possible");
        Keys.Reset();
        Is(Keys.Cap(Do.Jump) == "space" && !PlayerPrefs.Kept.Keys.Any(k => k.StartsWith("Key ")), "as it was");

        Is(Keys.Cap(Do.Use, Keys.Pad) == "buttonWest" && !Keys.HasPad, "without a gamepad the button still has a name");
        var pad = Gamepad.current = new Gamepad();
        pad.wasUpdatedThisFrame = pad["dpad/up"].isPressed = pad["dpad/up"].wasPressedThisFrame = true;
        Is(Keys.Down(Do.Case), "a gamepad that comes later is read");
        InputSystem.Update();
        Is(Keys.IsPad && Keys.Cap(Do.Use) == "buttonWest" && Keys.Pressed(true) == "Gamepad/dpad/up", "and its buttons are the ones to show");
        pad["dpad/up"].isPressed = pad["dpad/up"].wasPressedThisFrame = false;
        pad["start"].wasPressedThisFrame = true;
        Is(Keys.Pressed(true) == null, "start stays what it is");
        Gamepad.current = null;
        Start(typeof(Keys));

        ButtonControl c = Keyboard.current["c"];
        (c.isPressed, c.wasPressedThisFrame) = (true, true);
        Is(Keys.Latch(false, Do.Crouch, false) && Keys.Latch(false, Do.Crouch, true) && !Keys.Latch(true, Do.Crouch, true), "pressing begins it and pressing again ends it");
        c.wasPressedThisFrame = false;
        Is(Keys.Latch(true, Do.Crouch, true) && !Keys.Latch(false, Do.Crouch, true), "holding changes nothing for who presses once");
        c.isPressed = false;
        Is(!Keys.Latch(true, Do.Crouch, false) && Keys.Latch(true, Do.Crouch, true), "letting go only ends it for who holds");
    }

    static void TryChapters()
    {
        Start(typeof(Chapters));
        SceneManager.Go("Menu");
        Is(Chapters.Now == 0 && Chapters.Reached == 0, "the first evening");
        SceneManager.Go("Start");
        Is(Chapters.Now == 0, "the drive is not worth going on with");
        SceneManager.Go("Hall");
        SceneManager.Go("Castle");
        Carried.WereLate = true;
        SceneManager.Go("Dinner");
        Carried.FeltTug = true;
        SceneManager.Go("Menu");
        Is(Chapters.Now == 3 && Chapters.Reached == 3, "stopped at dinner");

        Carried.WereLate = Carried.FeltTug = false;
        Start(typeof(Chapters));
        Chapters.Choose(Chapters.Now);
        Is(Chapters.Next == "Dinner" && Carried.WereLate && !Carried.FeltTug, "going on with what was true when dinner began");
        Chapters.Choose(0);
        Is(Chapters.Next == "Start" && !Carried.WereLate, "a new night knows nothing");
        SceneManager.Go("Start");
        Is(Chapters.Now == 3, "the old night is there until the hall of the new one");
        SceneManager.Go("Hall");
        Is(Chapters.Now == 1 && Chapters.Reached == 3, "a new night does not take the parts away");

        Session.Decides = false;
        SceneManager.Go("Escape");
        Is(Chapters.Now == 1 && Chapters.Reached == 3, "a guest remembers nothing of the night of somebody else");
        Chapters.Unpack("FeltTug");
        Is(Carried.FeltTug && !Carried.WereLate, "but hears what the host carries");
        (Session.Decides, NetWorld.Now) = (true, new NetWorld());
        SceneManager.Go("Escape");
        Is(NetWorld.Now.Carried == "FeltTug", "which the host says");
        SceneManager.Go("Home");
        Is(Chapters.Now == 7, "home is a part as well");
        SceneManager.Go("Menu");
        Is(Chapters.Now == 0 && Chapters.Reached == 7, "and after it the night is over");
    }

    static void TryPointing()
    {
        var chance = new System.Random(4);
        float Between(float a, float b) => a + (float)chance.NextDouble() * (b - a);
        for (int i = 0; i < 200000; i++)
        {
            var seen = new Vector3(Between(-30f, 30f), Between(-10f, 10f), Between(-30f, 30f));
            float aspect = Between(1.25f, 3.6f);
            bool isIn = PointRules.Find(seen, Between(60f, 90f), aspect, out Vector2 at);
            float side = 360f * aspect - PointRules.Side;
            if (Mathf.Abs(at.x) > side + 0.01f || !isIn && (at.y > PointRules.Top || at.y < PointRules.Bottom) || seen.z < 0f && (isIn || Mathf.Abs(Mathf.Abs(at.x) - side) > 0.01f || at.x < 0f != seen.x < 0f)) throw new Exception($"Wrong place for {seen}: {at}");
        }
        checks++;
        PointRules.Find(new Vector3(0f, 0f, 5f), 68f, 16f / 9f, out Vector2 middle);
        Is(middle == Vector2.zero, "straight ahead is the middle");

        var rules = new PointRules();
        int shown = 0;
        for (float t = 0f; t < 60f; t += 1f / 60f)
        {
            rules.Pass(1f / 60f);
            if (rules.Try()) shown++;
        }
        Is(shown >= 25 && shown <= 27, $"whoever keeps clicking for a minute gets {shown}");
        Is(PointRules.Strength(0f) == 0f && PointRules.Strength(1f) == 1f && PointRules.Strength(3.1f) == 0f, "it comes and goes");
    }

    static void TryPages()
    {
        for (int i = 0; i < HowPages.All.Length; i++)
        {
            HowPages.Page page = HowPages.All[i];
            Is(page.Words.Split(' ').Length <= 12, page.Words);
            foreach (Ink ink in HowPages.Draw(i))
                Is(ink.Points.All(p => Mathf.Abs(p.x) <= 320f && Mathf.Abs(p.y) <= 125f), "the drawing stays in its strip: " + page.Words);
        }
    }

    // The same measures as HowPage, so that a browser can show it.
    static string Show(string font)
    {
        var html = new StringBuilder($"<style>@font-face{{font-family:W;src:url('{font}')}}body{{margin:0;width:2100px;background:#555}}.c{{position:relative;float:left;width:690px;height:420px;margin:5px;background:#ece2cb;font:25px W;color:#2a2226}}.c>*{{position:absolute}}svg{{left:35px;top:0}}.k{{top:255px;width:100%;text-align:center;font-size:19px}}.k span{{background:#fff;border:2px solid #2a2226;padding:6px 11px;margin:5px}}.w{{top:310px;left:35px;width:620px;height:72px;text-align:center}}</style>");
        for (int i = 0; i < HowPages.All.Length; i++)
            for (int f = 0; f < 3; f += 2)
            {
                Ink ink = HowPages.Draw(i)[f];
                html.Append("<div class=c><svg width=620 height=250 viewBox='-310 -125 620 250'>");
                string At(int p) => string.Format(CultureInfo.InvariantCulture, "{0:0.0},{1:0.0} ", ink.Points[p].x, -ink.Points[p].y);
                for (int t = 0; t < ink.Triangles.Count; t += 3)
                {
                    Color32 color = ink.Colors[ink.Triangles[t]];
                    string paint = $"#{color.r:x2}{color.g:x2}{color.b:x2}";
                    html.Append($"<polygon points='{At(ink.Triangles[t])}{At(ink.Triangles[t + 1])}{At(ink.Triangles[t + 2])}' fill='{paint}' stroke='{paint}' stroke-width='.3'/>");
                }
                html.Append($"</svg><div class=k>{string.Concat(HowPages.All[i].Caps().Select(k => $"<span>{k}</span>"))}</div><div class=w>{HowPages.All[i].Words}</div></div>");
            }
        return html.ToString();
    }
}
