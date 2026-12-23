using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: makes the scene of the cellar and the three tunnels from the finished hall, that brings the players, the screen and the network, and from the rooms.
// Again after every HallScene.Build, and after every RoomMaker.Make of the cellar or the tunnel.
public static class CellarSetup
{
    const string HallPath = "Assets/Scenes/Hall.unity", ScenePath = "Assets/Scenes/Cellar.unity", LinesPath = "Assets/Resources/Parts/cellar.json";
    const int IgnoreRaycast = 2;
    static readonly string[] Kept = { "Night", "Dust", "Look", "Player", "Second player", "Chain", "Partner", "Pause", "Mixer", "Host", "Bangs", "Screen" };
    static readonly string[] Lights = { "Swinging lamp", "Grate" };
    static readonly string[] Sounds = { "Lever pulled", "Book shuts", "Paper rustles", "Pen scratches", "Room cellar", "Corridor draught", "Crate pushed", "Key picked up", "Chain tightens", "Chain clink", "Bolt cutters", "Creak", "Rack wheel", "Cage swings", "Cloth slides", "Blood drip", "Canvas creaks", "Step stone" };
    static readonly string[] Groups = { "morning", "apart", "knew", "asked", "euros", "early", "warm", "tried", "fun", "nearly", "never" };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    [MenuItem("Hotel/Cellar/Rooms")]
    public static string Rooms() => RoomMaker.Make("Cellar", true) + "\n" + RoomMaker.Make("Cellar tunnel", true);

