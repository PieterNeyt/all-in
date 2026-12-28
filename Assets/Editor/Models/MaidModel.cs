using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// The cleaning lady: tall and bent, in a housecoat that nobody ever washed. Built standing straight with her arms down, in the places of her whole body; MaidRig bends her. Her clothes are in MaidClothes.
public static class MaidModel
{
    public const string Name = "Maid body";
    const float Thigh = MaidRig.Thigh, Shin = MaidRig.Shin, Upper = MaidRig.Upper, Lower = MaidRig.Lower, Palm = 0.085f, Finger = 0.058f;

    static readonly Paint Skin = Paint.Of("#857a68", 0.42f).With(Pattern.Leather, "#5d4f44", 17f), Old = Paint.Of("#6f6353", 0.35f).With(Pattern.Leather, "#4a3b33", 15f), Raw = Paint.Of("#6d2b25", 0.85f), Black = Paint.Of("#040202", 0f), Meat = Paint.Of("#2a0d0c", 0.8f),
        Hair = Paint.Of("#6d695f", 0.35f), Twine = Paint.Of("#8a7a58", 0.05f).With(Pattern.Cloth, "#3f3420", 3f), Tooth = Paint.Of("#8a7647", 0.55f), Rubber = Paint.Of("#8b7428", 0.5f), Torn = Paint.Of("#5a4a1c", 0.4f), Nail = Paint.Of("#3a3020", 0.5f),
        Stocking = Paint.Of("#5d4a3b", 0.12f).With(Pattern.Weave, "#33271f", 2f), Felt = Paint.Of("#5b4348", 0.04f).With(Pattern.Cloth, "#2b1e20", 2f), Sole = Paint.Of("#1d1816", 0.2f),
        White = Paint.Of("#b3ab93", 0.9f), Milk = Paint.Of("#8d948a", 0.9f), Pupil = Paint.Of("#0a0908", 0.95f), Dark = Paint.Of("#15100d", 0.95f), Glint = Paint.Of("#c9b98c", 0.9f, 0f, 0.5f);

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    internal static float Step(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

    static readonly Vector3 Hips = V(0f, MaidRig.HipHigh, 0f), Waist = V(0f, 1.12f, 0f), Chest = V(0f, 1.32f, -0.01f), Neck = V(0f, 1.6f, 0.02f), Head = V(0f, 1.72f, 0.05f), Jaw = Head + V(0f, 0.065f, 0.005f);
    static Vector3 Hip(float side) => V(side * 0.085f, 0.98f, 0f);
    internal static Vector3 Shoulder(float side) => V(side * 0.165f, 1.55f, -0.005f);

    public static GameObject Build()
    {
        var model = new Model(Name);
        var bones = new Dictionary<string, Transform>();
        var rest = new Dictionary<string, Vector3>();
        void Bone(string name, string parent, Vector3 at)
        {
            bones[name] = parent == null ? model.Joint(name, null, at) : model.Joint(name, bones[parent], at - rest[parent]);
            rest[name] = at;
        }
        Bone("Hips", null, Hips);
        Bone("Waist", "Hips", Waist);
        Bone("Chest", "Waist", Chest);
        Bone("Neck", "Chest", Neck);
        Bone("Head", "Neck", Head);
        Bone("Jaw", "Head", Jaw);
        Bone("Skirt", "Hips", V(0f, 1.05f, 0f));
        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            Vector3 shoulder = Shoulder(side), hip = Hip(side), wrist = shoulder + Vector3.down * (Upper + Lower);
            Bone("Upper arm" + which, "Chest", shoulder);
            Bone("Lower arm" + which, "Upper arm" + which, shoulder + Vector3.down * Upper);
            Bone("Hand" + which, "Lower arm" + which, wrist);
            Bone("Fingers" + which, "Hand" + which, wrist + Vector3.down * Palm);
            Bone("Fingertips" + which, "Fingers" + which, wrist + Vector3.down * (Palm + Finger));
            Bone("Thumb" + which, "Hand" + which, wrist + V(0f, -0.022f, 0.026f));
            Bone("Upper leg" + which, "Hips", hip);
            Bone("Lower leg" + which, "Upper leg" + which, hip + Vector3.down * Thigh);
            Bone("Foot" + which, "Lower leg" + which, hip + Vector3.down * (Thigh + Shin));
        }

        var skins = new List<(Transform part, string[] bones, Func<Vector3, float[]> weigh)>();
        void Living(string name, Sculpt s, Func<Vector3, float[]> weigh, params string[] on) => skins.Add((model.Part(name, null, Vector3.zero, s), on, weigh));
        string[] clothed = { "Hips", "Waist", "Chest", "Skirt", "Upper leg L", "Upper leg R", "Lower leg L", "Lower leg R" }, faced = { "Chest", "Neck", "Head", "Jaw" };
        Living("Coat", MaidClothes.Coat(), Clothed, clothed);
        Living("Skirt cloth", MaidClothes.Skirt(), Clothed, clothed);
        Living("Apron", MaidClothes.Apron(), Clothed, clothed);
        Living("Face", Face(), Faced, faced);
        Living("Scarf", MaidClothes.Scarf(Head), Wrapped, faced);
        Living("Stitches", Stitches(), p => { float up = Step(MouthY - 0.004f, MouthY + 0.004f, p.y - Head.y - Tilted(p.x)); return new[] { up, 1f - up }; }, "Head", "Jaw");
        foreach (float side in Sides)
        {
            float own = side;
            string which = side < 0f ? " L" : " R";
            Living("Arm" + which, Arm(side), Armed, "Upper arm" + which, "Lower arm" + which, "Hand" + which, "Fingers" + which, "Fingertips" + which);
            Living("Leg" + which, Leg(side), p => { float low = Step(Hip(own).y - Thigh + 0.05f, Hip(own).y - Thigh - 0.05f, p.y); return new[] { 1f - low, low }; }, "Upper leg" + which, "Lower leg" + which);
            model.Part("Thumb rubber", bones["Thumb" + which], Vector3.zero, Thumb(side));
            model.Part("Slipper", bones["Foot" + which], Vector3.zero, Slipper(side));
        }
        model.Part("Teeth above", bones["Head"], Vector3.zero, Teeth(true));
        model.Part("Teeth below", bones["Jaw"], Vector3.zero, Teeth(false));
        model.Part("Eye L", bones["Head"], EyeL, PersonHead.Eye(0.0235f, White, Milk, Pupil, 27f, 5f, 0.75f));
        model.Part("Eye R", bones["Head"], EyeR, PersonHead.Eye(0.0135f, Dark, Dark, Glint, 30f, 9f, 0.2f));

        GameObject root = model.Root;
        foreach ((Transform part, string[] on, Func<Vector3, float[]> weigh) in skins) Skinned(root.transform, part, Array.ConvertAll(on, name => bones[name]), weigh);
        return model.Save();
    }

