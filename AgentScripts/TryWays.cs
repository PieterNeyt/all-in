using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Every corridor of the nights as a room of its own, without the night around it: pictures at the height of the eyes in ../show/ways-<name>-<which>.png, and its triangles.
// Make makes the rooms, Show takes the pictures, Jumps walks through the ones that bend and measures whether anything flickers. ways.sh does all three.
public static class TryWays
{
    const string Folder = "../show";
    const float EyeHigh = 1.6f, Inside = 1.4f;

    static readonly string[] Names = { "Gullet", "Corkscrew", "Cliff", "Split stairs", "Laundry corridor", "Boot corridor", "Dungeon corridor", "Breathing corridor", "Mirror corridor", "Arched corridor", "Shrinking corridor", "Bent corridor", "Entrance corridor", "Upside room" };
    // Besides both ends and the middle: from where, which way and how far up, seen in the room.
    static readonly Dictionary<string, (string name, Vector3 from, float yaw, float pitch)[]> Looks = new Dictionary<string, (string, Vector3, float, float)[]>
    {
        ["Gullet"] = new[] { ("turn", new Vector3(0.8f, 0f, -1.2f), -47f, 0f), ("middle", new Vector3(0f, 0f, 0f), 0f, 0f), ("quarter", new Vector3(0f, 0f, -4f), 0f, -8f) },
        ["Corkscrew"] = new[] { ("turn", new Vector3(-0.9f, 0f, 4f), 49f, 0f), ("middle", new Vector3(0f, 0f, -0.8f), 0f, 48f), ("quarter", new Vector3(0f, 0f, -5f), 0f, 0f), ("further", new Vector3(0f, 0f, 3f), 0f, 0f) },
        ["Cliff"] = new[] { ("middle", new Vector3(-6.25f, 0f, -2.6f), 0f, -25f), ("side", new Vector3(-6.25f, 0f, 0f), 90f, 0f), ("back", new Vector3(1f, 0f, 0f), -90f, 0f) },
        ["Split stairs"] = new[] { ("middle", new Vector3(0f, 0f, -3f), 0f, 0f), ("up", new Vector3(-2f, 0f, -1.4f), -20f, 12f), ("down", new Vector3(2f, 0f, -1.4f), 20f, -25f) },
        ["Laundry corridor"] = new[] { ("turn", new Vector3(0.8f, 0f, -0.9f), -51f, 0f), ("middle", new Vector3(0f, 0f, -1.5f), 25f, 0f), ("tubs", new Vector3(0.4f, 0f, 1.8f), -145f, -15f) },
        ["Boot corridor"] = new[] { ("turn", new Vector3(-0.8f, 0f, -4.2f), 42f, 0f), ("middle", new Vector3(0f, 0f, -0.8f), 0f, -8f), ("door", new Vector3(0.5f, 0f, 1.4f), -45f, -15f) },
        ["Dungeon corridor"] = new[] { ("turn", new Vector3(0.5f, 0f, -4f), -45f, 0f), ("middle", new Vector3(-0.3f, 0f, -1.6f), 30f, 0f), ("cell", new Vector3(-0.7f, 0f, 0.2f), 90f, 0f) },
        ["Breathing corridor"] = new[] { ("turn", new Vector3(-0.8f, 0f, -2.7f), 50f, 0f), ("middle", new Vector3(0f, 0f, -1f), 0f, 0f), ("tapestry", new Vector3(-0.6f, 0f, 1.8f), 55f, 0f) },
        ["Mirror corridor"] = new[] { ("turn", new Vector3(-0.8f, 0f, -4.4f), 42f, 0f), ("middle", new Vector3(0.3f, 0f, -2.2f), -30f, 0f), ("screen", new Vector3(0.6f, 0f, -0.4f), -35f, 0f) },
        ["Arched corridor"] = new[] { ("middle", new Vector3(0f, 0f, 0f), 0f, 5f) },
        ["Shrinking corridor"] = new[] { ("middle", new Vector3(0f, 0f, -1f), 0f, 0f) },
        ["Bent corridor"] = new[] { ("middle", new Vector3(-3.6f, 0f, 0.6f), -20f, 0f), ("corner", new Vector3(-3.6f, 0f, 3.6f), 90f, 0f) },
        ["Upside room"] = new[] { ("middle", new Vector3(0f, 0f, -4.4f), 0f, 12f), ("up", new Vector3(0.6f, 0f, -3.4f), 0f, 48f), ("case", new Vector3(-1.4f, 0f, -0.4f), -50f, 0f), ("hearth", new Vector3(0.5f, 0f, 2.6f), -8f, 10f), ("window", new Vector3(-0.6f, 0f, -1.2f), 112f, 0f) },
        ["Entrance corridor"] = new[] { ("middle", new Vector3(0f, 0f, -1f), 0f, 5f) },
    };

    public static string Make(string name) => RoomMaker.Make(name, true);

    public static string Show()
    {
        if (EditorApplication.isPlaying) return "In Play: stop first.";
        if (EditorSceneManager.GetActiveScene().isDirty) return "The open scene has changes that were not saved.";
        Directory.CreateDirectory(Folder);
        return string.Join("\n", Names.Select(Look));
    }

