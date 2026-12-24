using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Stonework;
using Object = UnityEngine.Object;

// Editor: what Escape and Home have in common. Both begin as the finished hall of which only the people and the screen are kept.
public class EndingScene
{
    const string HallPath = "Assets/Scenes/Hall.unity", SkyPath = "Assets/Settings/Ending sky.mat", ScreenPath = "Assets/Settings/Ending screen.mat";
    static readonly string[] Kept = { "Night", "Dust", "Look", "Player", "Second player", "Chain", "Partner", "Pause", "Mixer", "Host", "Host actor", "Bangs", "Screen" };

    public static readonly Vector3 NapkinAt = new Vector3(0f, 0.6f, 0.135f);
    public const float NapkinTilt = -6f;

    public readonly Scene Scene;
    public readonly string Path;
    public readonly Partner Partner;
    public readonly Gait Host;
    public readonly HostActor Actor;
    public readonly Transform Screen;
    public readonly Image Black;
    public readonly Light Sun;
    public readonly Air Air;

    public EndingScene(string name)
    {
        Path = $"Assets/Scenes/{name}.unity";
        // Over the old one, so that the scene keeps its number.
        Scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(Scene, Path)) throw new IOException($"Could not save {Path}.");
        GameObject[] roots = Scene.GetRootGameObjects();
        foreach (string kept in Kept) if (!roots.Any(r => r.name == kept)) throw new InvalidOperationException($"The hall has no {kept} any more.");
        foreach (GameObject root in roots.Where(r => !Kept.Contains(r.name))) Object.DestroyImmediate(root);
        GameObject Root(string which) => roots.First(r => r != null && r.name == which);