    // Every point goes with at most four bones; nothing is turned yet, so a bone is only a place.
    internal static void Skinned(Transform root, Transform part, Transform[] bones, Func<Vector3, float[]> weigh)
    {
        Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
        mesh.boneWeights = Array.ConvertAll(mesh.vertices, p =>
        {
            float[] all = weigh(p);
            int[] best = Enumerable.Range(0, all.Length).OrderByDescending(i => all[i]).Take(4).ToArray();
            float sum = best.Sum(i => all[i]);
            float Of(int k) => k < best.Length ? all[best[k]] / sum : 0f;
            int At(int k) => k < best.Length ? best[k] : 0;
            return new BoneWeight { boneIndex0 = At(0), boneIndex1 = At(1), boneIndex2 = At(2), boneIndex3 = At(3), weight0 = Of(0), weight1 = Of(1), weight2 = Of(2), weight3 = Of(3) };
        });
        mesh.bindposes = Array.ConvertAll(bones, b => Matrix4x4.Translate(-root.InverseTransformPoint(b.position)));
        EditorUtility.SetDirty(mesh);
        AssetDatabase.SaveAssetIfDirty(mesh);
        UnityEngine.Object.DestroyImmediate(part.GetComponent<MeshRenderer>());
        UnityEngine.Object.DestroyImmediate(part.GetComponent<MeshFilter>());
        var look = part.gameObject.AddComponent<SkinnedMeshRenderer>();
        (look.sharedMesh, look.sharedMaterial, look.bones, look.rootBone) = (mesh, Model.Clay(), bones, root);
        (look.localBounds, look.shadowCastingMode, look.updateWhenOffscreen, look.quality) = (new Bounds(V(0f, 1f, 0f), V(2.6f, 2.8f, 2.6f)), ShadowCastingMode.On, false, SkinQuality.Bone4);
    }

    // ---- Which bones a point goes with

    // Hips, waist, chest, skirt, then the legs. The cloth goes with the knee that pushes it.
    static float[] Clothed(Vector3 p)
    {
        float chest = Step(1.24f, 1.4f, p.y), waist = Step(1.03f, 1.16f, p.y) * (1f - chest), low = Step(1.04f, 0.72f, p.y), right = Step(-0.09f, 0.09f, p.x), shin = 0.55f * Step(0.56f, 0.4f, p.y), own = 1f - chest - waist, legs = 0.72f * own * low;
        return new[] { own * (1f - low), waist, chest, own * low * 0.28f, legs * (1f - right) * (1f - shin), legs * right * (1f - shin), legs * (1f - right) * shin, legs * right * shin };
    }

