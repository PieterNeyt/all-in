using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public class Mixer { public static Mixer Here = new Mixer(); public AudioSource Play(string name, Vector3 place, float loudness) => null; }

// Plays every bit on a flat floor, sixty times a second, and draws it. Run: bash run.sh <folder> [bits]
public static class BitShow
{
    const float Delta = 1f / 60f;
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    class Actor
    {
        public Transform Root; public Gait Gait; public NpcBody Body; public Vector3 Place; public float Turn;
        static readonly MethodInfo update = typeof(NpcBody).GetMethod("Update", Hidden), late = typeof(NpcBody).GetMethod("LateUpdate", Hidden);
        public Actor(int model, Speaker who, Vector3 place, float turn)
        {
            GameObject figure = People.Build(People.Friends[model]);
            Root = new GameObject("Root").transform;
            figure.transform.SetParent(Root, false);
            var walker = figure.AddComponent<Walker>();
            walker.Find(who, Walker.Hold.Side);
            (Gait, Body) = (Root.gameObject.AddComponent<Gait>(), Root.gameObject.AddComponent<NpcBody>());
            (Gait.Walker, Gait.Seed, Body.Gait, Place, Turn) = (walker, 7, Gait, place, turn);
        }
        public void Step(NpcAct act)
        {
            Root.SetPositionAndRotation(Place, Quaternion.Euler(0f, Turn, 0f));
            Body.Act = act;
            update.Invoke(Body, null);
            Gait.Show(Delta);
            late.Invoke(Body, null);
        }
    }

    static Mesh Boxed(string color, Vector3 middle, Vector3 half) { var s = new Sculpt(); s.Box(Paint.Of(color, 0.3f), middle, half, 0.01f); return s.ToMesh("Box"); }

    static Mesh Ground()
    {
        var s = new Sculpt();
        for (int x = -4; x < 5; x++) for (int z = -4; z < 5; z++) s.Prism(Paint.Of((x + z & 1) == 0 ? "#4a4448" : "#575055"), V(x * 0.5f, -0.02f, z * 0.5f), new Vector2(0.25f, 0.25f), V(x * 0.5f, 0f, z * 0.5f), new Vector2(0.25f, 0.25f));
        return s.ToMesh("Floor");
    }

    static readonly (string name, NpcAct act, float seconds, string who)[] All =
    {
        ("lift", NpcAct.Lift, 7.6f, "b"), ("mirror", NpcAct.Mirror, 7.4f, "b"), ("curl", NpcAct.Curl, 9.3f, "b"), ("case", NpcAct.Curl, 9.3f, "b"), ("close", NpcAct.TooClose, 5.8f, "b"), ("pat", NpcAct.Pat, 4.4f, "b"), ("stretch", NpcAct.Stretch, 6.8f, "b"), ("sideways", NpcAct.Sideways, 3f, "b"), ("squats", NpcAct.Squats, 9f, "b"),
        ("closeup", NpcAct.CloseUp, 5f, "p"), ("copy", NpcAct.Copy, 8.3f, "p"), ("knight", NpcAct.Knight, 8f, "p"), ("stamp", NpcAct.Stamp, 8.2f, "p"), ("spot", NpcAct.Spot, 8.4f, "bp"), ("five", NpcAct.HighFive, 4.6f, "bp"), ("still", NpcAct.StandStill, 9.4f, "bp"),
    };

