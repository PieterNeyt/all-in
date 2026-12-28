using System;
using System.Collections.Generic;
using UnityEngine;

// What hangs on the belt of the lord: the heads of those he killed for good, each on a lock of its own hair. Without blood a shoe of them. Whose they are and in which order is in LordHunt.
// Lord moves them after his own body, at his own pace.
public class LordHeads : MonoBehaviour
{
    const int Joints = 4, Loose = 3;
    const float Lock = 0.09f, Strand = 0.075f, Falls = 16f, Wide = 0.115f, Thigh = 0.145f, Arm = 0.05f, Belly = 0.235f;
    // Around his hips, in degrees from the front to his right, how low each hangs, and where the belt is, seen from his hips.
    static readonly float[] Around = { 74f, -58f, 24f, -100f }, Lower = { 0f, 0.05f, 0.13f, 0.02f };
    static readonly Vector3 Belt = new Vector3(0.275f, 0.055f, 0.2f);

    [Serializable]
    public class Trophy
    {
        // Origin at the neck, or where a shoe is open; Top is above it, where the lock is tied.
        public Transform Head, Shoe, Tie, Ends;
        public float HeadTop, ShoeTop, HeadLong, ShoeLong;
        [NonSerialized] public Transform[] Ties, Strands;
        [NonSerialized] public Vector3[] Now, Before, Hair, HairBefore;
        [NonSerialized] public float Turn, TurnSpeed, Hung;
        [NonSerialized] public bool IsShown;
    }

    // By body.
    public Trophy[] Trophies;

    void Awake()
    {
        foreach (Trophy one in Trophies)
        {
            one.Ties = new[] { one.Tie, Instantiate(one.Tie, one.Tie.parent) };
            one.Strands = Array.ConvertAll(new Transform[Loose * 2], _ => Instantiate(one.Ends, one.Tie.parent));
            one.Ends.gameObject.SetActive(false);
            (one.Now, one.Before, one.Hair, one.HairBefore) = (new Vector3[Joints], new Vector3[Joints], new Vector3[Loose * 2], new Vector3[Loose * 2]);
            Show(one, false);
        }
    }

    static void Show(Trophy one, bool isShown)
    {
        one.IsShown = isShown;
        bool isHead = Settings.Gore.IsOn;
        one.Head.gameObject.SetActive(isShown && isHead);
        one.Shoe.gameObject.SetActive(isShown && !isHead);
        foreach (Transform part in one.Ties) part.gameObject.SetActive(isShown);
        foreach (Transform part in one.Strands) part.gameObject.SetActive(isShown && isHead);
    }

