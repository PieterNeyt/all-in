using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Editor: the tasks of the crypt, the drug room and the great hall, for one and for two. Before HookSetup, which looks where nothing stands.
public static class ChoreCSetup
{
    // Where everything stands: in the places of its room, and turned so that it looks into it.
    static readonly (Vector3 at, float turn) Lying = (new Vector3(-3.9f, 0f, -3f), 90f), Patient = (new Vector3(3.9f, 0f, 3f), 270f), Taps = (new Vector3(0.4f, 0f, -4.4f), 0f), Mixing = (new Vector3(-1.9f, 0f, 3.2f), 180f), Lectern = (new Vector3(-0.2f, 0f, 1.7f), 0f);
    // Small candles on the floor of the crypt, where the coffin nails can lie.
    public static readonly Vector3[] NailsAt = { new Vector3(-6.5f, 0f, 1.3f), new Vector3(6.5f, 0f, -1.3f), new Vector3(-3.5f, 0f, 0.55f), new Vector3(3.5f, 0f, -0.55f), new Vector3(0.9f, 0f, -2.7f), new Vector3(-1.2f, 0f, 2.7f) };
    static readonly (Vector3 at, float turn)[] Mourners = { (new Vector3(6.2f, 0f, -5f), -50f), (new Vector3(1.6f, 0f, -1.7f), -60f), (new Vector3(-1.5f, 0f, -1.5f), -110f), (new Vector3(-2.2f, 0f, -0.6f), -140f) },
        Aprons = { (new Vector3(4.6f, 0f, 1f), -90f), (new Vector3(3.2f, 0f, -0.5f), -100f), (new Vector3(1.9f, 0f, -0.9f), 200f), (new Vector3(1f, 0f, 1.9f), -60f) },
        Coats = { (new Vector3(7f, 0f, 6f), 200f), (new Vector3(4f, 0f, 5f), 200f), (new Vector3(2f, 0f, 4.4f), 190f), (new Vector3(-1f, 0f, 3.4f), 180f) };

    public static string Add(House house)
    {
        AddCrypt(house.Rooms[NightRing.Crypt]);
        AddDrugs(house.Rooms[NightRing.Drug]);
        AddHall(house.Rooms[NightRing.Hall]);
        return "6 tasks";
    }

    // ---- What they share