    [MenuItem("Hotel/Cellar/Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Not while the game runs.");
        // Before anything is thrown away.
        if (AssetDatabase.LoadAssetAtPath<TextAsset>(LinesPath) == null) throw new FileNotFoundException($"Put cellar.json at {LinesPath} first.");
        foreach (string group in Groups) Lines.ByGroup("cellar." + group);
        CellarThings.OldBook();
        CellarThings.Advert();
        CellarThings.Drop();
        GeraldModel.Build();
        CellarDress.OfCellar();

        // Over the old one, so that the scene keeps its number.
        var scene = EditorSceneManager.OpenScene(HallPath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        GameObject[] roots = scene.GetRootGameObjects();
        foreach (string name in Kept) if (!roots.Any(r => r.name == name)) throw new InvalidOperationException($"The hall has no {name} any more.");
        GameObject[] kept = roots.Where(r => Kept.Contains(r.name)).ToArray();
        foreach (GameObject root in roots.Except(kept)) Object.DestroyImmediate(root);
        GameObject Root(string name) => kept.First(r => r.name == name);

        var partner = Root("Partner").GetComponent<Partner>();
        if (partner.Bodies[CellarMap.Big].Who != Speaker.Driver || partner.Bodies[CellarMap.Nerd].Who != Speaker.Nerd) throw new InvalidOperationException("The rules count on the big one as the first body and the nerd as the second.");
        foreach (Player body in partner.Bodies) foreach (Friend part in body.GetComponents<Friend>()) Object.DestroyImmediate(part);

        (Fixed castle, Room cellar, Room[] tunnels, Door door) = Lay();
        castle.Eye = partner.View.transform;
        Compare(cellar, tunnels);
        castle.Links = Halls(castle.Links, cellar, tunnels, door);

        Transform main = new GameObject("Cellar").transform;
        var story = main.gameObject.AddComponent<CellarStory>();
        var game = main.gameObject.AddComponent<CellarGame>();
        (story.Game, story.Players, story.Chain, story.WayDoors, story.TunnelDoor) = (game, partner.Bodies.ToList(), partner.Chain, new Door[0], door);
        story.Grate = Point("Grate", main, cellar.Lamps.First(l => l.name == "Grate").transform.position, 0f);
        story.Starts = Starts(main);
        game.Story = story;

        var show = main.gameObject.AddComponent<CellarShow>();
        (show.Game, show.Story) = (game, story);
        AddHost(Root("Host"), story, show);
        AddCell(cellar, game, show);
        AddBook(cellar, game, show);
        show.Gerald = AddGerald(main);
        AddTunnels(main, tunnels, game);
        AddWords(cellar, tunnels);

        var walls = main.gameObject.AddComponent<CellarWalls>();
        walls.Parts = tunnels.Prepend(cellar).SelectMany(r => r.transform.Find("Shell").GetComponentsInChildren<Transform>()).Where(t => t.name.StartsWith("Breath ")).ToArray();
        if (walls.Parts.Length < 4) throw new InvalidOperationException("The walls do not breathe.");
        foreach (Transform part in walls.Parts) Loosen(part);

        var hands = main.gameObject.AddComponent<CellarHands>();
        (hands.Game, hands.Own) = (game, partner.Chain.Bodies);
        hands.Shade = Point("Shade", show.Lamp, show.Lamp.position + Vector3.down * 1.5f, 0f);

        AddScreen(Root("Screen"), story, game);
        NetStage stage = NetSetup.AddStage(partner, new[] { door }, new (Gait, Behaviour)[0], null);
        stage.Story = story;
        // For a guest NetStage switches the thoughts of the friends off. Nobody is here, so it gets a head that never wakes up.
        var nobody = new GameObject("No friends");
        nobody.SetActive(false);
        stage.Cast = nobody.AddComponent<NpcCast>();

        for (int i = 0; i < 2; i++)
        {
            Transform spot = Spot(cellar, i == CellarMap.Big ? "Wake big one" : "Wake nerd");
            StorySetup.Check(spot);
            partner.Bodies[i].transform.SetPositionAndRotation(spot.position + Vector3.up * 0.03f, spot.rotation);
        }
        Check(story, Root("Mixer").GetComponent<Mixer>());
        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException($"Could not save {ScenePath}.");
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
    }

    // ---- The rooms

    static (Fixed, Room, Room[], Door) Lay()
    {
        Room cellar = StorySetup.Load("Cellar");
        Room[] tunnels = Enumerable.Range(1, CellarMap.Tunnels).Select(i =>
        {
            Room tunnel = StorySetup.Load("Cellar tunnel");
            tunnel.name = tunnel.Name = $"Cellar tunnel {i}";
            return tunnel;
        }).ToArray();
        // The leaf goes into the cellar: the tunnel begins with a narrow arch.
        Door door = StorySetup.NewDoor("Door to the tunnels", new Vector2(2.4f, 3f), 0f);
        var castle = new GameObject("Castle").AddComponent<Fixed>();
        castle.First = cellar;
        castle.Links = tunnels.Select((t, i) => i == 0 ? StorySetup.Link(cellar, "Next", t, "Previous", door) : StorySetup.Link(tunnels[i - 1], "Next", t, "Previous", null)).ToArray();
        castle.Place();
        StorySetup.Hang(door, StorySetup.Leaf(cellar, "Next"));
        door.Now.IsLocked = true;
        for (int i = 0; i < tunnels.Length; i++)
        {
            StorySetup.Leaf(tunnels[i], "Previous").gameObject.SetActive(false);
            if (i < tunnels.Length - 1) StorySetup.Leaf(tunnels[i], "Next").gameObject.SetActive(false);
        }
        Shut(cellar.At("Previous"), "Locked.");
        // Both or nobody.
        Shut(tunnels[tunnels.Length - 1].At("Next"), "Not alone.");
        return (castle, cellar, tunnels, door);
    }

    static void Shut(Transform port, string answer)
    {
        var shut = Box("Shut door", port, V(0f, 1.9f, -0.25f), V(3f, 3.8f, 0.4f)).gameObject.AddComponent<ShutDoor>();
        shut.Answer = answer;
        shut.Sound = shut.gameObject.AddComponent<AudioSource>();
        (shut.Sound.playOnAwake, shut.Sound.spatialBlend, shut.Sound.dopplerLevel, shut.Sound.minDistance, shut.Sound.maxDistance) = (false, 1f, 0f, 1.5f, 25f);
        shut.Sound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Door handle.wav");
        if (shut.Sound.clip == null) throw new FileNotFoundException("There is no sound Door handle.");
    }

    // A tunnel has bends, and a sound has to come from around the right one. So for the ears it is four rooms, with openings in between.
    static Fixed.Link[] Halls(Fixed.Link[] links, Room cellar, Room[] tunnels, Door door)
    {
        var all = new List<Fixed.Link> { links[0] };
        Room last = null;
        for (int i = 0; i < tunnels.Length; i++)
        {
            Room tunnel = tunnels[i];
            Room Part(string name, float x0, float x1, float z0, float z1)
            {
                var room = new GameObject(name).AddComponent<Room>();
                room.transform.SetParent(tunnel.transform, false);
                (room.Name, room.Lamps, room.Things, room.Bounds) = ($"{tunnel.Name} {name.ToLowerInvariant()}", new Light[0], room.transform, Space(x0, x1, z0, z1));
                return room;
            }
            void Open(Room a, Room b, float x, float z, float turn)
            {
                var port = new GameObject("To " + b.name).transform;
                port.SetParent(a.transform, false);
                port.SetLocalPositionAndRotation(V(x, 0f, z), Quaternion.Euler(0f, turn, 0f));
                a.Ports = (a.Ports ?? new Room.Port[0]).Append(new Room.Port { Name = port.name, At = port }).ToArray();
                all.Add(StorySetup.Link(a, port.name, b, "", null));
            }
            Room left = Part("Left", -10.7f, CellarMap.MouthX - 0.1f, -1.2f, 1.6f), right = Part("Right", 5.6f, 10.7f, -1.4f, 1.5f), cold = Part("Cold", 6.6f, 10.7f, 1.5f, 6f);
            tunnel.Bounds = Space(CellarMap.MouthX - 0.1f, 5.6f, -6f, 1.6f);
            if (last != null) all.Add(StorySetup.Link(last, "Next", tunnel, "Previous", null));
            Open(tunnel, left, CellarMap.MouthX, CellarMap.MiddleZ, -90f);
            Open(tunnel, right, 5.4f, CellarMap.MiddleZ, 90f);
            Open(right, cold, CellarMap.OutX, 1.6f, 0f);
            left.Ports = new Room.Port[0];
            cold.Ports = new[] { new Room.Port { Name = "Next", At = tunnel.At("Next") } };
            last = cold;
        }
        return all.ToArray();
    }

    static Bounds Space(float x0, float x1, float z0, float z1)
    {
        var space = new Bounds();
        space.SetMinMax(V(x0, -0.5f, z0), V(x1, 4.5f, z1));
        return space;
    }

    // ---- The cell and the vault

    static void AddHost(GameObject host, CellarStory story, CellarShow show)
    {
        host.GetComponent<Gait>().enabled = false;
        foreach (Renderer part in host.GetComponentsInChildren<Renderer>(true)) part.enabled = false;
        (story.HostBody, show.Host, show.HostVoice) = (host.transform, host.transform, host.GetComponentInChildren<Voice>(true).transform);
    }

    static void AddCell(Room cellar, CellarGame game, CellarShow show)
    {
        Transform shell = cellar.transform.Find("Shell"), solid = cellar.transform.Find("Solid");
        Transform Loose(string name) => Loosen(Named(shell, name));
        (show.Crate, show.Tongs, show.CellDoor, show.Lever, show.Lamp) = (Loose("Crate"), Loose("Cutters"), Loose("Cell door"), Loose("Lever"), Loose("Lamp"));
        show.TongsArm = Named(show.Tongs, "Cutters arm");

        show.CrateBox = solid.Find("Crate");
        Touch(show.CrateBox.gameObject, CellarUse.Crate, game);
        // Its lowest side is just out of reach for the big one on the crate, and for the nerd on the floor.
        show.HookSolid = Hold("Around the tongs", cellar.transform, V(-7.25f, 2.99f, -6.3f), V(1f, 0.38f, 0.35f), CellarUse.Tongs, game);
        show.SqueezeSolid = Hold("Around the tongs on the crate", cellar.transform, V(CellarMap.CrateTo, CellarMap.CrateHigh + 0.11f, CellarMap.CrateZ), V(0.92f, 0.22f, 0.64f), CellarUse.Squeeze, game);
        show.SqueezeSolid.enabled = false;
        show.GapSolid = Box("The chain does not fit", cellar.transform, V(CellarMap.Places[CellarMap.GapIn].x, 1.1f, -2.85f), V(0.6f, 2.2f, 0.1f));
        Box("Leaf", show.CellDoor, V(-0.55f, 1.1f, 0f), V(1.1f, 2.2f, 0.08f));
        Box("Leaf", Named(shell, "Second door"), V(-0.55f, 1.1f, 0f), V(1.1f, 2.2f, 0.08f));
        Hold("Around the lever", cellar.transform, Spot(cellar, "Lever").position, V(0.35f, 0.9f, 0.4f), CellarUse.Lever, game);

        Transform suitcase = Named(cellar.Things, "Cellar suitcase");
        (show.CaseLid, show.Padlock) = (Loosen(Named(suitcase, "Lid")), Loosen(Named(suitcase, "Padlock")));
        Touch(Box("Case", suitcase, V(0f, 0.1f, 0f), V(0.66f, 0.2f, 0.46f)).gameObject, CellarUse.Case, game);

        show.LampLight = cellar.Lamps.First(l => l.name == Lights[0]);
        if (cellar.GetComponentsInChildren<Flicker>().Any(f => f.Lamp == show.LampLight)) throw new InvalidOperationException("A candle flickers with the lamp that swings.");
        show.LampLight.transform.SetParent(show.Lamp, true);
        Touch(Box("Shade", show.Lamp, V(0f, -1.42f, 0f), V(0.6f, 0.5f, 0.6f)).gameObject, CellarUse.Lamp, game);
        string[] shadows = cellar.Lamps.Where(l => l.shadows != LightShadows.None).Select(l => l.name).ToArray();
        if (shadows.Except(Lights).Any()) throw new InvalidOperationException($"More lamps with a shadow than two: {string.Join(", ", shadows)}.");

        show.Drop = Put("Cellar drop", cellar.transform, V(CellarMap.CrateTo, 3f, CellarMap.CrateZ), Quaternion.identity);
        Dress("Cellar dress", cellar.transform);
        // Beside every way of the rules, and high enough that nobody climbs on it.
        Box("Luggage", cellar.transform, V(2.05f, 0.6f, -2.25f), V(2.2f, 1.2f, 0.6f));
    }

    static void Dress(string name, Transform room)
    {
        Transform dress = Put(name, room, Vector3.zero, Quaternion.identity);
        foreach (Transform place in dress.GetComponentsInChildren<Transform>().Where(t => t.name == "Skull place").ToArray()) Put("Skull", place, Vector3.zero, Quaternion.identity);
    }

    static void AddBook(Room cellar, CellarGame game, CellarShow show)
    {
        Transform lectern = Named(cellar.Things, "Cellar lectern"), book = Put("Old guest book", Named(lectern, "Book place"), Vector3.zero, Quaternion.identity);
        show.BookLeft = Loosen(Named(book, "Left"));
        show.Pages = book.gameObject.AddComponent<CellarBook>();
        (show.Pages.LeftPage, show.Pages.RightPage, show.Pages.Clay) = (Named(book, "Left page"), Named(book, "Right page"), Model.Clay());
        game.Book = book;
        Touch(Box("Pages", book, V(0f, 0f, -0.02f), V(0.52f, 0.36f, 0.07f)).gameObject, CellarUse.Book, game);
        // Lies on top of the page.
        Touch(Box("Around the pen", book, Named(book, "Pen").localPosition + V(0f, 0f, -0.07f), V(0.22f, 0.12f, 0.07f)).gameObject, CellarUse.Pen, game);
    }

    static void AddWords(Room cellar, Room[] tunnels)
    {
        Transform suitcase = Named(cellar.Things, "Cellar suitcase"), advert = Put("Castle advert", Named(Named(cellar.Things, "Cellar lectern"), "Advert place"), Vector3.zero, Quaternion.identity);
        Write(Named(advert, "Words"), "COZY CASTLE.\nNineteen, for one night.", 0.0033f, 0.33f, true);
        string[] sandwiches = { "Otto\ndouble", "Pip\nno crusts", "Desmond", "Barnaby\nextra egg" };
        for (int i = 0; i < 4; i++) Write(Named(suitcase, $"Name {i + 1}"), sandwiches[i], 0.0019f, 0.118f, false);
        foreach (Room tunnel in tunnels)
        {
            Transform table = Named(tunnel.Things, "Cellar table");
            Write(Named(Named(table, "Card 1"), "Name"), "Desmond", 0.0023f, 0.098f, true);
            Write(Named(Named(table, "Card 2"), "Name"), "Otto", 0.0023f, 0.098f, true);
            Write(Named(tunnel.transform.Find("Shell"), "Left words"), "Breakfast", 0.0125f, 0.8f, true);
        }
    }

    static void Write(Transform on, string words, float size, float wide, bool isOfHost)
    {
        var text = on.gameObject.AddComponent<CellarWords>();
        (text.Words, text.Size, text.Wide, text.IsOfHost, text.Clay) = (words, size, wide, isOfHost, Model.Clay());
    }

    // ---- The tunnels

    static void AddTunnels(Transform main, Room[] tunnels, CellarGame game)
    {
        var local = main.gameObject.AddComponent<CellarTunnels>();
        local.Game = game;
        local.Warm = Lamp("Light at the table", main, CellarMap.World(0, V(-9f, 1.45f, CellarMap.MiddleZ)), new Color(1f, 0.62f, 0.3f), 6f, 2.6f);
        // Fresh air has a colour as well, and most of it at the last door.
        Room last = tunnels[tunnels.Length - 1];
        Lamp("Nearly morning", last.transform, CellarMap.World(tunnels.Length - 1, V(CellarMap.OutX, 2.5f, 4.9f)), new Color(0.62f, 0.76f, 0.88f), 5.5f, 1.5f);
        // Each tunnel has its own landmark and its own colour, so that you know how far you are.
        for (int i = 0; i < tunnels.Length; i++)
        {
            Dress("Cellar tunnel dress " + (i + 1), tunnels[i].transform);
            foreach ((string hex, Vector3 at, float range, float power) in CellarDress.Lamps[i])
            {
                ColorUtility.TryParseHtmlString(hex, out Color color);
                tunnels[i].Lamps = tunnels[i].Lamps.Append(Lamp("Landmark", tunnels[i].transform, CellarMap.World(i, at), color, range, power)).ToArray();
            }
        }
        local.Drafts = Enumerable.Range(0, tunnels.Length).Select(i => Point("Draught", tunnels[i].transform, CellarMap.World(i, V(CellarMap.OutX, 1.4f, 5f)), 0f)).ToArray();
    }

    static Light Lamp(string name, Transform parent, Vector3 place, Color color, float range, float power)
    {
        var lamp = Point(name, parent, place, 0f).gameObject.AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.intensity, lamp.shadows) = (LightType.Point, color, range, power, LightShadows.None);
        return lamp;
    }

