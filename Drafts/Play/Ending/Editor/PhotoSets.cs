using System.Collections.Generic;
using UnityEngine;
using static EndingScene;
using static Stonework;

// Editor: what Pip saw. Every photo is a small set far below the castle; the host stands in all of them, each time a little closer.
public static class PhotoSets
{
    static readonly Vector3 Studio = V(0f, -300f, 0f);
    static readonly Color Bulb = new Color(0.9f, 0.95f, 1f);

    static readonly List<PhotoStudio.Photo> photos = new List<PhotoStudio.Photo>();
    static Transform root;

    // In the order in which they are browsed, see EscapeRules.Photos. The last one is the one of the painting.
    public static PhotoStudio Build(Transform camera)
    {
        photos.Clear();
        root = Group("Photos", null, Studio);
        Van();
        Hall();
        Stairs();
        Wheel();
        Asleep();
        Selfie();
        EscapeSetup.Painted(Set(420, V(0f, 1.45f, -2.5f), V(0f, 1.45f, 0f), 60f, "#3b3538", "#55515a", 14f), Vector3.zero, 180f, 1f);

        var studio = root.gameObject.AddComponent<PhotoStudio>();
        studio.Photos = photos.ToArray();
        studio.Camera = Group("Lens", root).gameObject.AddComponent<Camera>();
        (studio.Camera.nearClipPlane, studio.Camera.farClipPlane, studio.Camera.clearFlags, studio.Camera.backgroundColor, studio.Camera.enabled) = (0.05f, 30f, CameraClearFlags.SolidColor, Color.black, false);
        studio.Number = Part("Number", studio.Camera.transform, V(0f, 0f, 0.2f), new Mesh { name = "Number" }).GetComponent<MeshFilter>();
        studio.Screen = Glass("Screen", camera, V(0f, 0.044f, -0.0235f), H(0.078f, 0.0585f), false).GetComponent<Renderer>();
        return studio;
    }

    // On a floor before a wall, lit by one flash beside the lens.
    static Transform Set(int number, Vector3 eye, Vector3 at, float zoom, string ground, string wall, float power)
    {
        Transform set = Group("Photo " + number, root, V(photos.Count * 40f, 0f, 0f));
        var stage = new Sculpt();
        stage.Box(Paint.Of(ground, 0.15f), V(0f, -0.1f, 0f), V(14f, 0.1f, 14f), 0.01f, null, 1);
        stage.Box(Paint.Of(wall, 0.1f), V(0f, 5f, 9f), V(14f, 6f, 0.1f), 0.01f, null, 1);
        Part("Stage", set, Vector3.zero, stage.ToMesh("Stage"));
        Transform lens = Group("Eye", set, eye);
        lens.localRotation = Quaternion.LookRotation(at - eye);
        Lamp("Flash", lens, V(0.25f, 0.2f, 0f), Bulb, 22f, power);
        photos.Add(new PhotoStudio.Photo { Number = number, Set = set.gameObject, Eye = lens, Zoom = zoom });
        return set;
    }

    static void Van()
    {
        Transform set = Set(31, V(2.6f, 1.5f, -5.2f), V(-0.3f, 1.2f, 0f), 52f, "#3a3530", "#1a1c26", 60f);
        Put("Van", set, Vector3.zero, 150f);
        Put("The Host", set, V(-2.6f, 0f, 5.6f), 170f);
    }

    static void Hall()
    {
        Transform set = Set(118, V(0.4f, 1.3f, -4.2f), V(-0.2f, 1.2f, 1f), 52f, "#4a2e22", "#5a3230", 45f);
        Put("Grandfather clock", set, V(1.5f, 0f, 1.6f), 190f);
        Put("Armchair", set, V(-1.4f, 0f, 0.6f), 150f);
        Put("The Host", set, V(-0.1f, 0f, 3.2f), 180f);
    }

    static void Stairs()
    {
        Transform set = Set(207, V(-0.3f, 1.1f, -3f), V(0.2f, 1.7f, 1f), 56f, "#4a2e22", "#4e3a3a", 35f);
        var steps = new Sculpt();
        for (int i = 0; i < 9; i++) steps.Box(Paint.Of(i % 2 == 0 ? "#6f655c" : "#665c55", 0.2f), V(0f, 0.09f + i * 0.09f, 1f + i * 0.3f), V(2.4f, 0.09f + i * 0.09f, 0.15f), 0.02f, null, 1);
        Part("Steps", set, Vector3.zero, steps.ToMesh("Steps"));
        Put("The Host", set, V(0.7f, 0.54f, 1.6f), 186f);
    }

    // The one that matters: which way it turns.
    static void Wheel()
    {
        Transform set = Set(412, V(-0.25f, 1.25f, -2.1f), V(0.12f, 1.35f, 0f), 58f, "#4b4a44", "#2a2c36", 22f);
        Put("Ending wheel post", set);
        Put("Ending wheel", set, V(0f, EndingModels.WheelHigh, 0f)).localRotation = Quaternion.Euler(0f, 0f, -38f);
        var arrow = new Ink(6);
        var chalk = new Pen { Color = new Color(0.95f, 0.9f, 0.75f), Lean = 0f, Shake = 0.15f, Wide = 1f };
        const float around = 0.7f, thick = 0.034f, shake = 0.002f;
        // Clockwise from the top.
        Vector2 On(float degrees, float far) => H(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * far;
        for (int i = 0; i < 11; i++) arrow.Line(chalk, On(-50f + i * 11f, around), On(-39f + i * 11f, around), thick, shake);
        foreach (float side in Sides) arrow.Line(chalk, On(71f, around), On(56f, around + side * 0.1f), thick, shake);
        Part("Arrow", set, V(0f, EndingModels.WheelHigh, -0.12f), arrow.ToMesh(null));
        Put("The Host", set, V(0.95f, 0f, 0.75f), 196f);
    }

    static void Asleep()
    {
        Transform set = Set(418, V(0.1f, 1.25f, -2f), V(0f, 0.85f, 0f), 58f, "#3b2c26", "#3a2a35", 18f);
        Put("Sofa", set, V(0f, 0f, 0.1f), 180f);
        foreach ((string model, float x, float tilt) in new[] { ("1 The IT nerd", -0.42f, 16f), ("2 The big one", 0.42f, -12f) })
        {
            Transform who = Put(model, set, Vector3.zero, 180f);
            Sit(who, V(x, 0.5f, 0f), false);
            Shut(who, 1f);
            Limb(who, "Head").localRotation *= Quaternion.Euler(14f, 0f, tilt);
        }
        Put("The Host", set, V(0.02f, 0f, 0.72f), 180f);
    }

    // Somebody finally took one of him.
    static void Selfie()
    {
        Transform set = Set(419, V(0.16f, 1.12f, -0.95f), V(0.02f, 1.12f, 0f), 58f, "#3b2c26", "#2c2430", 6f);
        Transform pip = Put("3 The tiny tourist", set, Vector3.zero, 176f), host = Put("The Host", set, V(0.3f, -0.34f, 0.2f), 190f);
        Shut(pip, 0.55f);
        var walker = host.gameObject.AddComponent<Walker>();
        walker.Find(Speaker.Host, Walker.Hold.Side);
        // Around him, and the hand comes back on the other side.
        walker.Hand(1, set.TransformPoint(V(-0.2f, 0.92f, -0.1f)), 0.6f);
        walker.Hand(0, set.TransformPoint(V(0.42f, 0.7f, -0.02f)), 0.6f);
        Object.DestroyImmediate(walker);
    }
}
