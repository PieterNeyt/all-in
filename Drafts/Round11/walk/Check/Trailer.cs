// What is held in the trailer, as TrailerActor.Hold with the numbers of plan.json. trailer
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static partial class Look
{
    static void Trailer(string to)
    {
        var all = new (string name, int body, string thing, float pace, Vector3 at, float turned, Vector3 hand, float wraps)[]
        {
            ("01 skeleton", 0, "Skeleton", 0.4f, V(-0.2f, 0.42f, 0.59f), 0f, V(0.17f, 0.7f, -0.05f), 19f), ("19 door", 0, "Skeleton", 2.4f, V(-0.2f, 0.42f, 0.59f), 0f, V(0.17f, 0.7f, -0.05f), 19f),
            ("07 bust", 2, "Bust of the host", 0.6f, V(0f, 0.6f, 0.45f), 180f, V(0.17f, 0.22f, 0.03f), 14f), ("07 chair", 3, "Golden chair", 0.6f, V(0f, 0.4f, 0.6f), 0f, V(0.225f, 0.8f, -0.26f), 19f),
        };
        Sheet($"{to}/trailer.png", 10, 190, 300, all.SelectMany(shot =>
        {
            var f = new Friend(shot.body); var seen = new List<byte[]>();
            GameObject o = UnityEngine.Object.Instantiate(things[shot.thing]); Transform thing = o.transform; Bounds size = BoundsOf(o);
            Vector3 middle = V(size.center.x, 0f, size.center.z); float shorts = 0f, deep = 0f, head = 0f, jolt = 0f; Vector3 was = V(0f, 0f, 0f), before = was;
            for (int i = 0; i < 420; i++)
            {
                f.Step(new BodyState { Place = V(0f, 0f, shot.pace * i * Tick) });
                Transform root = f.Gait.transform;
#if FIX1
                float rocks = f.Walker.Rocks, tilt = 2.5f, side = 0.03f;
#else
                float rocks = MathF.Sin(shot.pace * i * Tick * MathF.PI / 0.8f) * Mathf.Clamp01(shot.pace), tilt = 1.5f, side = 0.01f;
#endif
                Quaternion turn = root.rotation * Quaternion.Euler(0f, 0f, rocks * tilt) * Quaternion.Euler(0f, shot.turned, 0f);
                thing.SetPositionAndRotation(root.TransformPoint(shot.at + V(rocks * side, MathF.Abs(rocks) * 0.015f, 0f)) - turn * middle, turn);
                Vector3 right = thing.TransformPoint(shot.hand), left = thing.TransformPoint(Vector3.Scale(shot.hand, V(-1f, 1f, 1f)));
                if (Vector3.Dot(right - left, root.right) < 0f) (right, left) = (left, right);
                float around = MathF.Tan(shot.wraps * Mathf.Deg2Rad);
                Vector3[] at = { left, right };
                for (int k = 0; k < 2; k++)
                {
                    f.Walker.Has(k, at[k], root.rotation * Quaternion.LookRotation(Vector3.up, new Vector3(k == 0 ? -around : around, 0f, -1f)), false);
                    if (i > 150) shorts = MathF.Max(shorts, (at[k] - f.Walker.Arms[k].Upper.position).magnitude - f.Walker.ArmLength);
                }
                Vector3 hand = f.Walker.Arms[1].End.position; if (i > 150) jolt = MathF.Max(jolt, (hand - was * 2f + before).magnitude); (before, was) = (was, hand);
                if (i > 150 && i % 15 == 0)
                {
                    Solid held = SolidOf(o.GetComponentsInChildren<Transform>(), 0.03f);
                    deep = MathF.Max(deep, Depth(held, SolidOf(new[] { f.Walker.Body }, 0.03f))); head = MathF.Max(head, Depth(held, SolidOf(new[] { f.Walker.Head }, 0.03f)));
                }
                int every = shot.pace > 1f ? 5 : 8;
                if (i >= 178 && seen.Count < 10 && (i - 178) % every == 0) { Vector3 m = f.Gait.transform.position; seen.Add(Shot(m + V(1.7f, 1.25f, 2.3f), m + V(0f, 0.85f, 0f), 42f, 190, 300, Even(m), f.Who.gameObject, o)); }
            }
            Console.WriteLine($"{shot.name,-12} hand from its place {MathF.Max(0f, shorts) * 100f:0.0} cm, loot in torso {deep * 100f:0.0}, in head {head * 100f:0.0}, hand jolt {jolt * 100f:0.0}");
            return seen;
        }));
    }
}