    static Gerald AddGerald(Transform parent)
    {
        Transform body = Put("Gerald", parent, Vector3.zero, Quaternion.identity);
        foreach (Transform part in body.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = IgnoreRaycast;
        var gerald = body.gameObject.AddComponent<Gerald>();
        Transform[] Pair(string name) => new[] { Named(body, name + " L"), Named(body, name + " R") };
        (gerald.Body, gerald.Head, gerald.StickEnd, gerald.Wings, gerald.Lids) = (Named(body, "Body"), Named(body, "Head"), Named(body, "Stick end"), Pair("Wing"), Pair("Lid"));
        (gerald.UpperArms, gerald.LowerArms, gerald.UpperLegs, gerald.LowerLegs) = (Pair("Upper arm"), Pair("Lower arm"), Pair("Upper leg"), Pair("Lower leg"));
        gerald.Fans = new[] { "L", "R" }.SelectMany(side => Enumerable.Range(1, 3).Select(i => Named(body, $"Fan {side} {i}"))).ToArray();
        gerald.Parts = body.GetComponentsInChildren<Renderer>(true);

        var face = body.gameObject.AddComponent<Face>();
        face.Find();
        var mouth = new GameObject("Voice");
        mouth.transform.SetParent(gerald.Head, false);
        var voice = mouth.AddComponent<Voice>();
        var source = mouth.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.dopplerLevel, source.minDistance, source.maxDistance) = (false, 1f, 0f, 1.5f, 25f);
        (voice.Who, voice.Face, voice.Source) = (Speaker.Gerald, face, source);
        return gerald;
    }