        Partner = Root("Partner").GetComponent<Partner>();
        (Host, Actor) = (Root("Host").GetComponent<Gait>(), Root("Host actor").GetComponent<HostActor>());
        (Sun, Air) = (Root("Night").GetComponent<Light>(), Root("Dust").GetComponent<Air>());
        Air.Indoors = false;
        Screen = Root("Screen").transform;
        Black = Screen.GetComponent<Arrive>().Black;
        Screen.GetComponent<Arrive>().Keys.text = "";
        foreach (MonoBehaviour part in Screen.GetComponents<MonoBehaviour>().Where(p => p is Arrive)) Object.DestroyImmediate(part);
        // There is nothing to carry here, and Friend asks Carrying.
        foreach (Player body in Partner.Bodies) foreach (Friend part in body.GetComponents<Friend>()) Object.DestroyImmediate(part);
        foreach (OwnBody body in Partner.Chain.Bodies)
            if (body.GetComponentInChildren<Voice>(true) == null) StorySetup.AddVoice(body.Gait, body.Player.Who);
        // He is dressed for breakfast.
        Transform chest = Limb(Host.transform, "Chest"), napkin = Put("Ending napkin", chest, NapkinAt);
        napkin.localRotation = Quaternion.Euler(NapkinTilt, 0f, 0f);
    }

    public Player[] Bodies => Partner.Bodies;

    // The story in everything that shows or sends one.
    public void Tell(Teller story, AudioSource[] room)
    {
        (story.Players, story.HostBody, story.WayDoors, story.Chain) = (Partner.Bodies.ToList(), Host.transform, new Door[0], Partner.Chain);
        Actor.Story = story;
        var stage = Screen.GetComponent<Stage>();
        (stage.Story, stage.Room) = (story, room);
        NetStage net = NetSetup.AddStage(Partner, new Door[0], new (Gait, Behaviour)[0], null);
        net.Story = story;
        // For a guest NetStage switches the thoughts of the friends off. Nobody is here, so it gets a head that never wakes up.
        var nobody = new GameObject("No friends");
        nobody.SetActive(false);
        net.Cast = nobody.AddComponent<NpcCast>();
    }

    public void Save()
    {
        EditorSceneManager.SaveScene(Scene);
        if (!EditorBuildSettings.scenes.Any(s => s.path == Path)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Path, true)).ToArray();
    }

    public static void NeedsLine(string id)
    {
        if (Lines.All.All(l => l.id != id)) throw new InvalidOperationException($"The game has no line {id}: add escape.json and home.json to its lines first.");
    }

    // ---- Small helpers

    public static Transform Group(string name, Transform parent, Vector3 place = default)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        group.localPosition = place;
        return group;
    }

    public static Transform Point(string name, Transform parent, Vector3 place, float turn)
    {
        Transform point = Group(name, parent, place);
        point.localRotation = Quaternion.Euler(0f, turn, 0f);
        return point;
    }

    public static Transform Put(string name, Transform parent, Vector3 place = default, float turn = 0f, float size = 1f)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException("No model " + name);
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        foreach (Collider old in item.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        item.localScale = Vector3.one * size;
        return item;
    }

    // A mesh of this scene only.
    public static Transform Part(string name, Transform parent, Vector3 place, Mesh mesh)
    {
        Transform part = Group(name, parent, place);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return part;
    }

    public static Transform Limb(Transform root, string name) => root.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    public static BoxCollider Box(string name, Transform parent, Vector3 center, Vector3 size, float turn = 0f)
    {
        var box = Point(name, parent, center, turn).gameObject.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    public static Light Lamp(string name, Transform parent, Vector3 place, Color color, float range, float power)
    {
        var lamp = Group(name, parent, place).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, color, range, power, LightShadows.None);
        return lamp;
    }

    // Batches what never moves.
    public static void Fix(Transform root)
    {
        foreach (Transform part in root.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(part.gameObject, StaticEditorFlags.BatchingStatic);
    }

    public static AudioClip Clip(string name)
    {
        var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Sounds/{name}.wav");
        return clip != null ? clip : throw new FileNotFoundException($"There is no sound {name}.");
    }

    static Material Made(string path, string shader)
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find(shader)), path);
        return material;
    }

    // Shines by itself and shows a picture, for the camera and the mirror. Seen from the -z side.
    public static Transform Glass(string name, Transform parent, Vector3 place, Vector2 size, bool isMirrored)
    {
        Vector2 half = size / 2f;
        (float left, float right) = isMirrored ? (1f, 0f) : (0f, 1f);
        var mesh = new Mesh
        {
            name = name,
            vertices = new[] { V(-half.x, -half.y, 0f), V(-half.x, half.y, 0f), V(half.x, half.y, 0f), V(half.x, -half.y, 0f) },
            uv = new[] { H(left, 0f), H(left, 1f), H(right, 1f), H(right, 0f) },
            triangles = new[] { 0, 1, 2, 0, 2, 3 },
        };
        mesh.RecalculateNormals();
        Transform glass = Part(name, parent, place, mesh);
        glass.GetComponent<Renderer>().sharedMaterial = Made(ScreenPath, "Universal Render Pipeline/Unlit");
        return glass;
    }

    public static void Sky(string name, Color zenith, Color light, Color dark)
    {
        Material sky = Made(SkyPath.Replace("Ending", name), "All In/Sky");
        sky.SetColor("_Zenith", zenith);
        sky.SetColor("_CloudLight", light);
        sky.SetColor("_CloudDark", dark);
        sky.SetFloat("_Clouds", 0.55f);
        RenderSettings.skybox = sky;
    }

    // ---- People who do not move by themselves

    // Hips on the seat, hands on the knees or on a wheel.
    public static void Sit(Transform friend, Vector3 seat, bool isDriving)
    {
        friend.localPosition = seat - Vector3.up * (Limb(friend, "Body").localPosition.y - 0.06f);
        foreach (string side in new[] { " L", " R" })
        {
            float inward = side == " L" ? 1f : -1f;
            Limb(friend, "Upper leg" + side).localRotation = Quaternion.Euler(-84f, 0f, 0f);
            Limb(friend, "Lower leg" + side).localRotation = Quaternion.Euler(86f, 0f, 0f);
            Limb(friend, "Upper arm" + side).localRotation = Quaternion.Euler(isDriving ? -52f : -22f, 0f, inward * -4f);
            Limb(friend, "Lower arm" + side).localRotation = Quaternion.Euler(isDriving ? -30f : -50f, 0f, inward * 14f);
        }
    }

    // The eyes: 0 is as they were made, 1 is shut.
    public static void Shut(Transform friend, float much)
    {
        var face = friend.gameObject.AddComponent<Face>();
        face.Find();
        foreach (Transform lid in face.Lids) lid.localRotation = Quaternion.Slerp(lid.localRotation, Quaternion.Euler(78f, 0f, 0f), much);
        Object.DestroyImmediate(face);
    }

    static string ModelOf(Player body) => body.Who == Speaker.Nerd ? "1 The IT nerd" : "2 The big one";

    // A place for one of the players. The seat is seen from its parent, and so is where they stand when they get up.
    public Sitting Seat(int body, Transform parent, Vector3 seat, float turn, Vector3 beside, bool isDriving)
    {
        Player player = Bodies[body];
        var sitting = Point($"Seat of {player.Who}", parent, beside, turn).gameObject.AddComponent<Sitting>();
        Transform model = Put(ModelOf(player), parent, Vector3.zero, turn);
        Sit(model, seat, isDriving);
        Transform head = Limb(model, "Head"), eye = Group("Eye", parent);
        Quaternion ahead = parent.rotation * Quaternion.Euler(0f, turn, 0f);
        eye.SetPositionAndRotation(head.position + ahead * V(0f, 0.16f, 0.09f), ahead);
        (sitting.Player, sitting.View, sitting.Walking) = (player, Partner.View, Partner.Chain.Bodies[body]);
        (sitting.Eye, sitting.Model, sitting.Head) = (eye, model.gameObject, head);
        return sitting;
    }
}