    static float[] Armed(Vector3 p)
    {
        const float wrist = Upper + Lower;
        float y = Shoulder(1f).y - p.y, lower = Step(Upper - 0.035f, Upper + 0.035f, y), hand = Step(wrist - 0.02f, wrist + 0.02f, y), fingers = Step(wrist + Palm - 0.008f, wrist + Palm + 0.008f, y), tips = Step(wrist + Palm + Finger - 0.007f, wrist + Palm + Finger + 0.007f, y);
        return new[] { 1f - lower, lower - hand, hand - fingers, fingers - tips, tips };
    }

    static float[] Wrapped(Vector3 p)
    {
        Vector3 q = p - Head;
        float jaw = Step(0.07f, -0.03f, q.y) * Step(-0.05f, 0.03f, q.z);
        return new[] { 0f, 0f, 1f - jaw, jaw };
    }

    const float MouthY = 0.022f, MouthHalf = 0.042f;
    static float Tilted(float x) => x * 0.13f;

    // Above the lips the head, below them the jaw: hard where the mouth is, and over the whole cheek beside it, so that the skin is pulled long.
    static float[] Faced(Vector3 p)
    {
        Vector3 q = p - Head;
        float neck = Step(-0.17f, -0.06f, q.y), chest = 1f - Step(-0.2f, -0.12f, q.y), soft = Mathf.Lerp(0.0015f, 0.05f, Mathf.Max(Step(MouthHalf - 0.004f, MouthHalf + 0.03f, Mathf.Abs(q.x)), Step(0.05f, 0f, q.z)));
        float jaw = Step(MouthY + soft, MouthY - soft, q.y - Tilted(q.x)) * Step(-0.035f, 0.03f, q.z) * Step(-0.12f, -0.045f, q.y);
        return new[] { chest, (1f - neck) * (1f - chest), neck * (1f - jaw) * (1f - chest), jaw * neck * (1f - chest) };
    }

    // ---- Her face, seen from the joint below the skull

    static readonly Vector3 EyeL = V(-0.034f, 0.119f, 0.074f), EyeR = V(0.033f, 0.112f, 0.07f);

