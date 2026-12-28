using System.Collections.Generic;
using UnityEngine;

// How thick the four bodies are, so that nothing they carry goes through them. Measured from the models of People: whoever changes those measures again with Drafts/Round11/clip/Check.
public static class Girth
{
    class Shape
    {
        // From below the hips upwards, every 6 cm: half as wide, and how far ahead.
        public float[] Wide, Ahead;
        // Of the legs at the hip and at the knee; and of the head, that far above the neck.
        public float Thigh, Knee, Head, HeadHigh;
        // How thick from the middle to the back.
        public float Back;
    }

    const float Lowest = -0.12f, Slice = 0.06f, Room = 0.012f, Shin = 0.055f, Foot = 0.09f;
    const float Apart = 0.1f;

    static readonly Dictionary<Speaker, Shape> shapes = new Dictionary<Speaker, Shape>
    {
        [Speaker.Driver] = new Shape
        {
            Wide = new[] { 0.18f, 0.25f, 0.252f, 0.246f, 0.246f, 0.24f, 0.258f, 0.292f, 0.294f, 0.246f, 0.06f }, Ahead = new[] { 0.14f, 0.23f, 0.29f, 0.305f, 0.308f, 0.306f, 0.29f, 0.24f, 0.15f, 0.1f, 0.06f },
            Thigh = 0.14f, Knee = 0.09f, Head = 0.17f, HeadHigh = 0.17f, Back = 0.21f,
        },
        [Speaker.Nerd] = new Shape
        {
            Wide = new[] { 0.128f, 0.136f, 0.134f, 0.12f, 0.121f, 0.115f, 0.12f, 0.13f, 0.155f, 0.163f, 0.152f, 0.062f }, Ahead = new[] { 0.1f, 0.107f, 0.11f, 0.118f, 0.122f, 0.11f, 0.095f, 0.09f, 0.085f, 0.08f, 0.072f, 0.06f },
            Thigh = 0.09f, Knee = 0.055f, Head = 0.2f, HeadHigh = 0.2f, Back = 0.1f,
        },
        [Speaker.Tourist] = new Shape
        {
            Wide = new[] { 0.127f, 0.139f, 0.136f, 0.13f, 0.13f, 0.14f, 0.174f, 0.179f, 0.15f, 0.14f }, Ahead = new[] { 0.085f, 0.11f, 0.14f, 0.223f, 0.223f, 0.19f, 0.12f, 0.12f, 0.136f, 0.123f },
            Thigh = 0.12f, Knee = 0.055f, Head = 0.175f, HeadHigh = 0.16f, Back = 0.125f,
        },
        [Speaker.Bro] = new Shape
        {
            Wide = new[] { 0.138f, 0.15f, 0.149f, 0.14f, 0.16f, 0.21f, 0.255f, 0.28f, 0.302f, 0.308f, 0.295f, 0.155f }, Ahead = new[] { 0.09f, 0.106f, 0.106f, 0.103f, 0.11f, 0.13f, 0.155f, 0.162f, 0.16f, 0.12f, 0.065f, 0.03f },
            Thigh = 0.12f, Knee = 0.05f, Head = 0.13f, HeadHigh = 0.16f, Back = 0.15f,
        },
    };

    // How far, and which way, something of this size has to go to be out of whoever holds it. It is asked at points all over it, and the one that is in the deepest counts.
    public static Vector3 Out(Walker body, Transform thing, Bounds size)
    {
        Shape shape = shapes[body.Who];
        Vector3 most = Vector3.zero, extents = size.extents;
        int wide = Count(extents.x), high = Count(extents.y), deep = Count(extents.z);
        for (int x = 0; x <= wide; x++)
            for (int y = 0; y <= high; y++)
                for (int z = 0; z <= deep; z++)
                {
                    Vector3 at = thing.TransformPoint(size.center + Vector3.Scale(extents, new Vector3(2f * x / wide - 1f, 2f * y / high - 1f, 2f * z / deep - 1f)));
                    Deepest(Torso(body, shape, at));
                    Deepest(Ball(body.Head.position + body.Head.up * shape.HeadHigh, shape.Head + Room, at));
                    foreach (Walker.Limb leg in body.Legs)
                    {
                        Deepest(Bone(leg.Upper.position, leg.Lower.position, shape.Thigh, shape.Knee, at));
                        Deepest(Bone(leg.Lower.position, leg.End.position, shape.Knee, Shin, at));
                    }
                }
        return most;

        static int Count(float half) => Mathf.Clamp(Mathf.CeilToInt(half * 2f / Apart), 2, 13);

        void Deepest(Vector3 way)
        {
            if (way.sqrMagnitude > most.sqrMagnitude) most = way;
        }
    }

