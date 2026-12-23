using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// The figures in motion, on a flat floor, sixty times a second.
public static class Poses
{
    const float Delta = 1f / 60f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public class Actor
    {
        public readonly Transform Root;
        public readonly Gait Gait;
        public readonly OwnBody Body;
        public Vector3 Place;
        public float Turn, Crouch;

        public Actor(GameObject model, Speaker who, Vector3 place, float turn)
        {
            var root = new GameObject("Root");
            Root = root.transform;
            model.transform.SetParent(Root, false);
            var walker = model.AddComponent<Walker>();
            walker.Find(who, Walker.Hold.Side);
            (Body, Gait) = (root.AddComponent<OwnBody>(), root.AddComponent<Gait>());
            (Gait.Walker, Gait.Seed) = (walker, 7);
            (Body.Player, Body.Gait) = (root.AddComponent<Player>(), Gait);
            Body.Player.Who = who;
            (Place, Turn) = (place, turn);
            Show();
        }

        public void Show()
        {
            Root.SetPositionAndRotation(Place, Quaternion.Euler(0f, Turn, 0f));
            Gait.Crouch = Crouch;
            Gait.Show(Delta);
        }

        public void Walk(float seconds, Vector3 speed)
        {
            for (float t = 0f; t < seconds; t += Delta) { Place += speed * Delta; Show(); }
        }
    }

    static Mesh Case()
    {
        var s = new Sculpt();
        Paint leather = Paint.Of("#8a5426", 0.4f), strap = Paint.Of("#3a2010", 0.4f);
        s.Box(leather, V(0f, 0.255f, 0f), V(0.33f, 0.215f, 0.1f), 0.045f, null, 4);
        s.Tube(strap, 0.012f, 8, V(-0.08f, 0.465f, 0f), V(-0.07f, 0.505f, 0f), V(-0.035f, 0.522f, 0f), V(0.035f, 0.522f, 0f), V(0.07f, 0.505f, 0f), V(0.08f, 0.465f, 0f));
        return s.ToMesh("Case");
    }

