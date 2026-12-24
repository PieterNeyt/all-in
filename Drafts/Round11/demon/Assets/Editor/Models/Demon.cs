using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static DemonBody;

// Assets/Models/The Demon.prefab: the host, and what he becomes when the time is up. The joints have the names of the host, so everything that moves him also moves this one.
public static class Demon
{
    const int Last = 3;

    static readonly List<DemonPart> parts = new List<DemonPart>();
    static readonly List<DemonJoint> joints = new List<DemonJoint>();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Night/The demon")]
    static void Again() => Build();

    public static GameObject Build()
    {
        parts.Clear();
        joints.Clear();
        var model = new Model("The Demon");
        Transform hips = Place(model, "Hips", null, k => V(0f, Thigh(k) + Shin(k) + 0.085f, 0f)), chest = Place(model, "Chest", hips, _ => V(0f, 0.08f, 0f)), neck = Place(model, "Neck", hips, Neck), head = Place(model, "Head", neck, DemonBody.Head);
        chest.localRotation = Quaternion.Euler(5f, 0f, 0f);
        Skin(model, "Hips skin", hips, Hips);
        Skin(model, "Chest skin", chest, Chest);
        Skin(model, "Throat", neck, Throat);
        Face(model, head);
        foreach (float side in DemonHead.Sides)
        {
            string which = side < 0f ? " L" : " R";
            Transform upper = Place(model, "Upper arm" + which, hips, k => Shoulder(k, side)), lower = Place(model, "Lower arm" + which, upper, k => V(0f, -Upper(k), 0f)), hand = Place(model, "Hand" + which, lower, k => V(0f, -Lower(k), 0f));
            Skin(model, "Sleeve" + which, upper, k => UpperArm(k, side));
            Skin(model, "Cuff" + which, lower, k => LowerArm(k, side));
            Skin(model, "Fingers" + which, hand, k => Hand(k, side));
            Transform leg = Place(model, "Upper leg" + which, hips, k => Hip(k, side)), shin = Place(model, "Lower leg" + which, leg, k => V(0f, -Thigh(k), 0f)), foot = Place(model, "Foot" + which, shin, k => V(0f, -Shin(k), 0f));
            Skin(model, "Thigh" + which, leg, k => UpperLeg(k, side));
            Skin(model, "Calf" + which, shin, k => LowerLeg(k, side));
            Skin(model, "Shoe" + which, foot, k => Foot(k, side));
        }
        Assemble(model.Root);
        return model.Save();
    }

    static void Face(Model model, Transform head)
    {
        Living(model, "Face", head, DemonHead.Face);
        Living(model, "Mouth", head, DemonMouth.Build);
        Skin(model, "Horns", head, DemonHorns.Build);
        foreach (float side in DemonHead.Sides)
        {
            string name = side < 0f ? "Eye L" : "Eye R";
            Transform eye = Place(model, name, head, k => new DemonSkull(k, false).Eye(side, false).at);
            Living(model, name + " ball", eye, (k, isOpen) => DemonHorns.Eye(k, isOpen, side));
        }
        var hat = new Sculpt();
        Visitor.Hat(hat);
        model.Part("Hat", head, Vector3.zero, hat);
    }

    // A joint that moves while he grows.
    static Transform Place(Model model, string name, Transform parent, Func<int, Vector3> at)
    {
        Transform joint = model.Joint(name, parent, at(0));
        joints.Add(new DemonJoint { Joint = joint, Places = new[] { at(0), at(1), at(2), at(Last) } });
        return joint;
    }

    static void Skin(Model model, string name, Transform parent, Func<int, Sculpt> make)
    {
        Sculpt[] shut = { make(0), make(1), make(2), make(Last) };
        Keep(model, name, parent, shut, new Sculpt[0], shut[Last]);
    }

    static void Living(Model model, string name, Transform parent, Func<int, bool, Sculpt> make)
    {
        Sculpt[] shut = { make(0, false), make(1, false), make(2, false), make(Last, false) }, open = { make(0, true), make(1, true), make(2, true), make(Last, true) };
        // Only the widest one has all its triangles.
        Keep(model, name, parent, shut, open, open[Last]);
    }

    static void Keep(Model model, string name, Transform parent, Sculpt[] shut, Sculpt[] open, Sculpt fullest)
    {
        var filter = model.Living(name, parent, shut[0], fullest).GetComponent<MeshFilter>();
        Mesh shown = filter.sharedMesh;
        Mesh Stage(Sculpt sculpt, string kind, int i)
        {
            if (sculpt.Count != fullest.Count) throw new InvalidOperationException($"{name} {kind} {i} has {sculpt.Count} points instead of {fullest.Count}.");
            Mesh whole = sculpt.ToMesh(name), mesh = new Mesh { name = $"{name} {kind} {i}" };
            (mesh.vertices, mesh.normals, mesh.colors) = (whole.vertices, whole.normals, whole.colors);
            AssetDatabase.AddObjectToAsset(mesh, shown);
            return mesh;
        }
        Mesh[] All(Sculpt[] from, string kind) { var made = new Mesh[from.Length]; for (int i = 0; i < made.Length; i++) made[i] = Stage(from[i], kind, i); return made; }
        var part = new DemonPart { Filter = filter, Shut = All(shut, "shut"), Open = All(open, "open") };
        (shown.normals, shown.colors) = (part.Shut[0].normals, part.Shut[0].colors);
        // Large enough for all of him, because he is not measured again when he changes.
        Bounds room = shown.bounds;
        foreach (Sculpt sculpt in new[] { shut[Last], fullest }) foreach (Vector3 point in sculpt.Points) room.Encapsulate(point);
        shown.bounds = room;
        parts.Add(part);
    }

    static void Assemble(GameObject root)
    {
        var look = root.AddComponent<DemonLook>();
        look.Walker = root.AddComponent<Walker>();
        look.Walker.Find(Speaker.Host, Walker.Hold.Side);
        (look.Parts, look.Joints) = (parts.ToArray(), joints.ToArray());
        Transform Named(string name) => Array.Find(root.GetComponentsInChildren<Transform>(), t => t.name == name);
        (look.Chest, look.Neck, look.Hat, look.Eyes) = (Named("Chest"), Named("Neck"), Named("Hat"), new[] { Named("Eye L"), Named("Eye R") });
        // Only for the one he has: without it the dark swallows him.
        var lamp = new GameObject("Scare lamp").AddComponent<Light>();
        lamp.transform.SetParent(root.transform, false);
        (lamp.type, lamp.range, lamp.color, lamp.shadows, lamp.enabled) = (LightType.Point, 2.2f, new Color(1f, 0.62f, 0.4f), LightShadows.None, false);
        look.Lamp = lamp;
    }
}
