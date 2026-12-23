using System;
using System.Linq;
using UnityEngine;

public static class After
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static readonly (string name, Speaker who)[] Cast = { ("nerd", Speaker.Nerd), ("big", Speaker.Driver), ("pip", Speaker.Tourist), ("bro", Speaker.Bro), ("host", Speaker.Host) };

    static SeatKind KindOf(string kind) => kind switch { "dining" => SeatKind.Dining, "throne" => SeatKind.Throne, "small" => SeatKind.Small, _ => SeatKind.Soft };

    public static void Sheet(string kind, string path)
    {
        var cast = Cast.Where(c => c.name != "host" || kind is "dining" or "throne" or "van").Where(c => kind != "throne" || c.name == "host").Where(c => kind != "wheel" || c.name == "big").ToArray();
        var parts = new Picture[cast.Length * 3];
        Mesh floor = Program.Ground();
        GameObject[] things = Program.Place(kind);
        float up = kind is "van" or "wheel" ? 0.35f : 0f;
        for (int n = 0; n < cast.Length; n++)
        {
            var (root, gait, walker) = Program.Body(cast[n].who);
            var shape = new Seating.Shape();
            Seating.Work(shape, walker, KindOf(kind), Vector3.zero, Quaternion.identity, new Vector2(0f, -4f), 1f);
            shape.Put(walker);
            int row = n;
            System.Threading.Tasks.Parallel.For(0, 3, v => Program.Draw(parts[row * 3 + v] = new Picture(300, 340), Program.Views[v].eye + V(0f, up, 0f), Program.Views[v].at + V(0f, up, 0f), root, things, floor));
        }
        Picture.Join(Program.Turned(parts, 3), cast.Length).Save(path);
    }
}

public static class Moves
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    const float Delta = 1f / 60f;

    // Down and up again beside a dining chair, with what each part does at most.
    public static void Strip(Speaker who, string path)
    {
        const int Frames = 9;
        var (root, gait, walker) = Program.Body(who);
        var sitter = new Sitter();
        GameObject[] things = Program.Place("dining");
        Mesh floor = Program.Ground();
        var parts = new Picture[Frames * 2];
        Vector3 stand = V(0.82f, 0f, 0f); float turn = -90f;
        Transform[] seen = { walker.Body, walker.Head, walker.Arms[0].End, walker.Arms[1].End, walker.Legs[0].End, walker.Legs[1].End };
        string[] names = { "hips", "head", "hand L", "hand R", "foot L", "foot R" };
        var last = new Vector3[6]; var fastest = new float[6]; var when = new float[6];
        float eyeFastest = 0f; Vector3 eyeLast = default;
        float tall = who == Speaker.Nerd ? 1.76f : 1.4f;
        for (int k = -90; k < 330; k++)
        {
            Time.time = (k + 90) * Delta;
            root.SetPositionAndRotation(stand, Quaternion.Euler(0f, turn, 0f));
            if (k == 0) sitter.Sit(SeatKind.Dining, Vector3.zero, Quaternion.identity);
            if (k == 180) sitter.Stand();
            gait.Show(Delta);
            Vector2 look = Vector2.zero;
            sitter.Show(walker, look, Delta);
            Vector3 eye = walker.Head.position;
            if (k > 0) eyeFastest = Mathf.Max(eyeFastest, (eye - eyeLast).magnitude / Delta);
            eyeLast = eye;
            for (int n = 0; n < 6; n++)
            {
                float speed = (seen[n].position - last[n]).magnitude / Delta;
                if (k >= 0 && speed > fastest[n]) (fastest[n], when[n]) = (speed, k * Delta);
                last[n] = seen[n].position;
            }
            int frame = k < 60 ? k / 7 : -1;
            if (k < 0 || frame < 0 || frame >= Frames || k % 7 != 0) continue;
            for (int v = 0; v < 2; v++) Program.Draw(parts[v * Frames + frame] = new Picture(220, 330), v == 0 ? V(3f, 1.2f, 1.6f) : V(0.6f, 1.4f, 3.4f), V(0.15f, 0.85f, 0.1f), root, things, floor, 38f);
        }
        Picture.Join(parts, Frames).Save(path);
        Console.WriteLine($"{who}: " + string.Join(", ", names.Select((n, i) => $"{n} {fastest[i]:0.0} m/s at {when[i]:0.00}")) + $", eyes {eyeFastest:0.0}");
    }

    // What the player sees: ahead, down on the plate, straight down, aside.
    public static void Eyes(string path)
    {
        var parts = new Picture[10];
        Mesh floor = Program.Ground();
        GameObject[] things = Program.Place("dining");
        Vector2[] looks = { V2(0f, -8f), V2(0f, -45f), V2(0f, -80f), V2(75f, -30f), V2(120f, -50f) };
        for (int n = 0; n < 2; n++)
        {
            var (root, _, walker) = Program.Body(n == 0 ? Speaker.Nerd : Speaker.Driver);
            var shape = new Seating.Shape();
            Vector3 eye = Seating.EyeOf(walker, SeatKind.Dining);
            Console.WriteLine($"{walker.Who} eyes at {eye}");
            for (int k = 0; k < looks.Length; k++)
            {
                Seating.Work(shape, walker, SeatKind.Dining, Vector3.zero, Quaternion.identity, looks[k], 1f);
                shape.Put(walker);
                var p = parts[n * 5 + k] = new Picture(420, 260);
                Vector3 at = eye + Quaternion.Euler(-looks[k].y, looks[k].x, 0f) * Vector3.forward;
                p.Draw(floor, Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), eye, at, 62f);
                p.Draw(root, eye, at, 62f, true);
                foreach (GameObject thing in things) p.Draw(thing.transform, eye, at, 62f);
            }
        }
        Picture.Join(parts, 5).Save(path);
        static Vector2 V2(float x, float y) => new Vector2(x, y);
    }

    public static void Bite(string path)
    {
        var parts = new Picture[14];
        Mesh floor = Program.Ground();
        GameObject[] things = Program.Place("dining");
        for (int n = 0; n < 2; n++)
        {
            var (root, _, walker) = Program.Body(n == 0 ? Speaker.Nerd : Speaker.Driver);
            var shape = new Seating.Shape();
            for (int k = 0; k < 7; k++)
            {
                Seating.Work(shape, walker, SeatKind.Dining, Vector3.zero, Quaternion.identity, new Vector2(0f, -10f), 1f, k / 6f);
                shape.Put(walker);
                Program.Draw(parts[n * 7 + k] = new Picture(240, 260), V(1.4f, 1.5f, 1.5f), V(0f, 1.1f, 0.15f), root, things, floor, 40f);
            }
        }
        Picture.Join(parts, 7).Save(path);
    }
}
