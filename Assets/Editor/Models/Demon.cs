using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static DemonBody;

// Assets/Models/The Demon.prefab: the host, and what he becomes when the time is up. The joints have the names of the host, so everything that moves him also moves this one.
public static class Demon
{
    const int Last = 3;
    // Light Layer 1 of the project: nothing else is in it.
    const uint Layer = DemonLook.Own;

    static readonly List<DemonPart> parts = new List<DemonPart>();
    static readonly List<DemonJoint> joints = new List<DemonJoint>();
    static DemonPart flesh;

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
        Loose(model, "Slime", head, DemonGore.Slime(DemonMouth.Threads.Length));
        Loose(model, "Splash", null, DemonGore.Splash());
        Loose(model, "Shade", null, DemonGore.Shade());
        Loose(model, "Blood drop", null, DemonGore.Drop());
        // Only for DemonTurn.
        for (int i = 0; i < DemonBones.Ribs; i++) model.Part($"Rib {i}", chest, DemonBones.Foot(i), DemonBones.Rib(i));
        model.Part("Gash", chest, Vector3.zero, DemonBones.Gash());
        model.Part("Splinter", null, Vector3.zero, DemonBones.Splinter());
        model.Part("Flying drop", null, Vector3.zero, DemonBones.Blob());
        model.Part("Flying chip", null, Vector3.zero, DemonBones.Chip());
        model.Part("Dark place", null, Vector3.zero, DemonBones.Place());
        Assemble(model.Root);
        return model.Save();
    }

    static void Face(Model model, Transform head)
    {
        Living(model, "Face", head, (k, isOpen) => DemonHead.Face(k, isOpen), () => DemonHead.Face(0, false, 1f));
        Living(model, "Mouth", head, (k, isOpen) => DemonMouth.Build(k, isOpen), () => DemonMouth.Build(0, false, 1f));
        Living(model, "Scare flesh", head, DemonFlesh.Build);
        flesh = parts[parts.Count - 1];
        parts.Remove(flesh);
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
        Func<int, Sculpt> whole = Bloody(name, make, out List<int> roots);
        Sculpt[] shut = { whole(0), whole(1), whole(2), whole(Last) };
        Keep(model, name, parent, shut, new Sculpt[0], shut[Last], roots);
    }

    static void Living(Model model, string name, Transform parent, Func<int, bool, Sculpt> make, Func<Sculpt> grin = null)
    {
        Func<int, Sculpt> closed = Bloody(name, k => make(k, false), out List<int> roots), wide = Bloody(name, k => make(k, true), out _);
        Sculpt[] shut = { closed(0), closed(1), closed(2), closed(Last) }, open = { wide(0), wide(1), wide(2), wide(Last) };
        // Only the widest one has all its triangles.
        Keep(model, name, parent, shut, open, open[Last], roots, grin == null ? null : Bloody(name, _ => grin(), out _)(0));
    }

    // With the blood that ran down it, the same runs at every stage.
    static Func<int, Sculpt> Bloody(string name, Func<int, Sculpt> make, out List<int> roots)
    {
        var all = roots = new List<int>();
        return k =>
        {
            Sculpt sculpt = make(k);
            all.Clear();
            DemonGore.Runs(name, sculpt, all);
            return sculpt;
        };
    }

    static void Keep(Model model, string name, Transform parent, Sculpt[] shut, Sculpt[] open, Sculpt fullest, List<int> roots, Sculpt grin = null)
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
        var part = new DemonPart { Filter = filter, Shut = All(shut, "shut"), Open = All(open, "open"), Grin = grin == null ? null : Stage(grin, "grin", 0), Late = DemonGore.Late(name, shut[Last], roots), Roots = roots.ToArray() };
        (shown.normals, shown.colors) = (part.Shut[0].normals, part.Shut[0].colors);
        // Large enough for all of him, because he is not measured again when he changes.
        Bounds room = shown.bounds;
        foreach (Sculpt sculpt in new[] { shut[Last], fullest }) foreach (Vector3 point in sculpt.Points) room.Encapsulate(point);
        shown.bounds = room;
        parts.Add(part);
    }

    // What gets its shape while he moves, so it cannot be made lighter or measured beforehand.
    static void Loose(Model model, string name, Transform parent, Sculpt sculpt)
    {
        Transform part = model.Living(name, parent, sculpt, sculpt);
        part.GetComponent<MeshFilter>().sharedMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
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
        lamp.GetUniversalAdditionalLightData().renderingLayers = 1 | Layer;
        look.Lamp = lamp;
        var sheen = new GameObject("Sheen").AddComponent<Light>();
        sheen.transform.SetParent(root.transform, false);
        (sheen.type, sheen.range, sheen.color, sheen.shadows) = (LightType.Point, 5f, new Color(1f, 0.9f, 0.82f), LightShadows.None);
        sheen.GetUniversalAdditionalLightData().renderingLayers = Layer;
        foreach (MeshRenderer part in root.GetComponentsInChildren<MeshRenderer>(true)) part.renderingLayerMask |= Layer;
        look.Sheen = sheen;
        look.Mouth = parts.FindIndex(p => p.Filter.name == "Mouth");
        look.Flesh = flesh;
        flesh.Filter.gameObject.SetActive(false);
        look.Slime = new DemonSlime { Filter = Named("Slime").GetComponent<MeshFilter>(), Threads = DemonMouth.Threads };
        look.Splash = new DemonSplash { Filter = Named("Splash").GetComponent<MeshFilter>() };
        look.Shade = Named("Shade").GetComponent<MeshRenderer>();
        look.Shade.gameObject.SetActive(false);
        look.Shade.renderingLayerMask = Named("Splash").GetComponent<MeshRenderer>().renderingLayerMask = DemonLook.Unlit;
        look.Drops = new DemonDrops { Drop = Named("Blood drop").gameObject };
        var rim = new GameObject("Rim").AddComponent<Light>();
        rim.transform.SetParent(root.transform, false);
        (rim.type, rim.color, rim.shadows) = (LightType.Point, new Color(0.55f, 0.7f, 1f), LightShadows.None);
        rim.GetUniversalAdditionalLightData().renderingLayers = Layer;
        look.Turn = new DemonTurn.Things { Gash = Named("Gash"), Splinter = Named("Splinter"), Place = Named("Dark place"), Blob = Named("Flying drop").gameObject, Chip = Named("Flying chip").gameObject, Rim = rim };
        look.Turn.Ribs = new Transform[DemonBones.Ribs];
        for (int i = 0; i < DemonBones.Ribs; i++) look.Turn.Ribs[i] = Named($"Rib {i}");
        look.Turn.Place.GetComponent<MeshRenderer>().renderingLayerMask &= ~Layer;
        look.Turn.Show(false);
        foreach (Transform hidden in new[] { look.Splash.Filter.transform, look.Drops.Drop.transform, look.Turn.Blob.transform, look.Turn.Chip.transform }) hidden.gameObject.SetActive(false);
    }
}