    // Always ahead: an arm that carries is before the body.
    static Vector3 Torso(Walker body, Shape shape, Vector3 at)
    {
        Vector3 own = body.Body.InverseTransformPoint(at);
        float row = (own.y - Lowest) / Slice;
        if (row < 0f || row > shape.Wide.Length - 1) return Vector3.zero;
        int i = Mathf.Min((int)row, shape.Wide.Length - 2);
        float wide = Mathf.Lerp(shape.Wide[i], shape.Wide[i + 1], row - i) + Room, ahead = Mathf.Lerp(shape.Ahead[i], shape.Ahead[i + 1], row - i) + Room, aside = own.x / wide;
        if (aside * aside >= 1f) return Vector3.zero;
        float deep = ahead * Mathf.Sqrt(1f - aside * aside) - own.z;
        return deep > 0f && own.z > -ahead ? body.Body.forward * deep : Vector3.zero;
    }

    static Vector3 Bone(Vector3 from, Vector3 to, float thick, float thin, Vector3 at)
    {
        float along = Mathf.Clamp01(Vector3.Dot(at - from, to - from) / (to - from).sqrMagnitude);
        return Ball(Vector3.Lerp(from, to, along), Mathf.Lerp(thick, thin, along) + Room, at);
    }

    static Vector3 Ball(Vector3 middle, float radius, Vector3 at)
    {
        Vector3 away = at - middle;
        float far = away.magnitude;
        return far < radius && far > 0.001f ? away * (radius / far - 1f) : Vector3.zero;
    }

    public static float Back(Walker body) => shapes[body.Who].Back;
    // Where his front comes out furthest.
    public static float Belly(Walker body) => Mathf.Max(shapes[body.Who].Ahead);
    // Of his head: how thick from its middle, and how high that is above the neck.
    public static (float thick, float high) Head(Walker body) => (shapes[body.Who].Head, shapes[body.Who].HeadHigh);

    // How far the front of him is before his middle, this high above the hips and this far aside.
    public static float Front(Walker body, float high, float aside)
    {
        Shape shape = shapes[body.Who];
        float row = Mathf.Clamp((high - Lowest) / Slice, 0f, shape.Wide.Length - 1.001f);
        int i = (int)row;
        float part = aside / Mathf.Lerp(shape.Wide[i], shape.Wide[i + 1], row - i);
        return Mathf.Lerp(shape.Ahead[i], shape.Ahead[i + 1], row - i) * Mathf.Sqrt(Mathf.Max(0f, 1f - part * part));
    }

    // Half as wide, this high above the hips.
    public static float Side(Walker body, float high)
    {
        Shape shape = shapes[body.Who];
        float row = Mathf.Clamp((high - Lowest) / Slice, 0f, shape.Wide.Length - 1.001f);
        return Mathf.Lerp(shape.Wide[(int)row], shape.Wide[(int)row + 1], row - (int)row);
    }

    // How far one point has to go to be out of his body and his legs.
    public static Vector3 Out(Walker body, Vector3 at)
    {
        Shape shape = shapes[body.Who];
        Vector3 most = Torso(body, shape, at);
        foreach (Walker.Limb leg in body.Legs)
        {
            Vector3 thigh = Bone(leg.Upper.position, leg.Lower.position, shape.Thigh, shape.Knee, at), shin = Bone(leg.Lower.position, leg.End.position, shape.Knee, Shin, at);
            if (thigh.sqrMagnitude > most.sqrMagnitude) most = thigh;
            if (shin.sqrMagnitude > most.sqrMagnitude) most = shin;
        }
        return most;
    }

    // At the hips, from the middle.
    public static float Hips(Walker body) => shapes[body.Who].Wide[2];

    // How far the leg on the left comes out, from the middle of the body.
    public static float LeftLeg(Walker body)
    {
        Shape shape = shapes[body.Who];
        Walker.Limb leg = body.Legs[0];
        float Out(Transform joint, float thick) => -Vector3.Dot(joint.position - body.transform.position, body.transform.right) + thick;
        return Mathf.Max(Out(leg.Upper, shape.Thigh), Out(leg.Lower, shape.Knee), Out(leg.End, Foot));
    }
}