    public static string Look(string name)
    {
        (Room room, StrangeHall strange, Camera camera) = Stand(name);
        IEnumerable<(string, Vector3, Quaternion)> looks = Looks[name].Select(l => (l.name, l.from, Quaternion.Euler(-l.pitch, l.yaw, 0f)));
        foreach ((string which, int port) in new[] { ("begin", 0), ("end", 1) })
        {
            Transform at = room.Ports[port].At;
            looks = looks.Append((which, at.position - at.forward * Inside, Quaternion.LookRotation(-at.forward)));
        }
        using var picture = new Picture(camera, 960, 540, 4);
        foreach ((string which, Vector3 from, Quaternion turn) in looks) File.WriteAllBytes($"{Folder}/ways-{name.ToLowerInvariant().Replace(' ', '-')}-{which}.png", picture.Take(strange, from + Vector3.up * EyeHigh, turn).EncodeToPNG());
        int all = room.GetComponentsInChildren<MeshFilter>(true).Sum(f => (int)f.sharedMesh.GetIndexCount(0, 0) / 3);
        return $"{Model.Report(room.transform.Find("Shell").gameObject, 20000)}; with everything in it {all:N0}, {room.Lamps.Length} lamps, {room.GetComponentsInChildren<HidePlace>(true).Length} to hide, {room.GetComponentsInChildren<Stash>(true).Length} for loot";
    }

    static (Room, StrangeHall, Camera) Stand(string name)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        HallScene.Darkness("Assets/Scenes/Ways look.asset");
        Room room = CastleSetup.Load(name);
        room.GetComponent<RoomLight>().Gain = 7f;
        WaysSetup.Add(new[] { room });
        return (room, room.GetComponentInChildren<StrangeHall>(), HallScene.Me().Eye.GetComponent<Camera>());
    }

    // Two centimetres a picture through the ones that bend, and how much each block of 16 pixels jumps in brightness.
    public static string Jumps()
    {
        if (EditorApplication.isPlaying) return "In Play: stop first.";
        if (EditorSceneManager.GetActiveScene().isDirty) return "The open scene has changes that were not saved.";
        return string.Join("\n", new[] { "Corkscrew", "Cliff" }.Select(Jump));
    }

    static string Jump(string name)
    {
        const int wide = 640, high = 352, block = 16, steps = 50;
        const float much = 12f;
        (Room room, StrangeHall strange, Camera camera) = Stand(name);
        Transform door = room.Ports[0].At;
        using var picture = new Picture(camera, wide, high, 1);
        float worst = 0f, worstAt = 0f;
        int jumped = 0;
        byte[] before = null;
        foreach (float start in new[] { 5f, 9f, 13f })
        {
            float[] last = null;
            for (int i = 0; i < steps; i++)
            {
                float along = start + 0.02f * i;
                Texture2D image = picture.Take(strange, door.position - door.forward * along + Vector3.up * EyeHigh, Quaternion.Euler(-12f, 0f, 0f));
                Color32[] all = image.GetPixels32();
                var now = new float[wide / block * (high / block)];
                for (int p = 0; p < all.Length; p++) now[p / wide / block * (wide / block) + p % wide / block] += (all[p].r + all[p].g + all[p].b) / (3f * block * block);
                byte[] png = image.EncodeToPNG();
                if (last != null && i > 2)
                {
                    float[] apart = now.Select((v, k) => Mathf.Abs(v - last[k])).ToArray();
                    jumped += apart.Count(a => a > much);
                    if (apart.Max() > worst)
                    {
                        (worst, worstAt) = (apart.Max(), along);
                        File.WriteAllBytes($"{Folder}/ways-{name.ToLowerInvariant()}-jump-a.png", before);
                        File.WriteAllBytes($"{Folder}/ways-{name.ToLowerInvariant()}-jump-b.png", png);
                    }
                }
                (last, before) = (now, png);
            }
        }
        return $"{name}: worst jump of a block {worst:0.0} of 255 at {worstAt:0.00} m, blocks that jump more than {much}: {jumped}";
    }

    class Picture : IDisposable
    {
        readonly Camera camera;
        readonly RenderTexture target;
        readonly Texture2D image;

        public Picture(Camera camera, int wide, int high, int samples)
        {
            this.camera = camera;
            target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = samples };
            image = new Texture2D(wide, high, TextureFormat.RGB24, false);
            camera.targetTexture = target;
        }

        // In the editor nobody calls the corridor before it is drawn.
        public Texture2D Take(StrangeHall strange, Vector3 from, Quaternion turn)
        {
            camera.transform.SetPositionAndRotation(from, turn);
            if (strange is ScrewHall screw) screw.Hang(from);
            if (strange is CliffHall cliff) cliff.Hang(CliffHall.First, 1f);
            if (strange != null)
            {
                strange.Show(from);
                strange.Widen(camera);
            }
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            if (strange != null) strange.Narrow();
            return image;
        }

        public void Dispose()
        {
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(image);
            target.Release();
            Shader.SetGlobalVector("_ScrewWay", Vector4.zero);
            Shader.SetGlobalVector("_ThroatAxis", Vector4.zero);
            Shader.SetGlobalFloat("_CliffSharp", 0f);
        }
    }
}