    static Volume Skull()
    {
        var v = new Volume().Ball(V(0f, 0.175f, -0.012f), V(0.077f, 0.1f, 0.098f)).Ball(V(0f, 0.075f, 0.03f), V(0.053f, 0.095f, 0.066f), 0.04f).Ball(V(0.004f, -0.032f, 0.066f), V(0.022f, 0.026f, 0.024f), 0.035f)
            // The neck of somebody who has looked at floors all her life.
            .Limb(V(0f, -0.2f, -0.055f), V(0f, 0.05f, -0.02f), 0.038f, 0.041f, 0.03f).Limb(V(0f, -0.035f, 0.045f), V(0.003f, -0.15f, 0.002f), 0.013f, 0.007f, 0.018f)
            .Limb(V(-0.045f, 0.142f, 0.072f), V(0.045f, 0.137f, 0.074f), 0.013f, 0.012f, 0.02f);
        foreach (float side in Sides)
        {
            v.Limb(V(side * 0.036f, 0.082f, 0.082f), V(side * 0.068f, 0.098f, 0.03f), 0.012f, 0.012f, 0.014f).CarveBall(V(side * 0.066f, 0.033f, 0.066f), V(0.021f, 0.038f, 0.032f), 0.022f).CarveBall(V(side * 0.088f, 0.17f, 0.045f), V(0.018f, 0.04f, 0.036f), 0.02f)
                // What her cheeks became.
                .Ball(V(side * (0.043f + 0.002f * side), -0.012f + 0.006f * side, 0.05f), V(0.012f, 0.032f, 0.018f), 0.018f)
                .Limb(V(side * 0.018f, -0.05f, 0.035f), V(side * 0.03f, -0.2f, -0.03f), 0.0085f, 0.0075f, 0.01f);
        }
        v.CarveBall(EyeL + V(0f, 0f, 0.012f), V(0.0275f, 0.0275f, 0.024f), 0.008f).CarveBall(EyeR + V(0f, -0.001f, 0.022f), V(0.022f, 0.0165f, 0.034f), 0.011f, Quaternion.Euler(0f, 0f, -16f));
        // The nose is scrubbed away.
        v.Limb(V(0.001f, 0.135f, 0.078f), V(0.003f, 0.082f, 0.097f), 0.0075f, 0.0105f, 0.012f).CarveBall(V(0.003f, 0.079f, 0.11f), V(0.013f, 0.012f, 0.009f), 0.004f).CarveLimb(V(-0.004f, 0.074f, 0.11f), V(-0.0035f, 0.092f, 0.088f), 0.0036f, 0.005f, 0.003f).CarveLimb(V(0.0105f, 0.075f, 0.11f), V(0.0095f, 0.09f, 0.088f), 0.0042f, 0.0045f, 0.003f);
        // The mouth was pulled shut like a sack.
        const int steps = 8;
        for (int i = 0; i < steps; i++)
        {
            float x = Mathf.Lerp(-MouthHalf, MouthHalf, (i + 0.5f) / steps);
            v.CarveBall(V(x, MouthY + Tilted(x), 0.075f), V(0.0075f, 0.0036f, 0.052f), 0.002f);
        }
        v.CarveBall(V(0f, MouthY - 0.002f, 0.045f), V(0.03f, 0.012f, 0.034f), 0.004f);
        for (int i = 0; i < 9; i++)
        {
            float x = Mathf.Lerp(-0.038f, 0.038f, i / 8f), y = MouthY + Tilted(x);
            v.Crease(0.0042f, 0.0032f, V(x, y + 0.004f, 0.1f), V(x * 1.12f, y + 0.026f + 0.004f * (i % 3), 0.1f)).Crease(0.0042f, 0.0032f, V(x, y - 0.004f, 0.095f), V(x * 0.95f, y - 0.024f - 0.004f * (i % 2), 0.092f));
        }
        foreach (float side in Sides)
        {
            v.Crease(0.0055f, 0.0045f, V(side * 0.016f, 0.088f, 0.1f), V(side * 0.038f, 0.055f, 0.092f), V(side * 0.05f, 0.012f, 0.075f), V(side * 0.044f, -0.03f, 0.07f));
            v.Crease(0.0045f, 0.0036f, V(side * 0.012f, 0.096f, 0.095f), V(side * 0.036f, 0.077f, 0.095f), V(side * 0.062f, 0.09f, 0.07f)).Crease(0.0045f, 0.003f, V(side * 0.02f, 0.087f, 0.1f), V(side * 0.042f, 0.066f, 0.09f), V(side * 0.062f, 0.074f, 0.07f));
            v.Crease(0.005f, 0.004f, V(side * 0.006f, 0.165f, 0.09f), V(side * 0.004f, 0.14f, 0.095f)).Crease(0.005f, 0.004f, V(side * 0.06f, 0.02f, 0.05f), V(side * 0.052f, -0.05f, 0.04f));
        }
        for (int i = 0; i < 3; i++) v.Crease(0.0048f, 0.0034f, V(-0.05f, 0.17f + i * 0.017f, 0.08f), V(-0.01f, 0.163f + i * 0.018f, 0.095f), V(0.05f, 0.172f + i * 0.016f, 0.08f));
        for (int i = 0; i < 5; i++) v.Crease(0.006f, 0.0035f, V(-0.045f, -0.075f - i * 0.022f, 0f), V(0f, -0.085f - i * 0.022f, 0.03f), V(0.045f, -0.07f - i * 0.022f, 0f));
        return v;
    }

