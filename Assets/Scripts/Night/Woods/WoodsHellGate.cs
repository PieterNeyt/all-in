using UnityEngine;

// A head as large as a house, grown out of people, that bites the edge of the world. It wakes when somebody comes, and it is the only way out: in the chase its mouth stands open, and its tongue is the bridge.
public class WoodsHellGate : WoodsPart
{
    // Metres that its upper half hangs down when it is shut, and how near it wakes.
    const float Shut = 2.9f, Wakes = 15f;
    // It opens when he begins to move, and bites as soon as he is in it.
    const float Opens = 2.2f, OpenTakes = 2.4f, EyeTurns = 26f;

    public Transform Upper;
    public Transform[] Eyes, Lids;
    public Light Throat;

    Vector3 upperAt;
    float open, awake, late;
    Vector3 seen;

    void Awake() => upperAt = Upper.localPosition;

    public override void Leave() => (open, awake) = (0f, 0f);

    public override void Show(WoodsMoment now)
    {
        if (gameObject.activeSelf != now.SeesHell) gameObject.SetActive(now.SeesHell);
        bool isChase = now.Stage == WoodsStage.Chase, isNear = now.IsFrom(WoodsStage.Rim) && (now.Eye - WoodsMap.Gate).magnitude < Wakes;
        awake = Mathf.MoveTowards(awake, isNear || isChase ? 1f : 0f, now.Delta / (awake > 0f ? 0.7f : 0.35f));
        WoodsChase.ManAt(now.Since, out float held);
        bool bites = isChase && held > 0f && WoodsChase.ManAt(now.Since) is > 40f and < 60f;
        float wanted = !isChase ? 0.06f * awake * (1f + Mathf.Sin(now.Since * 1.4f)) : bites ? 0.12f + 0.16f * Mathf.Abs(Mathf.Sin(now.Since * 9f)) * now.Calm : Mathf.SmoothStep(0f, 1f, (now.Since - Opens) / OpenTakes);
        open = Mathf.MoveTowards(open, wanted, now.Delta * (bites ? 6f : 1.3f));
        Upper.localPosition = upperAt + Vector3.down * (Shut * (1f - open));
        Upper.localRotation = Quaternion.Euler(-9f * open + 0.7f * Mathf.Sin(Time.time * 1.1f), 0f, 0f);
        Throat.intensity = 60f * open * (0.85f + 0.15f * Mathf.Sin(Time.time * 7f));

        // Both eyes go to whoever sits here, a little late and with a jerk.
        if ((late -= now.Delta) < 0f) (seen, late) = (now.Eye, 0.3f + 0.5f * Mathf.PerlinNoise1D(Time.time));
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 to = Eyes[i].parent.InverseTransformPoint(transform.parent.TransformPoint(seen)) - Eyes[i].localPosition;
            Eyes[i].localRotation = Quaternion.Slerp(Eyes[i].localRotation, Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), EyeTurns), 1f - Mathf.Exp(-14f * now.Delta));
            Lids[i].localRotation = Quaternion.Euler(-78f * Mathf.SmoothStep(0f, 1f, awake), 0f, 0f);
        }
    }
}
