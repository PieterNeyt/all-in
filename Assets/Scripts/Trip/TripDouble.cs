using System;
using System.Collections.Generic;
using UnityEngine;

// A copy of a friend that only the trip draws: the model without anything that thinks. Of a real friend it takes the pose, and hides him as long as it is there.
public class TripDouble
{
    static readonly string[] Ends = { " L", " R" };

    public readonly Speaker Who;
    public readonly TripFriend Real;
    public readonly GameObject Root;
    public readonly Walker Walker;
    readonly List<(Transform mine, Transform his)> pairs = new List<(Transform, Transform)>();
    readonly (Transform mine, Transform his)[] fists;
    readonly MeshRenderer[] hands;
    Renderer[] hidden = Array.Empty<Renderer>();
    bool[] were;
    readonly Quaternion[] rest;
    readonly Transform[] joints;
    readonly MeshRenderer[] head;

    public Transform Head => Walker.Head;
    public Transform Body => Walker.Body;

    public TripDouble(Speaker who, TripFriend real = null)
    {
        (Who, Real) = (who, real);
        Root = UnityEngine.Object.Instantiate(TripSkins.Now.Friends[(int)who]);
        Root.name = "Trip " + who;
        Walker = Root.AddComponent<Walker>();
        Walker.Find(who, Walker.Hold.Side);
        joints = Root.GetComponentsInChildren<Transform>(true);
        rest = Array.ConvertAll(joints, j => j.localRotation);
        head = Head.GetComponentsInChildren<MeshRenderer>();
        if (real == null) return;
        Pair(Root.transform, real.Root);
        Hide(real);
        fists = pairs.FindAll(p => p.mine.name == "Fist").ToArray();
        hands = Array.ConvertAll(fists, f => f.mine.parent.GetComponent<MeshRenderer>());
        Follow();
    }

    // Also somebody who stands where you do not look: there is never one too many of him.
    public void Hide(TripFriend friend)
    {
        hidden = friend.Root.GetComponentsInChildren<Renderer>(true);
        were = Array.ConvertAll(hidden, r => r.enabled);
    }

    void Pair(Transform mine, Transform his)
    {
        pairs.Add((mine, his));
        foreach (Transform part in mine)
        {
            Transform other = his.Find(part.name);
            if (other != null) Pair(part, other);
        }
    }

    // In the pose of the real one, who has moved already. Gait shows his hands again every frame.
    public void Follow()
    {
        foreach (Renderer part in hidden) part.enabled = false;
        if (Real == null) return;
        Root.transform.SetPositionAndRotation(Real.Root.position, Real.Root.rotation);
        for (int i = 1; i < pairs.Count; i++) pairs[i].mine.SetLocalPositionAndRotation(pairs[i].his.localPosition, pairs[i].his.localRotation);
        for (int i = 0; i < 2; i++)
        {
            bool isShut = fists[i].his.gameObject.activeSelf;
            fists[i].mine.gameObject.SetActive(isShut);
            hands[i].enabled = !isShut;
        }
    }

    public void ShowHead(bool isShown)
    {
        foreach (MeshRenderer part in head) part.enabled = isShown;
    }

    // A straight walk on a flat floor, as it is after so many seconds. Without speed he stands.
    public void Walk(Vector3 from, Vector3 way, float speed, float at)
    {
        float leg = Walker.Legs[0].Lower.localPosition.magnitude + Walker.Legs[0].End.localPosition.magnitude, stride = leg * 1.15f, gone = speed * at, moving = Mathf.Clamp01(speed * 4f), wave = gone / stride * 2f * Mathf.PI;
        Quaternion heading = Quaternion.LookRotation(way);
        Vector3 place = from + way * gone, left = default, right = default;
        Vector2 heels = default;
        for (int i = 0; i < 2; i++)
        {
            float phase = gone / stride + i * 0.5f, n = Mathf.Floor(phase), t = Mathf.Clamp01((phase - n) / 0.4f);
            Vector3 Plant(float step) => from + way * ((step + 0.7f - i * 0.5f) * stride) + heading * Vector3.right * Walker.Apart(i);
            Vector3 foot = Vector3.Lerp(place + heading * Vector3.right * Walker.Apart(i), Vector3.Lerp(Plant(n - 1f), Plant(n), Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.09f * leg), moving);
            heels[i] = 34f * moving * (phase - n < 0.4f ? 1f - Mathf.SmoothStep(0f, 1f, t / 0.7f) : Mathf.SmoothStep(0f, 1f, (phase - n - 0.62f) / 0.38f));
            foot += (way * 0.07f + Vector3.up * 0.075f) * (heels[i] / 45f);
            if (i == 0) left = foot; else right = foot;
        }
        Walker.Stand(place, heading, left, right, Quaternion.Euler(3f * moving, Mathf.Sin(wave) * 4f * moving, Mathf.Cos(wave) * 2f * moving), Mathf.Sin(at * 1.6f) * 0.003f);
        for (int i = 0; i < 2; i++)
        {
            Walker.Legs[i].End.rotation *= Quaternion.Euler(heels[i], 0f, 0f);
            Walker.Open(i);
            Walker.Hand(i, Walker.Hanging(i) + way * (Mathf.Sin(wave + (i == 0 ? 0f : Mathf.PI)) * -0.13f * moving));
        }
    }

    // The head goes along as far as a neck can.
    public void LookAt(Vector3 place, float share, float roll = 0f)
    {
        Quaternion straight = Body.rotation, wanted = Quaternion.LookRotation(place - Head.TransformPoint(0f, 0.18f, 0f), Vector3.up);
        Head.rotation = Quaternion.Slerp(straight, Quaternion.RotateTowards(straight, wanted, 75f), share) * Quaternion.Euler(0f, 0f, roll);
    }

    // As a figure to cut out: arms and legs wide, the feet and hands from their side.
    public void Spread(float share)
    {
        for (int i = 0; i < joints.Length; i++)
            if (Flat(joints[i].name, rest[i]) is Quaternion turn) joints[i].localRotation = Quaternion.Slerp(joints[i].localRotation, turn, share);
    }

    public static Quaternion? Flat(string joint, Quaternion rest)
    {
        if (joint == "Body" || joint == "Head") return Quaternion.identity;
        if (joint == "Lid L" || joint == "Lid R") return rest * Quaternion.Euler(-12f, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            if (!joint.EndsWith(Ends[i])) continue;
            float side = i == 0 ? -1f : 1f;
            switch (joint.Substring(0, joint.Length - 2))
            {
                case "Upper arm": return Quaternion.Euler(0f, 0f, side * 52f);
                case "Lower arm": return Quaternion.Euler(0f, 0f, side * -14f);
                case "Hand": return Quaternion.Euler(0f, side * -78f, 0f);
                case "Upper leg": return Quaternion.Euler(0f, side * 5f, side * 17f);
                case "Lower leg": return Quaternion.Euler(0f, 0f, side * -5f);
                case "Foot": return Quaternion.Euler(0f, side * 62f, 0f);
            }
        }
        return null;
    }

    public void Gone()
    {
        for (int i = 0; i < hidden.Length; i++) if (hidden[i] != null) hidden[i].enabled = were[i];
        TripCast.Remove(Root);
    }
}