    public static void Main(string[] args)
    {
        System.IO.Directory.CreateDirectory(args[0]);
        Time.deltaTime = Delta;
        Mesh floor = Ground();
        foreach (var (name, act, seconds, who) in All)
        {
            if (args.Length > 1 && !args.Skip(1).Contains(name)) continue;
            const int Frames = 10;
            bool isPair = who.Length == 2, isBehind = act == NpcAct.Spot;
            float apart = act == NpcAct.HighFive ? 1.2f : isBehind ? 0.9f : 0.85f;
            Physics.Table = act == NpcAct.Pat ? 0.75f : act == NpcAct.Stamp ? 1.05f : 0f;
            var actors = new List<Actor>();
            if (who.Contains('b')) actors.Add(new Actor(3, Speaker.Bro, V(0f, 0f, isPair ? -apart / 2f : 0f), isBehind ? 180f : 0f));
            if (who.Contains('p')) actors.Add(new Actor(2, Speaker.Tourist, V(0f, 0f, isPair ? apart / 2f : 0f), isPair ? 180f : 0f));
            // What is picked up.
            NpcProp prop = null;
            Mesh thing = null;
            if (act == NpcAct.Curl || act == NpcAct.Stamp)
            {
                prop = new GameObject("Prop").AddComponent<NpcProp>();
                bool isCase = name == "case";
                (prop.For, prop.Hangs) = (act, isCase);
                prop.transform.position = act == NpcAct.Stamp ? V(0.12f, 1.05f, 0.55f) : V(0f, 0f, 0.58f);
                prop.transform.localScale = Vector3.one * (isCase ? 0.8f : 1f);
                (prop.Grip, prop.InHand) = act == NpcAct.Stamp ? (V(0f, 0.09f, 0f), Quaternion.identity) : isCase ? (V(0f, 0.522f, 0f), Quaternion.identity) : (V(0f, 0.22f, 0f), Quaternion.Euler(90f, 0f, 0f));
                thing = act == NpcAct.Stamp ? Boxed("#a0502c", V(0f, 0.05f, 0f), V(0.03f, 0.05f, 0.03f)) : isCase ? Boxed("#8a5426", V(0f, 0.255f, 0f), V(0.33f, 0.215f, 0.1f)) : Boxed("#c9c4b0", V(0f, 0.21f, 0f), V(0.04f, 0.21f, 0.04f));
                typeof(NpcProp).GetMethod("Awake", Hidden).Invoke(prop, null);
                typeof(NpcProp).GetMethod("OnEnable", Hidden).Invoke(prop, null);
            }
            Vector3 start = prop != null ? prop.transform.position : Vector3.zero;
            MethodInfo back = typeof(NpcProp).GetMethod("LateUpdate", Hidden);
            void Step(NpcAct now, float dt)
            {
                foreach (Actor a in actors) { if (act == NpcAct.Sideways) { a.Turn = 72f; a.Place += V(0f, 0f, 2f * Delta); } a.Step(now); }
                if (prop != null) back.Invoke(prop, null);
            }
            for (int i = 0; i < 90; i++) Step(NpcAct.None, 0f);
            var parts = new Picture[Frames * 2];
            float slid = 0f, fastest = 0f, under = 0f, worstAt = 0f;
            var ankle = new Vector3[4];
            var hands = actors.SelectMany(a => a.Gait.Walker.Arms.Select(l => a.Root.InverseTransformPoint(l.End.position))).ToArray();
            int steps = (int)(seconds / Delta);
            for (int k = 0; k < steps + 60; k++)
            {
                Step(k < steps ? act : NpcAct.None, Delta);
                int n = 0;
                foreach (Actor a in actors) foreach (var leg in a.Gait.Walker.Legs) { under = Mathf.Min(under, leg.End.position.y - 0.085f); slid = Mathf.Max(slid, leg.End.position.y - 0.085f); n++; }
                Vector3[] now = actors.SelectMany(a => a.Gait.Walker.Arms.Select(l => a.Root.InverseTransformPoint(l.End.position))).ToArray();
                for (int h = 0; h < now.Length; h++) if ((now[h] - hands[h]).magnitude / Delta > fastest) (fastest, worstAt) = ((now[h] - hands[h]).magnitude / Delta, k * Delta);
                hands = now;
                int frame = k * Frames / steps;
                if (k >= steps || (k - steps / Frames / 2) % (steps / Frames) != 0 || frame >= Frames || parts[frame] != null) continue;
                for (int view = 0; view < 2; view++)
                {
                    Vector3 from = act == NpcAct.Sideways ? actors[0].Place : Vector3.zero, at = from + V(0f, 0.85f, 0.15f), eye = at + (view == 0 ? V(2.9f, 0.35f, 0.5f) : isPair ? V(1.9f, 0.6f, 2.2f) : V(-1.1f, 0.35f, 2.8f));
                    var p = parts[view * Frames + frame] = new Picture(230, 330);
                    p.Draw(floor, Matrix4x4.TRS(from, Quaternion.identity, Vector3.one), eye, at, 42f);
                    foreach (Actor a in actors) p.Draw(a.Root, eye, at, 42f);
                    if (Physics.Table > 0f) p.Draw(Boxed("#4c3424", V(0f, Physics.Table - 0.03f, 0.82f), V(0.8f, 0.03f, 0.37f)), Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one), eye, at, 42f);
                    if (prop != null) p.Draw(thing, Matrix4x4.TRS(prop.transform.position, prop.transform.rotation, prop.transform.lossyScale), eye, at, 42f);
                }
            }
            Picture.Join(parts, Frames).Save($"{args[0]}/{name}.png");
            Console.WriteLine($"{name}: ankle from {under:0.000} to {slid:0.000} above standing, fastest hand {fastest:0.0} m/s at {worstAt:0.0} s" + (prop != null ? $", thing back within {(prop.transform.position - start).magnitude:0.000} m" : ""));
            if (prop != null) typeof(NpcProp).GetMethod("OnDisable", Hidden).Invoke(prop, null);
        }
    }
}