    static void Floor(Picture p, Vector3 around, Vector3 eye, Vector3 at, float lens)
    {
        var s = new Sculpt();
        for (int x = -6; x < 6; x++)
            for (int z = -6; z < 6; z++)
                s.Prism(Paint.Of((x + z & 1) == 0 ? "#4a4448" : "#575055"), V(MathF.Floor(around.x) + x * 0.5f, -0.02f, MathF.Floor(around.z) + z * 0.5f), new Vector2(0.25f, 0.25f), V(MathF.Floor(around.x) + x * 0.5f, 0f, MathF.Floor(around.z) + z * 0.5f), new Vector2(0.25f, 0.25f));
        p.Draw(s.ToMesh("Floor"), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), eye, at, lens);
    }

    public static void Suitcase(string path)
    {
        Mesh mesh = Case();
        Show.Sheet(path, 4, 2, 420, 520, (p, i) =>
        {
            var nerd = new Actor(People.Build(People.Friends[0]), Speaker.Nerd, Vector3.zero, 0f);
            nerd.Gait.CaseHigh = 0.522f * 0.8f;
            nerd.Crouch = i == 4 ? 1f : 0f;
            nerd.Walk(1f + i * 0.13f, i == 0 || i == 4 || i == 5 ? Vector3.zero : V(0f, 0f, i == 3 ? 4.3f : 2.3f));
            var item = new GameObject("Case").transform;
            item.localScale = Vector3.one * 0.8f;
            nerd.Gait.Carry(item);
            Vector3 middle = nerd.Place + V(0f, 0.95f, 0f), eye = middle + (i == 1 ? V(-3.4f, 0.1f, 0f) : i == 2 ? V(-2f, 0.1f, -2.6f) : V(-2f, 0.2f, 2.8f)), at = middle;
            float lens = 40f;
            // From his own eyes, down to the side, and the hand from close by.
            bool isOwn = i == 5 || i == 6;
            if (isOwn) (eye, at, lens) = (nerd.Place + V(0f, 1.76f, 0.16f), nerd.Place + V(-0.3f, 0.75f, 0.45f), 65f);
            if (i == 7) (eye, at, lens) = (nerd.Gait.Walker.Arms[0].End.position + V(-0.5f, 0.05f, 0.45f), nerd.Gait.Walker.Arms[0].End.position + V(0f, -0.1f, 0f), 45f);
            Floor(p, nerd.Place, eye, at, lens);
            p.Draw(nerd.Root, eye, at, lens, isOwn);
            p.Draw(mesh, Matrix4x4.TRS(item.position, item.rotation, item.localScale), eye, at, lens);
        });
    }

    public static void Low(string path)
    {
        Show.Sheet(path, 4, 1, 420, 520, (p, i) =>
        {
            var big = new Actor(People.Build(People.Friends[1]), Speaker.Driver, Vector3.zero, 0f) { Crouch = i < 2 ? 1f : 0f };
            big.Walk(1.2f, i < 2 ? Vector3.zero : V(0f, 0f, i == 2 ? 2.3f : 4.3f));
            Vector3 at = big.Place + V(0f, i < 2 ? 0.4f : 0.7f, 0f), eye = big.Place + V(0.8f, 0.03f, i % 2 == 0 ? 1.3f : -1.3f);
            if (i == 3) (at, eye) = (big.Place + V(0f, 0.85f, -0.15f), big.Place + V(0.1f, 0.65f, -0.9f));
            p.Draw(big.Root, eye, at, 60f);
        });
    }

    public static void Tied(string path)
    {
        MethodInfo late = typeof(Chain).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance), awake = typeof(Chain).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
        // Where the big one stands and how he is turned, and how the nerd is turned.
        (Vector3 place, float turn, float nerd)[] all = { (V(1f, 0f, 0f), 0f, 0f), (V(1.9f, 0f, 0f), 0f, 0f), (V(0f, 0f, 2f), 180f, 0f), (V(0f, 0f, 2f), 0f, 0f), (V(-2f, 0f, 0f), 0f, 0f), (V(0f, 0f, 2f), 180f, 0f), (V(0f, 0f, 1.9f), 0f, 0f), (V(0f, 0f, -2f), 90f, 0f) };
        Time.deltaTime = Delta;
        for (int i = 0; i < all.Length; i++)
        {
            var nerd = new Actor(People.Build(People.Friends[0]), Speaker.Nerd, Vector3.zero, all[i].nerd);
            var big = new Actor(People.Build(People.Friends[1]), Speaker.Driver, all[i].place * 0.6f, all[i].turn);
            var chain = new Chain { Bodies = new[] { nerd.Body, big.Body }, Sound = new GameObject("Clinks").AddComponent<AudioSource>() };
            nerd.Gait.CaseHigh = 0.522f * 0.8f;
            awake.Invoke(chain, null);
            chain.Attach();
            for (int k = 0; k < 150; k++)
            {
                big.Place = Vector3.Lerp(big.Place, all[i].place, 0.05f);
                nerd.Show();
                big.Show();
                UnityEngine.Graphics.Drawn.Clear();
                late.Invoke(chain, null);
            }
            pictures[i] = (nerd, big, UnityEngine.Graphics.Drawn.ToArray());
            float longest = 0f;
            for (int k = 1; k < chainLinks(pictures[i].links).Length; k++) longest = Mathf.Max(longest, (chainLinks(pictures[i].links)[k] - chainLinks(pictures[i].links)[k - 1]).magnitude);
            Console.WriteLine($"{i}: longest step between links {longest:0.000} (0.056 is right), drawn {nerd.Gait.Drawn[1]} {big.Gait.Drawn[0]} {big.Gait.Drawn[1]}");
        }
        Show.Sheet(path, 4, 2, 420, 520, (p, i) =>
        {
            (Actor nerd, Actor big, var links) = pictures[i];
            Vector3 middle = big.Place / 2f + V(0f, 0.95f, 0f), eye = middle + Quaternion.Euler(0f, i >= 2 && i != 4 ? 65f : 10f, 0f) * V(0f, 0.6f, 3.6f), at = middle;
            float lens = 58f;
            Actor own = i == 5 ? nerd : i == 6 ? nerd : null;
            if (own != null) (eye, at, lens) = (own.Place + V(0f, 1.76f, 0.16f), own.Place + V(0f, 1.2f, 1.2f), 65f);
            Floor(p, middle, eye, at, lens);
            p.Draw(nerd.Root, eye, at, lens, own == nerd);
            p.Draw(big.Root, eye, at, lens);
            foreach ((Mesh mesh, Matrix4x4 place) in links) p.Draw(mesh, place, eye, at, lens);
        });
    }

    // The big one walks around the nerd on a tight chain: no hand may jump.
    public static void Circle()
    {
        MethodInfo late = typeof(Chain).GetMethod("LateUpdate", BindingFlags.NonPublic | BindingFlags.Instance), awake = typeof(Chain).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
        Time.deltaTime = Delta;
        var nerd = new Actor(People.Build(People.Friends[0]), Speaker.Nerd, Vector3.zero, 0f);
        var big = new Actor(People.Build(People.Friends[1]), Speaker.Driver, V(1f, 0f, 0f), 0f);
        var chain = new Chain { Bodies = new[] { nerd.Body, big.Body }, Sound = new GameObject("Clinks").AddComponent<AudioSource>() };
        nerd.Gait.CaseHigh = 0.522f * 0.8f;
        awake.Invoke(chain, null);
        chain.Attach();
        var was = new Vector3[2];
        float fastest = 0f, longest = 0f, closest = 9f, cuffOff = 0f;
        for (int k = 0; k < 1200; k++)
        {
            float a = k * 0.6f * Mathf.Deg2Rad;
            big.Place = V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Mathf.Lerp(1f, 2.05f, k / 60f);
            nerd.Show();
            big.Show();
            UnityEngine.Graphics.Drawn.Clear();
            late.Invoke(chain, null);
            Vector3[] spots = chainLinks(UnityEngine.Graphics.Drawn.ToArray());
            for (int i = 1; i < spots.Length; i++) longest = Mathf.Max(longest, (spots[i] - spots[i - 1]).magnitude);
            Matrix4x4[] cuffs = UnityEngine.Graphics.Drawn.Where(d => d.Item1.name == "Cuff").Select(d => d.Item2).ToArray();
            for (int i = 0; i < 2; i++)
            {
                Actor who = i == 0 ? nerd : big;
                Vector3 hand = who.Root.InverseTransformPoint(who.Gait.Walker.Arms[1].End.position), middle = who.Gait.Walker.Body.position;
                if (k > 90) fastest = Mathf.Max(fastest, (hand - was[i]).magnitude / Delta);
                was[i] = hand;
                if (i == 0) closest = Mathf.Min(closest, new Vector2(who.Gait.Walker.Arms[1].End.position.x - middle.x, who.Gait.Walker.Arms[1].End.position.z - middle.z).magnitude);
                if (i == 0) cuffOff = Mathf.Max(cuffOff, (cuffs[0].Place - who.Gait.Walker.Arms[1].End.position).magnitude);
            }
        }
        Console.WriteLine($"Twice around: fastest hand {fastest:0.0} m/s, longest step between links {longest:0.000}, wrist of the nerd at least {closest:0.00} from the middle of his body, cuff at most {cuffOff:0.000} from the wrist");
    }

    static readonly (Actor nerd, Actor big, (Mesh, Matrix4x4)[] links)[] pictures = new (Actor, Actor, (Mesh, Matrix4x4)[])[8];

    static Vector3[] chainLinks((Mesh mesh, Matrix4x4 place)[] links) => links.Where(l => l.mesh.name == "Chain link").Select(l => l.place.Place).ToArray();

    public static void Backwards(string path)
    {
        Show.Sheet(path, 5, 2, 340, 520, (p, i) =>
        {
            var host = new Actor(Host.Build(), Speaker.Host, Vector3.zero, 0f);
            host.Walk(0.5f, Vector3.zero);
            host.Gait.RunsBack = true;
            host.Walk(0.5f + i % 5 * 0.05f, V(0f, 0f, -7.25f));
            Transform head = host.Gait.Walker.Head;
            head.rotation = Quaternion.Euler(0f, 0f, 11f);
            Vector3 middle = host.Place + V(0f, 1f, 0f), eye = middle + (i < 5 ? V(3f, 0.1f, 0.6f) : V(0.2f, 0.5f, 3f));
            Floor(p, middle, eye, middle, 48f);
            p.Draw(host.Root, eye, middle, 48f);
        });
    }
}