    static Sculpt Face()
    {
        var s = new Sculpt();
        Volume v = Skull();
        v.Dress(s, Skin, 0.0062f, 1.15f);
        s.Shade(0, (p, n, c) =>
        {
            // Inside the mouth there is nothing.
            bool isInside = Mathf.Abs(p.y - MouthY - Tilted(p.x)) < 0.0145f && Mathf.Abs(p.x) < MouthHalf + 0.004f && p.z > 0f && v.At(p + n * 0.012f) < 0.01f;
            if (isInside && p.z < 0.088f) return Color.Lerp(Black.Color, Meat.Color, Mathf.InverseLerp(0.05f, 0.088f, p.z) * 0.6f);
            float scrubbed = Mathf.Clamp01(1.5f * (Flesh.Noise(p, 34f) - 0.45f)) * Step(0f, 0.07f, p.z), filth = Mathf.Clamp01(2.2f * (Flesh.Noise(p + Vector3.one, 21f) - 0.45f) + 0.6f * Step(-0.02f, -0.12f, p.y));
            return Color.Lerp(Color.Lerp(c, Raw.Color, 0.6f * scrubbed), MaidClothes.Grime, 0.75f * filth);
        });
        // Rubbed open where the nose was, and around the eye that cannot shut.
        s.Stain(0, "#5a1f1a", 0.75f, V(0.003f, 0.082f, 0.105f), V(0.02f, 0.02f, 0.03f));
        s.Stain(0, "#040202", 1f, V(0.003f, 0.082f, 0.094f), V(0.013f, 0.011f, 0.012f));
        s.Stain(0, "#4d1a16", 0.8f, EyeL + V(0f, -0.006f, 0.014f), V(0.034f, 0.034f, 0.03f));
        s.Stain(0, "#070303", 1f, EyeR + V(0f, 0f, 0.006f), V(0.027f, 0.022f, 0.026f));
        s.Stain(0, "#1a0e0b", 0.75f, V(0f, MouthY, 0.1f), V(0.05f, 0.013f, 0.03f));
        s.Stain(0, "#1d120c", 0.7f, V(0.008f, -0.012f, 0.09f), V(0.018f, 0.035f, 0.03f));
        // The lower lid hangs down, red and wet, and it runs over.
        Vector3[] Lid(float half, float way, float sag) => Enumerable.Range(0, 11).Select(i => { float a = Mathf.Lerp(-half, half, i / 10f); return EyeL + V(Mathf.Sin(a) * 0.0246f, way * Mathf.Cos(a) * (0.0246f + sag * Mathf.Cos(a)), 0.0125f - 0.004f * Mathf.Abs(a)); }).ToArray();
        s.Tube(Raw, Lid(1.75f, -1f, 0.004f), t => 0.0022f + 0.0022f * Mathf.Sin(t * Mathf.PI), 6);
        s.Tube(Skin.Times(0.6f), Lid(1.5f, 1f, 0f), t => 0.002f + 0.002f * Mathf.Sin(t * Mathf.PI), 6);
        s.Tube(Paint.Of("#2a1a12", 0.95f), Enumerable.Range(0, 7).Select(i => v.Touch(EyeL + V(0.004f - 0.0015f * i, -0.03f - 0.011f * i, 0.2f), Vector3.back)).ToArray(), t => Mathf.Lerp(0.0022f, 0.0012f, t), 5);
        // Warts with a hair in them.
        foreach ((float x, float y, float size) in new[] { (0.03f, 0.004f, 0.0052f), (-0.022f, 0.062f, 0.0036f), (-0.012f, -0.03f, 0.0042f) })
        {
            Vector3 at = v.Touch(V(x, y, 0.4f), Vector3.back);
            new Volume().Ball(at, Vector3.one * size).Dress(s, Old, 0.004f);
            for (int i = 0; i < 2; i++) s.Tube(Hair.Times(0.6f), Needle.Bow(at, at + V(0.004f * i, 0.002f, 0.014f), at + V(0.004f + 0.005f * i, -0.014f, 0.017f)), t => Mathf.Lerp(0.0007f, 0.0003f, t), 3);
        }
        // Thin grey hair that came out of the scarf, wet.
        var random = new System.Random(4);
        float Some(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        for (int i = 0; i < 34; i++)
        {
            float side = i % 3 == 0 ? -1f : i % 3 == 1 ? 1f : Some(-1f, 1f), x = side * Some(0.035f, 0.06f), length = i % 3 < 2 ? Some(0.1f, 0.24f) : Some(0.03f, 0.075f);
            Vector3 root = v.Touch(V(x, 0.19f + 0.02f * (1f - Mathf.Abs(x) / 0.06f), 0.5f), Vector3.back), aside = V(x * 0.25f, 0f, 0.012f);
            s.Tube(Hair.Times(Some(0.35f, 1f)), Needle.Bow(root, root + aside + Vector3.down * length * 0.35f, root + aside * Some(0.4f, 1.2f) + V(Some(-0.01f, 0.01f), -length, Some(-0.02f, 0.008f))), t => Mathf.Lerp(0.0014f, 0.0004f, t), 4);
        }
        s.Move(0, Head, Quaternion.identity, 1f);
        return s;
    }

    // Long ones, and most are gone. They wait inside the lips while her mouth is shut.
    static Sculpt Teeth(bool isUpper)
    {
        var s = new Sculpt();
        Vector3 joint = isUpper ? Vector3.zero : Jaw - Head;
        float way = isUpper ? -1f : 1f;
        foreach ((float x, float size, float lean) in isUpper ? new[] { (-0.026f, 0.016f, 0.1f), (-0.014f, 0.026f, -0.1f), (0.004f, 0.013f, 0.2f), (0.013f, 0.029f, 0.05f), (0.027f, 0.018f, -0.2f) } : new[] { (-0.021f, 0.019f, 0.2f), (-0.004f, 0.027f, -0.1f), (0.019f, 0.022f, 0.15f) })
        {
            Vector3 root = V(x, MouthY + Tilted(x) - way * (0.006f + size * 0.85f), 0.082f - Mathf.Abs(x) * 0.45f) - joint, tip = root + V(lean * size, way * size, -0.004f);
            int from = s.Count;
            s.Tube(Tooth.Times(0.6f + 14f * size), new[] { root, Vector3.Lerp(root, tip, 0.5f) + V(0f, 0f, 0.002f), tip }, t => Mathf.Lerp(0.0043f, 0.0021f, t * t), 7);
            s.Stain(from, "#1c1208", 0.8f, root, V(0.01f, 0.012f, 0.012f));
        }
        return s;
    }

    // Whoever did this used what was in the cart.
    static Sculpt Stitches()
    {
        var s = new Sculpt();
        Volume v = Skull();
        Vector3 On(float x, float y) => v.Touch(V(x, MouthY + Tilted(x) + y, 0.4f), Vector3.back) + V(0f, 0f, 0.0012f);
        float[] xs = { -0.039f, -0.029f, -0.019f, -0.008f, 0.003f, 0.014f, 0.024f, 0.035f };
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i], lean = i % 2 == 0 ? 0.005f : -0.005f;
            Vector3 up = On(x + lean, 0.0125f + 0.002f * (i % 3)), down = On(x - lean, -0.012f - 0.002f * ((i + 1) % 3));
            s.Tube(Twine, Enumerable.Range(0, 11).Select(k => Vector3.Lerp(up, down, k / 10f) + V(0f, 0f, 0.002f * Mathf.Sin(k * Mathf.PI / 10f))).ToArray(), _ => 0.0019f, 5);
            foreach (Vector3 hole in new[] { up, down }) new Volume().Ball(hole + V(0f, 0f, -0.0014f), V(0.0036f, 0.0036f, 0.0022f)).Skin(s, Raw.Times(0.5f), 0.0028f);
        }
        // The end hangs down.
        Vector3 end = On(0.031f, -0.013f);
        s.Tube(Twine, new[] { end, end + V(0.004f, -0.01f, 0.006f), end + V(0.002f, -0.045f, 0.004f), end + V(0.007f, -0.075f, 0.002f) }, _ => 0.0017f, 5);
        s.Move(0, Head, Quaternion.identity, 1f);
        return s;
    }

    // ---- Arms and legs

    static readonly float[] Longer = { 0.004f, 0.012f, 0.006f, -0.01f };

    static Vector3 Tip(int finger) => V(0f, -Palm - Finger * 2f - Longer[finger], (0.0285f - finger * 0.019f) * 1.2f);

    static Volume HandShape(float side)
    {
        var v = new Volume().Block(V(0f, -0.046f, 0f), V(0.0165f, 0.044f, 0.037f), 0.015f).Limb(V(0f, 0.02f, 0f), V(0f, -0.02f, 0f), 0.023f, 0.023f, 0.02f);
        for (int i = 0; i < 4; i++)
        {
            float z = 0.0285f - i * 0.019f;
            Vector3 root = V(0f, -Palm + 0.012f, z * 0.9f), knee = V(side * 0.004f, -Palm - Finger, z * 1.12f);
            v.Limb(root, knee, 0.0108f, 0.0092f, 0.006f).Limb(knee, Tip(i), 0.0092f, 0.0078f, 0.004f).Ball(knee, Vector3.one * 0.0112f, 0.004f).Ball(root + V(side * 0.006f, 0f, 0f), Vector3.one * 0.0125f, 0.006f);
        }
        return v;
    }

    static void Claw(Sculpt s, Vector3 tip, float side, float length) => s.Tube(Nail, new[] { tip + Vector3.up * 0.008f, tip + V(-side * 0.002f, -0.01f, 0f), tip + V(-side * 0.008f, -length, 0f) }, t => Mathf.Lerp(0.0062f, 0.0012f, t), 6);

    // Household gloves up to the elbow. They were yellow, and her nails went through them.
    static Sculpt Arm(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.031f, 0.024f).Ball(V(0f, -Upper, -0.006f), V(0.027f, 0.034f, 0.03f), 0.01f).Limb(V(0f, -Upper, 0f), V(0f, -Upper - Lower, 0f), 0.026f, 0.017f).Limb(V(side * 0.004f, -0.12f, -0.018f), V(0f, -0.3f, -0.02f), 0.017f, 0.009f, 0.02f)
            .Crease(0.006f, -0.0035f, V(0.008f, -0.2f, 0.028f), V(0.004f, -0.36f, 0.026f), V(0.01f, -0.5f, 0.022f)).Crease(0.006f, 0.004f, V(0.02f, -0.1f, -0.03f), V(0.01f, -0.3f, -0.03f)).Rumple(-Upper + 0.02f, 0.05f, 0.004f, 0.018f, side).Dress(s, Old, 0.0115f, 1.1f);
        s.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(1.4f * (Flesh.Noise(p, 25f) - 0.4f))));
        MaidClothes.Sleeve(s, side);
        int glove = s.Count;
        const float wrist = -Upper - Lower;
        // A wide edge that slid down, and wrinkles.
        Vector3 Cuff(float r, float c)
        {
            float a = c * 2f * Mathf.PI, wide = Mathf.Lerp(0.043f, 0.0265f, Mathf.Pow(r, 0.7f)) + 0.0035f * Mathf.Sin(r * 26f + 2f * Mathf.Sin(a + side)) * (1f - Mathf.Abs(r * 1.6f - 0.8f)) + 0.0022f * Mathf.Sin(a * 5f) * (1f - r);
            return V(Mathf.Sin(a) * wide, Mathf.Lerp(wrist + 0.2f + 0.012f * Mathf.Sin(a + side), wrist - 0.005f, r), Mathf.Cos(a) * wide);
        }
        MaidClothes.Cloth(s, Rubber, Rubber.Times(0.35f), 25, 25, Cuff, p => V(p.x, 0f, p.z), (r, c) => r > 0.06f && r < 0.45f && V(c - 0.3f, (r - 0.25f) * 0.7f, 0f).magnitude < 0.05f + 0.05f * Flesh.Noise(V(c * 30f, r * 20f, 1f), 1f));
        s.Tube(Rubber.Times(0.8f), Enumerable.Range(0, 21).Select(i => Cuff(0f, i / 20f)).ToArray(), _ => 0.0032f, 5);
        int hand = s.Count;
        HandShape(side).Rumple(-0.01f, 0.03f, 0.0035f, 0.012f, side).Dress(s, Rubber, 0.0074f, 1.2f);
        for (int i = 0; i < 4; i++)
        {
            Claw(s, Tip(i), side, 0.023f + 0.005f * (i % 2));
            s.Stain(hand, "#1a130a", 0.9f, Tip(i), V(0.013f, 0.02f, 0.013f));
        }
        s.Move(hand, V(0f, wrist, 0f), Quaternion.identity, 1f);
        s.Shade(glove, (p, _, c) => Color.Lerp(c, Color.Lerp(Torn.Color, MaidClothes.Grime, 0.75f), Mathf.Clamp01(2f * (Flesh.Noise(p + Vector3.one * (side * 2f), 27f) - 0.36f) + 0.6f * Flesh.Noise(p, 80f) - 0.2f + 0.5f * Mathf.InverseLerp(wrist - 0.02f, wrist - 0.19f, p.y))));
        s.Move(0, Shoulder(side), Quaternion.identity, 1f);
        return s;
    }

    static Sculpt Thumb(float side)
    {
        var s = new Sculpt();
        Vector3 knee = V(-side * 0.004f, -0.034f, 0.012f), tip = V(-side * 0.008f, -0.068f, 0.013f);
        new Volume().Limb(V(0f, 0.004f, -0.008f), knee, 0.0135f, 0.0098f).Limb(knee, tip, 0.0098f, 0.0085f, 0.004f).Dress(s, Rubber, 0.0074f, 1.2f);
        Claw(s, tip, side, 0.02f);
        s.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(1.4f * (Flesh.Noise(p + Vector3.one * side, 27f) - 0.35f) + 0.4f * Mathf.InverseLerp(-0.03f, -0.08f, p.y))));
        return s;
    }

    // Stockings that slid down, over legs like roots.
    static Sculpt Leg(float side)
    {
        var s = new Sculpt();
        new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.055f, 0.036f).Ball(V(0f, -Thigh, 0.01f), V(0.041f, 0.047f, 0.04f), 0.02f).Limb(V(0f, -Thigh, 0f), V(0f, -Thigh - Shin, 0f), 0.035f, 0.027f).Ball(V(side * 0.004f, -Thigh - 0.13f, -0.016f), V(0.034f, 0.09f, 0.032f), 0.02f).Ball(V(0f, -Thigh - Shin + 0.03f, 0f), V(0.041f, 0.045f, 0.042f), 0.03f)
            .Crease(0.007f, -0.005f, V(0.02f, -Thigh - 0.05f, 0.035f), V(-0.01f, -Thigh - 0.16f, 0.036f), V(0.015f, -Thigh - 0.27f, 0.033f)).Rumple(-Thigh - Shin + 0.09f, 0.08f, 0.0085f, 0.021f, side).Rumple(-Thigh - 0.02f, 0.05f, 0.005f, 0.022f, side + 2f).Dress(s, Stocking, 0.0125f, 1.1f);
        s.Shade(0, (p, _, c) =>
        {
            // One of them has a ladder down to the skin.
            bool isBare = side > 0f && Mathf.Abs(p.x - 0.012f - 0.01f * Mathf.Sin(p.y * 30f)) < 0.009f + 0.006f * Flesh.Noise(p, 60f) && p.z > 0f && p.y < -Thigh + 0.03f && p.y > -Thigh - 0.32f;
            return Color.Lerp(isBare ? Skin.Color * 0.8f : c, MaidClothes.Grime, Mathf.Clamp01(1.5f * (Flesh.Noise(p, 18f) - 0.42f) + 0.6f * Mathf.InverseLerp(-Thigh, -Thigh - Shin, p.y)));
        });
        s.Move(0, Hip(side), Quaternion.identity, 1f);
        return s;
    }

    // Felt, trodden flat at the heel, and toes through the front of one of them.
    static Sculpt Slipper(float side)
    {
        const float floor = -MaidRig.Ankle;
        var s = new Sculpt();
        new Volume().Ball(V(0f, floor + 0.034f, -0.018f), V(0.031f, 0.034f, 0.036f)).Limb(V(0f, floor + 0.045f, 0f), V(side * 0.004f, floor + 0.024f, 0.12f), 0.033f, 0.024f, 0.02f).Limb(Vector3.zero, V(0f, floor + 0.04f, 0f), 0.036f, 0.034f, 0.02f).Dress(s, Stocking.Times(0.7f), 0.0115f);
        new Volume().Limb(V(0f, floor + 0.036f, 0.045f), V(side * 0.006f, floor + 0.026f, 0.155f), 0.047f, 0.036f).Limb(V(0f, floor + 0.016f, -0.05f), V(0f, floor + 0.016f, 0.05f), 0.034f, 0.04f, 0.02f).CarveBall(V(0f, floor + 0.075f, -0.02f), V(0.036f, 0.06f, 0.072f), 0.008f)
            .Crease(0.006f, 0.004f, V(-0.045f, floor + 0.03f, 0.1f), V(0f, floor + 0.08f, 0.095f), V(0.045f, floor + 0.03f, 0.1f)).Crease(0.005f, 0.003f, V(-0.045f, floor + 0.03f, 0.125f), V(0f, floor + 0.08f, 0.12f), V(0.045f, floor + 0.03f, 0.122f)).Cut(V(0f, floor + 0.008f, 0f), Vector3.down).Dress(s, Felt, 0.0105f, 1.15f);
        new Volume().Limb(V(0f, floor + 0.006f, -0.055f), V(side * 0.006f, floor + 0.006f, 0.16f), 0.037f, 0.036f).Limb(V(0f, floor + 0.006f, 0.03f), V(side * 0.003f, floor + 0.006f, 0.1f), 0.045f, 0.047f).Cut(V(0f, floor, 0f), Vector3.down).Cut(V(0f, floor + 0.013f, 0f), Vector3.up).Skin(s, Sole, 0.012f);
        if (side < 0f)
            // A bobble that was once pink.
            new Volume().Ball(V(0f, floor + 0.082f, 0.075f), Vector3.one * 0.016f).Fold(p => 0.003f * Mathf.Sin(p.x * 900f) * Mathf.Sin(p.y * 800f + p.z * 700f)).Dress(s, Paint.Of("#6d4a4c", 0.03f), 0.006f);
        else
            for (int i = 0; i < 3; i++)
            {
                Vector3 toe = V(0.028f - i * 0.02f, floor + 0.024f, 0.176f - i * 0.004f);
                new Volume().Limb(toe - Vector3.forward * 0.03f, toe + Vector3.forward * 0.008f, 0.0125f, 0.0105f).Dress(s, Old, 0.007f);
                s.Tube(Nail, new[] { toe + V(0f, 0.008f, 0f), toe + V(0.001f, 0.007f, 0.018f), toe + V(0.002f, -0.002f, 0.029f) }, t => Mathf.Lerp(0.0062f, 0.0022f, t), 5);
            }
        s.Shade(0, (p, _, c) => Color.Lerp(c, MaidClothes.Grime, Mathf.Clamp01(1.5f * (Flesh.Noise(p + Vector3.one * side, 30f) - 0.4f) + 0.5f * Mathf.InverseLerp(floor + 0.05f, floor, p.y))));
        return s;
    }
}