    // Held: the one that is still in his hand, and where that is.
    public void Move(IReadOnlyList<int> bodies, int held, Vector3 hand, LordBones bones, float floor, float delta)
    {
        for (int body = 0; body < Trophies.Length; body++)
        {
            Trophy one = Trophies[body];
            int place = -1;
            for (int i = 0; i < bodies.Count; i++) if (bodies[i] == body) place = i;
            bool isNew = !one.IsShown;
            if (place >= 0 != one.IsShown || one.IsShown && one.Head.gameObject.activeSelf != Settings.Gore.IsOn) Show(one, place >= 0);
            if (place < 0) continue;
            float angle = Around[place] * Mathf.Deg2Rad;
            Vector3 way = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)), belt = bones.Hips.TransformPoint(Vector3.Scale(way, new Vector3(Belt.x, 0f, Belt.z)) + Vector3.up * Belt.y);
            one.Hung = held == body ? 0f : isNew ? 1f : Mathf.MoveTowards(one.Hung, 1f, delta * 3.5f);
            Hang(one, Vector3.Lerp(hand, belt, Mathf.SmoothStep(0f, 1f, one.Hung)), bones.Hips.rotation * way, Lower[place] * one.Hung, bones, floor, delta, isNew);
        }
        // Not through each other.
        for (int a = 0; a < bodies.Count; a++)
            for (int b = a + 1; b < bodies.Count; b++)
            {
                Trophy one = Trophies[bodies[a]], other = Trophies[bodies[b]];
                Vector3 apart = Middle(one) - Middle(other);
                float into = 2f * Wide - apart.magnitude;
                if (into <= 0f) continue;
                Vector3 push = apart.normalized * (into * 0.5f);
                for (int i = 2; i < Joints; i++) (one.Now[i], other.Now[i]) = (one.Now[i] + push, other.Now[i] - push);
            }
        foreach (int body in bodies) Put(Trophies[body], delta);
    }

    static float Long(Trophy one) => Settings.Gore.IsOn ? one.HeadLong : one.ShoeLong;
    static Vector3 Middle(Trophy one) => (one.Now[2] + one.Now[3]) / 2f;

    void Hang(Trophy one, Vector3 root, Vector3 outwards, float lower, LordBones bones, float floor, float delta, bool isNew)
    {
        float Length(int i) => i == Joints - 1 ? Long(one) : Lock + lower / 2f;
        // He is somewhere else at once in a film.
        if (isNew || (one.Now[0] - root).sqrMagnitude > 1f)
        {
            one.Now[0] = one.Before[0] = root;
            for (int i = 1; i < Joints; i++) one.Now[i] = one.Before[i] = one.Now[i - 1] + Vector3.down * Length(i);
            for (int i = 0; i < one.Hair.Length; i++) one.Hair[i] = one.HairBefore[i] = one.Now[2] + Vector3.down * 0.1f;
        }
        one.Now[0] = root;
        for (float left = delta; left > 0f; left -= 0.01f)
        {
            float step = Mathf.Min(left, 0.01f);
            for (int i = 1; i < Joints; i++)
            {
                Vector3 speed = Vector3.ClampMagnitude(one.Now[i] - one.Before[i], 0.12f);
                one.Before[i] = one.Now[i];
                one.Now[i] += speed * Mathf.Exp(-2.4f * step) + Vector3.down * (Falls * step * step);
            }
            for (int round = 0; round < 6; round++)
            {
                for (int i = Joints - 1; i > 0; i--) one.Now[i] = Out(one.Now[i], i, bones, floor);
                for (int i = 1; i < Joints; i++)
                {
                    Vector3 way = one.Now[i] - one.Now[i - 1], off = way.normalized * Length(i) - way;
                    one.Now[i] += i == 1 ? off : off * 0.5f;
                    if (i > 1) one.Now[i - 1] -= off * 0.5f;
                }
            }
        }
        // The face looks away from him, and turns a little further than it has to.
        Vector3 up = (one.Now[2] - one.Now[3]).normalized, looks = Vector3.ProjectOnPlane(outwards, up);
        float wanted = Mathf.Atan2(looks.x, looks.z) * Mathf.Rad2Deg;
        if (isNew) (one.Turn, one.TurnSpeed) = (wanted, 0f);
        one.TurnSpeed += (Mathf.DeltaAngle(one.Turn, wanted) * 26f - one.TurnSpeed * 2.6f) * delta;
        one.Turn += one.TurnSpeed * delta;
    }

    // Out of his legs, his hips and the floor. The last joint is the chin: what counts is as wide as the head.
    static Vector3 Out(Vector3 at, int joint, LordBones bones, float floor)
    {
        float own = joint < 2 ? 0.015f : joint == 2 ? Wide * 0.8f : Wide;
        for (int i = 0; i < 2; i++)
        {
            at = Off(at, bones.Legs[i].Upper.position, bones.Legs[i].Lower.position, Thigh + own);
            if (joint > 1) at = Off(at, bones.Arms[i].Lower.position, bones.Arms[i].End.position, Arm + own);
        }
        if (joint > 1) at = Off(at, bones.Hips.position - bones.Hips.up * 0.06f, bones.Hips.position + bones.Hips.up * 0.16f, Belly + own - 0.05f);
        at.y = Mathf.Max(at.y, floor + own);
        return at;
    }

    static Vector3 Off(Vector3 at, Vector3 a, Vector3 b, float wide)
    {
        Vector3 bone = b - a, near = a + bone * Mathf.Clamp01(Vector3.Dot(at - a, bone) / bone.sqrMagnitude), way = at - near;
        return way.sqrMagnitude >= wide * wide ? at : near + way.normalized * wide;
    }

    void Put(Trophy one, float delta)
    {
        bool isHead = Settings.Gore.IsOn;
        Transform thing = isHead ? one.Head : one.Shoe;
        Vector3 up = (one.Now[2] - one.Now[3]).normalized;
        Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(Quaternion.Euler(0f, one.Turn, 0f) * Vector3.forward, up), up);
        thing.SetPositionAndRotation(one.Now[2] - up * (isHead ? one.HeadTop : one.ShoeTop), turn);
        for (int i = 0; i < 2; i++) Between(one.Ties[i], one.Now[i], one.Now[i + 1] - (i == 1 ? up * 0.02f : Vector3.zero), turn);
        if (!isHead) return;
        for (int i = 0; i < Loose; i++)
        {
            // From the crown, over the side and the back.
            float angle = (i - 1) * 105f + 180f;
            Vector3 from = thing.TransformPoint(Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, one.HeadTop - 0.05f, 0.075f)), away = turn * Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            for (int k = 0; k < 2; k++)
            {
                int n = i * 2 + k;
                Vector3 speed = Vector3.ClampMagnitude(one.Hair[n] - one.HairBefore[n], 0.1f), before = k == 0 ? from : one.Hair[n - 1];
                one.HairBefore[n] = one.Hair[n];
                Vector3 at = one.Hair[n] + speed * Mathf.Exp(-3f * delta) + Vector3.down * (Falls * delta * delta) + away * (0.6f * delta * delta);
                Vector3 middle = one.Now[2] - up * 0.13f, off = at - middle;
                if (off.sqrMagnitude < 0.0144f) at = middle + off.normalized * 0.12f;
                one.Hair[n] = before + (at - before).normalized * Strand;
                Between(one.Strands[n], before, one.Hair[n], turn);
            }
        }
    }

    // One long along -y.
    static void Between(Transform part, Vector3 from, Vector3 to, Quaternion turn)
    {
        Vector3 way = to - from;
        part.SetPositionAndRotation(from, Quaternion.LookRotation(Vector3.ProjectOnPlane(turn * new Vector3(0.1f, 0.2f, 1f), way), -way));
        part.localScale = new Vector3(1f, way.magnitude, 1f);
    }
}