    static Transform Child(string name, Transform parent, Vector3 at, Quaternion? turn = null)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.SetLocalPositionAndRotation(at, turn ?? Quaternion.identity);
        return child;
    }

    static Transform Put(string model, Transform parent, Vector3 at, Quaternion? turn = null)
    {
        Transform thing = CastleSetup.Put(model, parent);
        thing.SetLocalPositionAndRotation(at, turn ?? Quaternion.identity);
        return thing;
    }

    // One child of the room for every task, with its work on it and the place where the part of the bomb comes.
    static T New<T>(Room room, int number, bool isTogether, string name, string words, (Vector3 at, float turn) place, Vector3 drop) where T : Component
    {
        Transform root = Child(name, room.transform, place.at, Quaternion.Euler(0f, place.turn, 0f));
        var chore = root.gameObject.AddComponent<Chore>();
        (chore.Room, chore.IsTogether, chore.Task, chore.Words) = (number, isTogether, Chore.Number(number, isTogether), words);
        chore.Drop = Child("Drop", root, drop);
        return root.gameObject.AddComponent<T>();
    }

    static ChoreLight LightOf(Room room)
    {
        var light = room.GetComponent<ChoreLight>();
        if (light == null) light = room.gameObject.AddComponent<ChoreLight>();
        light.Room = room;
        return light;
    }

    static BoxCollider Touch(string name, Component owner, int number, Transform parent, Vector3 at, Vector3 size)
    {
        Transform place = Child(name, parent, at);
        var box = place.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        var handle = place.gameObject.AddComponent<Handle>();
        (handle.Owner, handle.Number) = (owner, number);
        return box;
    }

    // In "Solid" of the room, so that whoever walks and the hooks know of it.
    static BoxCollider Block(Room room, Transform thing, string name, Vector3 middle, Vector3 size, Quaternion? turn = null)
    {
        Transform solid = room.transform.Find("Solid") ?? room.transform;
        Transform block = new GameObject(name).transform;
        block.SetParent(solid, false);
        block.SetPositionAndRotation(thing.TransformPoint(middle), thing.rotation * (turn ?? Quaternion.identity));
        var box = block.gameObject.AddComponent<BoxCollider>();
        box.size = size;
        return box;
    }

    static Sparks SparksOf(Transform parent, string one, Transform ground, int count, float speed, float lasts, float size)
    {
        Transform place = Child("Sparks", parent, Vector3.zero);
        var sparks = place.gameObject.AddComponent<Sparks>();
        Transform first = Put(one, place, Vector3.zero);
        first.gameObject.SetActive(false);
        (sparks.One, sparks.Ground, sparks.Count, sparks.Speed, sparks.Lasts, sparks.Size) = (first, ground, count, speed, lasts, size);
        return sparks;
    }

    static void Watcher(Room room, int number, string model, (Vector3 at, float turn)[] places)
    {
        Transform thing = Put(model, room.transform, places[0].at, Quaternion.Euler(0f, places[0].turn, 0f));
        var watcher = thing.gameObject.AddComponent<ChoreWatcher>();
        watcher.Tasks = new[] { Chore.Number(number, false), Chore.Number(number, true) };
        Transform all = Child("Places of the " + model, room.transform, Vector3.zero);
        watcher.Places = places.Select((p, i) => Child("Place " + (i + 1), all, p.at, Quaternion.Euler(0f, p.turn, 0f))).ToArray();
    }

    // ---- The crypt

    static void AddCrypt(Room room)
    {
        var lying = New<LyingCoffin>(room, NightRing.Crypt, false, "Chore: the coffin that lies", "Nail the coffin shut", Lying, new Vector3(1.05f, 0f, 0.95f));
        Transform root = lying.transform;
        (lying.Chore, lying.Room, lying.Light, lying.Edge, lying.Rim) = (root.GetComponent<Chore>(), room, LightOf(room), ChoreCoffins.Edge, ChoreCoffins.Rim);
        Put(ChoreCoffins.LyingBox, root, Vector3.zero);
        Put(ChoreCoffins.NailBox, root, new Vector3(-0.1f, 0f, 1.3f), Quaternion.Euler(0f, 24f, 0f));
        lying.Lid = Put(ChoreCoffins.LyingLid, root, Vector3.up * ChoreCoffins.Rim);
        lying.Fingers = Put(ChoreCoffins.Fingers, root, Vector3.zero);
        lying.Fingers.gameObject.SetActive(false);
        // The hammer points away from him, over the lid.
        lying.Spots = ChoreCoffins.LyingNails.Select((p, i) => Child("Nail " + (i + 1), lying.Lid, new Vector3(p.x, ChoreCoffins.LidThick, p.y), Quaternion.LookRotation(Vector3.left * Mathf.Sign(p.x)))).ToArray();
        lying.Nails = lying.Spots.Select(spot => Put(ChoreCoffins.Nail, spot, Vector3.zero)).ToArray();
        foreach (Transform nail in lying.Nails) nail.gameObject.SetActive(false);
        lying.Hammer = Put(ChoreCoffins.Hammer, root, Vector3.zero);
        lying.Hammer.gameObject.SetActive(false);
        lying.NailHandle = Touch("Nail to hit", lying, 0, root, Vector3.zero, new Vector3(0.3f, 0.16f, 0.34f)).transform;
        lying.Lying = NailsAt.Select((at, i) =>
        {
            Transform candle = Put(ChoreDining.Candle, room.transform, at, Quaternion.Euler(0f, i * 71f, 0f)), nail = Put(ChoreCoffins.Nail, candle, new Vector3(0.09f, 0.012f, 0.03f), Quaternion.Euler(0f, 40f, 84f));
            nail.localScale = Vector3.one * 1.5f;
            Touch("Coffin nail", lying, i + 1, nail, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f));
            return nail;
        }).ToArray();
        lying.Sparks = SparksOf(root, "Lock spark", root, 12, 2f, 0.4f, 0.8f);
        Block(room, root, "Nailed coffin", Vector3.up * ChoreCoffins.Rim / 2f, new Vector3(0.72f, ChoreCoffins.Rim, 2.02f));
        AddTooth(room);
        Watcher(room, NightRing.Crypt, ChoreCoffins.Mourner, Mourners);
    }

    static void AddTooth(Room room)
    {
        var work = New<ToothPull>(room, NightRing.Crypt, true, "Chore: the rotten tooth", "Pull the rotten tooth", Patient, new Vector3(0.95f, 0f, 0.9f));
        Transform root = work.transform;
        (work.Chore, work.Room, work.Light) = (root.GetComponent<Chore>(), room, LightOf(room));
        Put(ChoreCoffins.LyingBox, root, Vector3.zero);
        Put(ChoreTooth.Bed, root, Vector3.zero);
        // Of a guest who can walk only his head is needed.
        Transform whole = Put(VampireModel.Name, root, Vector3.zero);
        work.Head = CastleSetup.Named(whole, "Head");
        work.Head.SetParent(root, false);
        work.Head.SetLocalPositionAndRotation(new Vector3(0f, 0.8f, -0.5f), Quaternion.LookRotation(Vector3.up, Vector3.back));
        UnityEngine.Object.DestroyImmediate(whole.gameObject);
        work.Jaw = CastleSetup.Named(work.Head, "Jaw");
        work.Eyes = new[] { "Eye L", "Eye R" }.Select(eye => CastleSetup.Named(work.Head, eye).gameObject).ToArray();
        foreach (GameObject eye in work.Eyes) eye.SetActive(false);
        // Where one of his lower teeth was missing.
        work.Tooth = Put(ChoreTooth.Tooth, work.Jaw, new Vector3(-0.0196f, -0.033f, 0.0644f));
        work.StandAt = new[] { new Vector3(0.72f, 0f, -0.52f), new Vector3(0f, 0f, -1.34f) }.Select(at => Child("Whoever works", root, at)).ToArray();
        work.ToolRest = Child("Pliers rest", root, new Vector3(-0.07f, ChoreTooth.ChestHigh + 0.008f, -0.26f), Quaternion.Euler(0f, 24f, 0f) * Quaternion.Euler(90f, 0f, 0f));
        work.CorkRest = Child("Cork rests", root, new Vector3(0.11f, ChoreTooth.ChestHigh + 0.006f, -0.16f), Quaternion.Euler(0f, 0f, 90f));
        work.CorkIn = Child("Cork between his teeth", work.Head, new Vector3(0.024f, 0.064f, 0.066f), Quaternion.Euler(12f, 0f, 0f));
        work.Tool = Put(ChoreTooth.Pliers, root, Vector3.zero);
        work.Cork = Put(ChoreTooth.Cork, root, Vector3.zero);
        Touch("His mouth", work, ToothPull.Mouth, root, new Vector3(0f, 0.86f, -0.64f), new Vector3(0.24f, 0.2f, 0.3f));
        Touch("The pliers", work, ToothPull.Pliers, root, new Vector3(-0.03f, 0.84f, -0.18f), new Vector3(0.36f, 0.14f, 0.32f));
        Block(room, root, "Bed of the patient", Vector3.up * ChoreCoffins.Rim / 2f, new Vector3(0.72f, ChoreCoffins.Rim, 2.02f));
    }

    // ---- The drug room

    static void AddDrugs(Room room)
    {
        var dizzy = Child("Fumes", room.transform, Vector3.zero).gameObject.AddComponent<ChoreDizzy>();
        var taps = New<BrewTaps>(room, NightRing.Drug, false, "Chore: the taps", "Tap the right brews", Taps, new Vector3(0f, 0f, 1.75f));
        Transform root = taps.transform;
        (taps.Chore, taps.Room, taps.Light, taps.Dizzy, taps.High) = (root.GetComponent<Chore>(), room, LightOf(room), dizzy, ChoreBrews.BottleHigh);
        Put(ChoreBrews.Bench, root, Vector3.zero);
        int[] vats = Enumerable.Range(0, ChoreBrews.Vats).ToArray();
        taps.Places = vats.Select(i => Child("Under tap " + (i + 1), root, new Vector3(ChoreBrews.VatX(i), ChoreBrews.Top, ChoreBrews.TapZ))).ToArray();
        taps.Levers = vats.Select(i => Put(ChoreBrews.Lever, root, new Vector3(ChoreBrews.VatX(i), ChoreBrews.TapHigh, ChoreBrews.TapZ + 0.024f))).ToArray();
        taps.Jets = vats.Select(i => Put(ChoreBrews.Jet(i), root, new Vector3(ChoreBrews.VatX(i), ChoreBrews.SpoutLow - 0.02f, ChoreBrews.TapZ))).ToArray();
        taps.Panes = vats.Select(i => Child("Glass " + (i + 1), root, new Vector3(ChoreBrews.VatX(i), ChoreBrews.PaneHigh, ChoreBrews.VatZ + ChoreBrews.VatWide))).ToArray();
        foreach (Transform jet in taps.Jets) jet.gameObject.SetActive(false);
        taps.Glasses = vats.Select(i => Put(ChoreBrews.Bottle(i), root, Vector3.up * ChoreBrews.Top)).ToArray();
        taps.Fills = vats.Select(i => Put(ChoreBrews.Fill(i), taps.Glasses[i], Vector3.zero)).ToArray();
        Mesh Look(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab").GetComponentInChildren<MeshFilter>(true).sharedMesh;
        int[] pairs = Enumerable.Range(0, ChoreBrews.Pairs).ToArray();
        (taps.Juices, taps.Mixes, taps.Samples) = (vats.Select(i => Look(ChoreBrews.Fill(i))).ToArray(), pairs.Select(i => Look(ChoreBrews.Mix(i))).ToArray(), pairs.Select(i => Look(ChoreBrews.Sample(i))).ToArray());
        taps.Sample = Put(ChoreBrews.Sample(0), root, new Vector3(ChoreBrews.Apart * -0.5f, ChoreBrews.Top, ChoreBrews.TapZ + 0.06f)).GetComponentInChildren<MeshFilter>(true);
        taps.Froths = vats.Select(i => Put(ChoreBrews.Froth(i), taps.Glasses[i], Vector3.zero)).ToArray();
        foreach (Transform glass in taps.Glasses) glass.gameObject.SetActive(false);
        taps.Waiting = Child("The next bottle", root, new Vector3(ChoreBrews.Apart * 0.5f, ChoreBrews.Top, ChoreBrews.TapZ + 0.06f));
        Transform[] Tray(float side) => Enumerable.Range(0, BrewTaps.Bottles).Select(i => Child("Tray", root, new Vector3(side * 1.27f + (i % 2 == 0 ? -0.06f : 0.06f), ChoreBrews.Top + 0.012f, i < 2 ? 0.5f : 0.34f))).ToArray();
        (taps.Empty, taps.Full) = (Tray(1f), Tray(-1f));
        taps.Hand = Put(ChoreBrews.VatHand, taps.Panes[0], Vector3.zero);
        taps.Hand.gameObject.SetActive(false);
        taps.Face = Put(ChoreBrews.Face, root, Vector3.zero);
        taps.Face.gameObject.SetActive(false);
        for (int i = 0; i < ChoreBrews.Vats; i++) Touch("Tap " + (i + 1), taps, i, root, new Vector3(ChoreBrews.VatX(i), 1.08f, ChoreBrews.TapZ + 0.02f), new Vector3(0.36f, 0.66f, 0.2f));
        Block(room, root, "Tap bench", new Vector3(0f, ChoreBrews.Top / 2f, ChoreBrews.Depth / 2f), new Vector3(ChoreBrews.Half * 2f, ChoreBrews.Top, ChoreBrews.Depth));
        Block(room, root, "Vats", new Vector3(0f, 1.3f, 0.24f), new Vector3(2.3f, 1.2f, 0.42f));

        var smell = New<SmellChore>(room, NightRing.Drug, true, "Chore: the bottles", "Smell what is in the bottles", Mixing, new Vector3(1.15f, 0f, 1.1f));
        root = smell.transform;
        (smell.Chore, smell.Room, smell.Light, smell.Dizzy, smell.Mist) = (root.GetComponent<Chore>(), room, LightOf(room), dizzy, RitualBones.Cloud());
        Put(ChoreBrews.Table, root, Vector3.zero);
        int[] bottles = Enumerable.Range(0, SmellChore.Bottles).ToArray(), signs = Enumerable.Range(0, SmellChore.Signs).ToArray();
        smell.Places = bottles.Select(i => Child("Place " + (i + 1), root, ChoreBrews.PlaceAt(i))).ToArray();
        smell.Holes = signs.Select(i => Child("Hole " + (i + 1), root, ChoreBrews.HoleAt(i))).ToArray();
        smell.Glasses = bottles.Select(i => Put(ChoreBrews.Smelled, root, ChoreBrews.PlaceAt(i))).ToArray();
        foreach (int i in bottles) Touch("Bottle " + (i + 1), smell, i, root, ChoreBrews.PlaceAt(i) + Vector3.up * ChoreBrews.SmelledHigh / 2f, new Vector3(0.15f, ChoreBrews.SmelledHigh + 0.04f, 0.13f));
        foreach (int i in signs) Touch("Hole " + (i + 1), smell, SmellChore.Bottles + i, root, ChoreBrews.HoleAt(i) + new Vector3(0f, 0.14f, 0f), new Vector3(0.24f, 0.28f, 0.16f));
        Block(room, root, "Table with bottles", new Vector3(0f, ChoreBrews.TableTop / 2f, 0.34f), new Vector3(1.6f, ChoreBrews.TableTop, 0.68f));
        smell.Visions = new[] { "Skeleton", "Stuffed crow", "Bust of the host", "Golden chair" }.Select(name => Vision(name, root)).ToArray();
        smell.Friends = Enumerable.Range(0, Crew.Most).Select(body =>
        {
            Transform friend = Put(Goods.Of(Goods.BodyOf(body)).Name, root, Vector3.zero);
            friend.GetComponent<BodyLook>().Lie(true);
            friend.gameObject.SetActive(false);
            return friend;
        }).ToArray();

        Transform stand = Put(ChoreBrews.Stand, room.transform, Lectern.at, Quaternion.Euler(0f, Lectern.turn, 0f)), desk = CastleSetup.Named(stand, "Desk");
        Put(ChoreBrews.Cover, desk, new Vector3(0f, ChoreBrews.BookThick + 0.002f, 0f), Quaternion.Euler(0f, 0f, -178f));
        var candle = Child("Candle light", desk, new Vector3(0.24f, 0.2f, -0.12f)).gameObject.AddComponent<Light>();
        (candle.type, candle.range, candle.intensity, candle.color, candle.shadows) = (LightType.Point, 2.2f, 0.5f, new Color(1f, 0.72f, 0.4f), LightShadows.None);
        Block(room, stand, "Lectern", new Vector3(0f, 0.55f, 0f), new Vector3(0.3f, 1.1f, 0.3f));
        smell.NearCard = Put(ChoreBrews.SmellCard, root, ChoreBrews.CardAt).gameObject;
        smell.Cards = new[] { Written(desk, new Vector3(-ChoreBrews.BookWide * 0.52f, ChoreBrews.BookThick + 0.0012f, 0f)), Written(smell.NearCard.transform, Vector3.up * 0.002f) };
        Watcher(room, NightRing.Drug, ChoreBrews.Apron, Aprons);
    }

    // The ink of a card that lies there: its top is away from whoever reads.
    static MeshFilter Written(Transform on, Vector3 at)
    {
        Transform page = Child("Written", on, at, Quaternion.LookRotation(Vector3.down, Vector3.back));
        page.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Model.Clay();
        return page.gameObject.AddComponent<MeshFilter>();
    }

    // Whatever it is, as large as what fits before his eyes, around its own middle.
    static Transform Vision(string model, Transform root)
    {
        const float large = 0.85f;
        Transform holder = Child("Vision of " + model, root, Vector3.zero), thing = Put(model, holder, Vector3.zero);
        Renderer[] all = thing.GetComponentsInChildren<Renderer>();
        Bounds bounds = all[0].bounds;
        foreach (Renderer one in all) bounds.Encapsulate(one.bounds);
        float size = large / Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
        thing.localScale *= size;
        thing.localPosition = -holder.InverseTransformPoint(bounds.center) * size;
        holder.gameObject.SetActive(false);
        return holder;
    }

    // ---- The great hall

    static void AddHall(Room room)
    {
        Transform door = UnityEngine.Object.FindFirstObjectByType<GreatDoor>().transform;
        (Vector3, float) at = (room.transform.InverseTransformPoint(door.position), Mathf.DeltaAngle(room.transform.eulerAngles.y, door.eulerAngles.y));

        var chain = New<ChainChore>(room, NightRing.Hall, false, "Chore: the chain", "Untangle the chain of the front door", at, new Vector3(-1.1f, 0f, 1.9f));
        Transform root = chain.transform, all = Child("Chain", root, Vector3.zero);
        (chain.Chore, chain.Room, chain.Light, chain.All) = (root.GetComponent<Chore>(), room, LightOf(room), all.gameObject);
        (chain.RingA, chain.RingB) = (Put(ChoreSaws.Ring, all, ChoreSaws.ChainA), Put(ChoreSaws.Ring, all, ChoreSaws.ChainB));
        (chain.Knot, chain.Crack) = (Child("Knot", all, ChoreSaws.Knot), Child("Crack", all, ChoreSaws.Crack));
        chain.Links = Enumerable.Range(0, ChainChore.Loops * ChainChore.LoopLinks + 2 * ChainChore.StrandLinks).Select(_ => Put(ChoreSaws.Link, all, ChoreSaws.Knot)).ToArray();
        chain.Handles = Enumerable.Range(0, ChainChore.Loops).Select(i => Touch("Loop " + i, chain, i, all, ChoreSaws.Knot, new Vector3(0.19f, 0.24f, 0.14f)).transform).ToArray();

        var beam = New<BeamChore>(room, NightRing.Hall, true, "Chore: the beam", "Saw the beam of the front door", at, new Vector3(1.25f, 0f, 3.1f));
        root = beam.transform;
        all = Child("Beam", root, Vector3.zero);
        (beam.Chore, beam.Room, beam.Light, beam.All, beam.Deep) = (root.GetComponent<Chore>(), room, LightOf(room), all.gameObject, ChoreSaws.BeamHalf * 2f);
        Put(ChoreSaws.BeamFeet, all, Vector3.zero);
        beam.Upper = Put(ChoreSaws.Upper, all, ChoreSaws.BeamCut, ChoreSaws.BeamTurn);
        beam.Lower = Put(ChoreSaws.Lower, all, ChoreSaws.BeamCut, ChoreSaws.BeamTurn);
        beam.UpperDown = Child("Upper falls", all, new Vector3(2.72f, ChoreSaws.BeamHalf, 1.75f), Quaternion.Euler(0f, 172f, 0f));
        beam.LowerDown = Child("Lower falls", all, new Vector3(2.45f, ChoreSaws.BeamHalf, 1.5f), Quaternion.Euler(0f, 196f, 0f));
        Vector3 onTop = ChoreSaws.BeamCut + ChoreSaws.BeamTurn * Vector3.up * ChoreSaws.BeamHalf;
        beam.Kerf = Put(ChoreSaws.BeamKerf, all, onTop, ChoreSaws.BeamTurn);
        beam.Saw = Put(ChoreSaws.LongSaw, all, onTop + ChoreSaws.BeamTurn * Vector3.up * 0.018f, ChoreSaws.BeamTurn);
        beam.SawLeans = Child("Saw leans", all, new Vector3(2.62f, 0.76f, 0.42f), Quaternion.Euler(0f, 0f, 82f) * Quaternion.Euler(-9f, 0f, 0f));
        beam.Stands = new[] { -1f, 1f }.Select(side => Child("Whoever saws", root, new Vector3(ChoreSaws.BeamCut.x + side * 1.1f, 0f, ChoreSaws.BeamCut.z + 0.18f))).ToArray();
        for (int end = 0; end < 2; end++) Touch("End of the saw", beam, end, beam.Saw, new Vector3((end == 0 ? -1f : 1f) * 0.7f, 0.08f, 0f), new Vector3(0.36f, 0.4f, 0.3f));
        Transform solid = Child("Solid of the beam", all, (ChoreSaws.BeamFoot + ChoreSaws.BeamHead) / 2f, ChoreSaws.BeamTurn);
        var box = solid.gameObject.AddComponent<BoxCollider>();
        box.size = new Vector3(0.17f, 0.17f, (ChoreSaws.BeamHead - ChoreSaws.BeamFoot).magnitude);
        beam.Solid = box;
        beam.Dust = SparksOf(all, ChoreSaws.Chip, root, 40, 0.9f, 0.9f, 1f);
        beam.Dust.transform.SetLocalPositionAndRotation(onTop + new Vector3(0f, 0.01f, 0.02f), Quaternion.LookRotation(new Vector3(0f, -0.2f, 1f)));
        Watcher(room, NightRing.Hall, ChoreSaws.CoatStand, Coats);
    }

    // ---- To make it all again

    [MenuItem("Hotel/Night/Chore models (crypt, drugs, hall)")]
    public static string Models()
    {
        GameObject[] all = ChoreCoffins.All().Concat(ChoreTooth.All()).Concat(ChoreBrews.All()).Concat(ChoreSaws.All()).ToArray();
        return $"{all.Length} models, {all.Sum(Triangles):n0} triangles\n" + string.Join("\n", all.Select(m => $"{m.name}: {Triangles(m):n0}"));
    }

    static int Triangles(GameObject model) => model.GetComponentsInChildren<MeshFilter>(true).Sum(m => (int)(m.sharedMesh.GetIndexCount(0) / 3));
}