    // ---- The rest

    static void AddScreen(GameObject screen, CellarStory story, CellarGame game)
    {
        var old = screen.GetComponent<Arrive>();
        var arrive = screen.AddComponent<CellarArrive>();
        (arrive.Player, arrive.Black, arrive.Story, arrive.Game) = (old.Player, old.Black, story, game);
        old.Keys.text = "";
        Object.DestroyImmediate(old);
        var stage = screen.GetComponent<Stage>();
        (stage.Story, stage.Room) = (story, new AudioSource[0]);
    }

    // One for every step. The second player stands 1.1 m to the right.
    static Transform[] Starts(Transform parent)
    {
        Transform cell = Point("Start cell", parent, V(-8f, 0f, -4.4f), 0f), vault = Point("Start vault", parent, V(-6.2f, 0f, -0.2f), 90f);
        Transform[] tunnels = Enumerable.Range(0, CellarMap.Tunnels).Select(i => Point($"Start tunnel {i + 1}", parent, CellarMap.World(i, V(CellarMap.InX - 0.55f, 0f, -2.6f)), CellarMap.Turned)).ToArray();
        return new[] { cell, cell, cell, vault }.Concat(tunnels).ToArray();
    }

    static Transform Named(Transform parent, string name) => parent.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t != parent && t.name == name) ?? throw new InvalidOperationException($"{parent.name} has no {name}.");

    static Transform Spot(Room room, string name) => Named(room.transform.Find("Spots"), name);

    static Transform Loosen(Transform item)
    {
        foreach (Transform part in item.GetComponentsInChildren<Transform>(true)) part.gameObject.isStatic = false;
        return item;
    }

    static Transform Point(string name, Transform parent, Vector3 place, float turn)
    {
        Transform point = new GameObject(name).transform;
        point.SetParent(parent, false);
        point.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return point;
    }

    static Transform Put(string name, Transform parent, Vector3 place, Quaternion turn)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {name}.");
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, turn);
        return Loosen(item);
    }

    static BoxCollider Box(string name, Transform parent, Vector3 middle, Vector3 size)
    {
        var box = new GameObject(name).AddComponent<BoxCollider>();
        box.transform.SetParent(parent, false);
        (box.center, box.size) = (middle, size);
        return box;
    }

    static BoxCollider Hold(string name, Transform parent, Vector3 middle, Vector3 size, CellarUse use, CellarGame game)
    {
        BoxCollider box = Box(name, parent, middle, size);
        Touch(box.gameObject, use, game);
        return box;
    }

    static void Touch(GameObject on, CellarUse use, CellarGame game)
    {
        var thing = on.AddComponent<CellarThing>();
        (thing.What, thing.Game) = (use, game);
    }

    // ---- Better now than halfway through the game

    static void Compare(Room cellar, Room[] tunnels)
    {
        void Same(string what, Vector3 is_, Vector3 said, float most)
        {
            if (CellarMap.Flat(is_, said) > most) throw new InvalidOperationException($"{what} is at {is_}, the rules say {said}.");
        }
        Same("The cellar", cellar.transform.position, Vector3.zero, 0.001f);
        for (int i = 0; i < tunnels.Length; i++)
        {
            Same($"Tunnel {i + 1}", tunnels[i].transform.position, CellarMap.Origin(i), 0.02f);
            Same($"The junction of tunnel {i + 1}", Spot(tunnels[i], "Junction").position, CellarMap.World(i, V(CellarMap.InX, 0f, CellarMap.MiddleZ)), 0.05f);
            Same($"The mouth of tunnel {i + 1}", Spot(tunnels[i], "Mouth").position, CellarMap.World(i, V(CellarMap.MouthX, 0f, CellarMap.MiddleZ)), 0.05f);
            Same($"The way out of tunnel {i + 1}", Spot(tunnels[i], "Way out").position, CellarMap.World(i, V(CellarMap.OutX, 0f, 4.9f)), 0.05f);
        }
        if (Mathf.Abs(CellarMap.Back % CellarTunnel.Piece) > 0.001f) throw new InvalidOperationException("Whoever turns around on the left is not put back a whole number of pieces.");
        Same("The crate", Spot(cellar, "Crate from").position, V(CellarMap.CrateFrom, 0f, CellarMap.CrateZ), 0.02f);
        Same("The place of the crate", Spot(cellar, "Crate to").position, V(CellarMap.CrateTo, 0f, CellarMap.CrateZ), 0.02f);
        Same("The gap", Spot(cellar, "Gap").position, V(CellarMap.Places[CellarMap.GapIn].x, 0f, -2.85f), 0.03f);
        Same("The second gap", Spot(cellar, "Second gap").position, V(CellarMap.Places[CellarMap.SecondIn].x, 0f, -2.85f), 0.03f);
        Same("The reader", Spot(cellar, "Reader").position, CellarMap.Places[CellarMap.Reader], 0.2f);
        Same("The lever", Spot(cellar, "Lever").position, CellarMap.Places[CellarMap.Lever], 0.9f);
    }

    static void Check(CellarStory story, Mixer mixer)
    {
        foreach (string sound in Sounds)
            if (!mixer.Clips.Any(c => c.name.TrimEnd(' ', '1', '2', '3', '4', '5', '6') == sound)) throw new FileNotFoundException($"The mixer has no sound {sound}.");
        foreach (Speaker who in new[] { Speaker.Driver, Speaker.Nerd, Speaker.Host, Speaker.Gerald })
            if (Object.FindObjectsByType<Voice>(FindObjectsInactive.Include).Count(v => v.Who == who) != 1) throw new InvalidOperationException($"{who} does not have one voice.");
        foreach (Transform start in story.Starts)
        {
            StorySetup.Check(start);
            Vector3 place = start.position;
            start.position += start.right * 1.1f;
            StorySetup.Check(start);
            start.position = place;
        }
        Physics.SyncTransforms();
        foreach ((int a, int b) in CellarMap.Ways)
        {
            // Open later.
            if (a == CellarMap.GapIn && b == CellarMap.GapOut || a == CellarMap.DoorIn && b == CellarMap.DoorOut) continue;
            Vector3 way = CellarMap.Places[b] - CellarMap.Places[a];
            foreach (RaycastHit hit in Physics.SphereCastAll(CellarMap.Places[a] + Vector3.up, 0.2f, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController)) throw new InvalidOperationException($"Way {a}-{b} runs into {hit.collider.name}.");
        }
    }
}
