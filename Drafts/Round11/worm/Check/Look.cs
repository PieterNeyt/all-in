using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class TextAsset { public byte[] bytes; public string text; }
public static class Resources { public static T Load<T>(string name) where T : class { string f = System.IO.Directory.GetFiles("C:/Users/neytp/UnityProjects/Hotel/Assets/Resources", System.IO.Path.GetFileName(name) + ".*", System.IO.SearchOption.AllDirectories).First(x => !x.EndsWith(".meta")); return new TextAsset { bytes = System.IO.File.ReadAllBytes(f), text = System.IO.File.ReadAllText(f) } as T; } }

static partial class Look
{
    static DemonLook demon;

    static void Shape(float danger, float open)
    {
        foreach (DemonPart part in demon.Parts) { part.Blood = Mathf.Lerp(0.06f, 0.8f, danger); part.Show(danger, open); }
        foreach (DemonJoint joint in demon.Joints) joint.Show(danger);
        demon.Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, danger), 0f, 0f);
        demon.Hat.gameObject.SetActive(danger < 0.66f);
    }

    static void Collect(params GameObject[] all) { corners = new List<Corner>(); foreach (GameObject g in all) Gather(g.transform, true); }

    static void Main(string[] args)
    {
        demon = Demon.Build().GetComponent<DemonLook>();
        More(args[0], args.Skip(1).ToArray());
    }
    static partial void More(string folder, string[] what);
}
