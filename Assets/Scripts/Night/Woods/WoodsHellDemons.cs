using System;
using UnityEngine;

// They stand between the trees on the way to the man, and there are only a few, because they see you. The head of each follows one player, a little late. Whoever comes too near gets it full in the face, once.
public class WoodsHellDemons : WoodsPart
{
    const float Sees = 30f, Turns = 75f, Roars = 5.2f, RoarLasts = 2.3f, StepsBack = 0.5f;

    [Serializable]
    public struct Demon
    {
        public Transform Whole, Head, Jaw;
    }

    static readonly string[] Says = { "We kept your place.", "You came by yourself.", "Do not wake him.", "There is room on the cliff.", "He is not dead.", "Stay." };

    public Demon[] All;
    // Which one roars, and where. For WoodsSounds.
    public static event Action<Vector3> Roared;

    float[] since, late;
    Vector3[] seen, stood;
    float calm;

    void Awake()
    {
        (since, late, seen) = (new float[All.Length], new float[All.Length], new Vector3[All.Length]);
        stood = Array.ConvertAll(All, d => d.Whole.localPosition);
        Leave();
    }

    public override void Leave()
    {
        for (int i = 0; i < All.Length; i++) (since[i], seen[i]) = (-1f, stood[i] + All[i].Whole.localRotation * Vector3.forward * 6f + Vector3.up * 1.6f);
        gameObject.SetActive(false);
    }

    public override void Show(WoodsMoment now)
    {
        bool isThere = now.IsFrom(WoodsStage.Rim) && now.Stage <= WoodsStage.Chase;
        if (gameObject.activeSelf != isThere) gameObject.SetActive(isThere);
        if (!isThere) return;
        calm = now.Calm;
        for (int i = 0; i < All.Length; i++) Live(i, now);
    }

    void Live(int i, WoodsMoment now)
    {
        Demon one = All[i];
        Vector3 at = one.Whole.localPosition + Vector3.up * 2.6f, you = Nearest(at, now);
        if ((late[i] -= now.Delta) < 0f) (seen[i], late[i]) = (you, 0.3f + 0.5f * Mathf.PerlinNoise(Time.time * 0.7f, i * 3.1f));
        bool isStill = now.Stage == WoodsStage.Hush;
        if (since[i] < 0f && !isStill && (new Vector2(now.Eye.x - at.x, now.Eye.z - at.z)).magnitude < Roars)
        {
            since[i] = 0f;
            Roared?.Invoke(at);
            // He knows who you are.
            if (Crew.Now.IsIn && Woods.Now.IsMine) NightWords.Now.Read(new Line { Who = Speaker.Guest, IsRead = true, Text = $"{NetPlayer.NameOf(Crew.Now.Me)}. {Says[i % Says.Length]}" }, "HELL", "#ff7a3a");
        }
        if (since[i] >= 0f) since[i] += now.Delta;
        float roar = since[i] < 0f || since[i] > RoarLasts ? 0f : Mathf.SmoothStep(0f, 1f, since[i] / 0.16f) * Mathf.SmoothStep(0f, 1f, (RoarLasts - since[i]) / 0.7f);
        Vector3 to = one.Head.parent.InverseTransformPoint(transform.parent.TransformPoint(seen[i])) - one.Head.localPosition;
        Quaternion wanted = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), Turns) * Quaternion.Euler(12f - 26f * roar, 0f, 9f * Mathf.Sin(i * 2.3f));
        if (roar > 0f) wanted *= Quaternion.Euler(6f * calm * Mathf.Sin(since[i] * 47f), 9f * calm * Mathf.Sin(since[i] * 39f), 0f);
        if (!isStill) one.Head.localRotation = Quaternion.Slerp(one.Head.localRotation, wanted, 1f - Mathf.Exp(-(roar > 0f ? 25f : 5f) * now.Delta));
        one.Jaw.localRotation = Quaternion.Euler(3f + 52f * roar, 0f, 0f);
        one.Whole.localPosition = stood[i] + one.Whole.localRotation * Vector3.forward * (StepsBack * roar);
    }

    static Vector3 Nearest(Vector3 at, WoodsMoment now)
    {
        Vector3 best = now.Eye;
        float least = (now.Eye - at).magnitude * 0.8f;
        foreach (int body in Crew.Now.Playing)
        {
            if (!Woods.Holds(body)) continue;
            Vector3 there = WoodsPlaceGuests.At(body);
            if ((there - at).magnitude >= least) continue;
            (best, least) = (there, (there - at).magnitude);
        }
        return least > Sees ? now.Eye : best;
    }
}
