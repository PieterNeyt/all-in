using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// Editor: makes the things of the dining hall touchable and movable, and puts the rest on the table.
public static class DinnerLay
{
    const float TableHigh = 1f, FifthZ = -8.35f, MealSize = 0.62f;
    // In the order of DinnerShow.MealCovers.
    static readonly int[] MealChairs = { DinnerRules.PlateOfBig, DinnerRules.PlateOfNerd, DinnerRules.SeatOfTourist, DinnerRules.SeatOfBro };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);

    public static void Lay(Transform hall, DinnerTable table, DinnerShow show)
    {
        LayPlaces(hall, table, show);
        LayMeal(hall, table, show);
        LayPuzzle(hall, table, show);
        LayFifth(hall, table, show);
        OpenVents(hall, show);
        show.Helmets = hall.Cast<Transform>().Where(t => t.name.StartsWith("Armour ")).Select(t => In(t, "Head")).ToArray();
        if (show.Helmets.Length != 10) throw new InvalidOperationException($"{show.Helmets.Length} armours in the dining hall, not 10.");
        Loose(show.Helmets);
    }

    static Transform[] Named(Transform hall, string name, int count)
    {
        Transform[] found = hall.Cast<Transform>().Where(t => t.name == name).ToArray();
        return found.Length == count ? found : throw new InvalidOperationException($"The dining hall has {found.Length} times {name}, not {count}.");
    }

    static Transform In(Transform thing, string name)
    {
        Transform found = thing.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        return found != null ? found : throw new InvalidOperationException($"{thing.name} has no {name}.");
    }

    // What moves in the game cannot be one with the room.
    static void Loose(params Transform[] things)
    {
        foreach (Transform part in things.SelectMany(t => t.GetComponentsInChildren<Transform>(true))) part.gameObject.isStatic = false;
    }

    // ---- Sixteen chairs with their sign, and the cards that were always there

    static void LayPlaces(Transform hall, DinnerTable table, DinnerShow show)
    {
        Transform[] chairs = Named(hall, "Dining hall chair", DinnerRules.Chairs), cards = Named(hall, "Name card", DinnerRules.Chairs + 1);
        (table.Chairs, show.LitSigns) = (new Transform[chairs.Length], new GameObject[chairs.Length]);
        for (int i = 0; i < chairs.Length; i++)
        {
            Transform sign = Named(hall, "Dining hall sign " + (i + 1), 1)[0], seat = Empty("Seat " + (i + 1), hall, chairs[i].localPosition, chairs[i].localEulerAngles.y);
            if (Vector3.Distance(chairs[i].position, sign.position) > 0.01f || Mathf.Sign(chairs[i].localPosition.x) != DinnerRules.Side(i)) throw new InvalidOperationException($"Chair {i + 1} is not where its sign is.");
            chairs[i].SetParent(seat, true);
            sign.SetParent(seat, true);
            Transform lit = Put("Dining hall lit sign " + (i + 1), seat, V(0f, 1.25f, -0.455f), 0f);
            // The back of the chair leans.
            lit.localRotation = Quaternion.Euler(-7.3f, 0f, 0f);
            show.LitSigns[i] = lit.gameObject;
            BoxCollider low = seat.gameObject.AddComponent<BoxCollider>(), back = seat.gameObject.AddComponent<BoxCollider>();
            (low.center, low.size) = (V(0f, 0.27f, 0f), V(0.78f, 0.54f, 0.72f));
            (back.center, back.size) = (V(0f, 1.28f, -0.3f), V(0.78f, 1.48f, 0.12f));
            Usable(seat.gameObject, table, DinnerUse.Chair, i);
            table.Chairs[i] = seat;
        }
        table.HostChair = Named(hall, "Dining hall host chair", 1)[0];
        var throne = table.HostChair.gameObject.AddComponent<BoxCollider>();
        (throne.center, throne.size) = (V(0f, 1f, 0f), V(1.24f, 2f, 0.92f));
        Usable(table.HostChair.gameObject, table, DinnerUse.HostChair, 0);
        (show.Chairs, show.PlaceCards, show.HostCard) = (table.Chairs, cards.Take(DinnerRules.Chairs).ToArray(), cards[DinnerRules.Chairs]);
        // He kept a seat, with a name on it.
        Write(cards[DinnerRules.SeatOfBro], "Gym bro", Pen.Host, V(0f, 0.047f, 0.0045f), Quaternion.Euler(21f, 180f, 0f), 0.08f, 0.0019f);
        Loose(table.Chairs);
        Loose(cards);
    }

    // ---- Dinner

    static void LayMeal(Transform hall, DinnerTable table, DinnerShow show)
    {
        Transform[] settings = Named(hall, "Place setting", DinnerRules.Chairs + 1);
        Transform[] meals = MealChairs.Select(chair =>
        {
            Transform meal = Put("Dome", hall, settings[chair].localPosition + V(0f, 0.012f, 0f), settings[chair].localEulerAngles.y);
            meal.localScale = Vector3.one * MealSize;
            Usable(Box("Touch", meal, V(0f, 0.12f, 0f), V(0.55f, 0.24f, 0.55f)).gameObject, table, DinnerUse.Plate, chair);
            return meal;
        }).ToArray();
        show.MealCovers = meals.Select(m => In(m, "Cover")).ToArray();
        show.Meats = meals.Select((m, i) => Put("Dinner meat", m, V(0f, 0.02f, 0f), i * 57f)).ToArray();

        show.HostPlates = Empty("Stacked plates", hall, V(0.62f, TableHigh, 9.55f), 0f);
        for (int i = 0; i < 4; i++)
        {
            Transform plate = Object.Instantiate(In(meals[0], "Plate"), show.HostPlates);
            plate.SetLocalPositionAndRotation(V(0.004f * (i % 2), 0.024f * i, 0f), Quaternion.Euler(0f, i * 40f, 0f));
            plate.localScale = Vector3.one * 0.55f;
        }
        Loose(meals);
        Loose(show.HostPlates);
    }

    // ---- Set the table: lids, cards, chandelier, candles

    static Mesh MeshOf(string model) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab").GetComponentInChildren<MeshFilter>().sharedMesh;

    static void LayPuzzle(Transform hall, DinnerTable table, DinnerShow show)
    {
        show.LidPlates = Named(hall, "Dome", 8).Take(4).ToArray();
        for (int i = 0; i < show.LidPlates.Length; i++) Usable(Box("Touch", show.LidPlates[i], V(0f, 0.15f, 0f), V(0.5f, 0.3f, 0.5f)).gameObject, table, DinnerUse.Lid, i);
        table.Lids = show.LidPlates;
        show.Covers = show.LidPlates.Select(l => In(l, "Cover")).ToArray();
        Transform sleeper = Put("Dome", hall, V(0f, TableHigh, 8.55f), 0f);
        Usable(Box("Touch", sleeper, V(0f, 0.15f, 0f), V(0.5f, 0.3f, 0.5f)).gameObject, table, DinnerUse.Snorer, 0);
        show.Snorer = In(sleeper, "Cover");

        show.Cards = DinnerRules.CardNames.Select((name, i) =>
        {
            Transform card = Put("Dinner guest " + DinnerRules.Pictures[i], hall, V(0f, 1.1f, 0f), 0f);
            Write(card, name, Pen.Host, V(0f, -0.004f, -0.0012f), Quaternion.identity, 0.108f, 0.0016f);
            card.name = name;
            return card;
        }).ToArray();

        Transform[] sticks = Named(hall, "Dining hall candlestick", 3);
        show.Candles = sticks.Select(stick =>
        {
            Transform[] burning = stick.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Candle").ToArray();
            if (burning.Length == 0) throw new InvalidOperationException("The candles of the dining hall do not burn.");
            // A flame can only leave a model that is no prefab any more.
            if (PrefabUtility.IsPartOfPrefabInstance(stick)) PrefabUtility.UnpackPrefabInstance(PrefabUtility.GetOutermostPrefabInstanceRoot(stick), PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform flames = Empty("Flames", stick, Vector3.zero, 0f);
            foreach (Transform flame in burning) flame.SetParent(flames, true);
            return flames;
        }).ToArray();

        Transform chandelier = Named(hall, "Dining hall chandelier", 1)[0];
        // The chain above it, for when it comes down.
        Put("Scare mount", chandelier, Vector3.zero, 0f);
        show.Chandelier = chandelier;
        table.Boards = Enumerable.Range(0, DinnerRules.Plates).Select(i => In(chandelier, "Guest " + (i + 1))).ToArray();
        show.Touches = table.Boards.Select((board, i) =>
        {
            BoxCollider touch = Box("Touch", board, V(0f, -0.27f, 0f), V(0.96f, 0.54f, 0.1f));
            Usable(touch.gameObject, table, DinnerUse.Guest, i);
            return (Collider)touch;
        }).ToArray();
        show.Soot = table.Boards.Select(board => Put("Dinner soot", board, Vector3.zero, 0f).GetComponentInChildren<Renderer>()).ToArray();
        show.SignMeshes = DinnerRules.Signs.Select(sign => MeshOf("Dinner board " + sign)).ToArray();
        // Which one hangs beside which guest is decided every evening.
        show.BoardSigns = table.Boards.Select(board => Put("Dinner board " + DinnerRules.Signs[0], board, Vector3.zero, 0f).GetComponentInChildren<MeshFilter>()).ToArray();
        show.Clock = Empty("Clock", hall, V(0f, 7.6f, -14.2f), 0f);
        Loose(show.LidPlates);
        Loose(show.Cards);
        Loose(sticks);
        Loose(sleeper, chandelier);
    }

    // ---- The fifth place, and what opens it

    static void LayFifth(Transform hall, DinnerTable table, DinnerShow show)
    {
        show.FifthBoard = Put("Dinner fifth place", hall, V(0f, 0.95f, FifthZ), 0f);
        Transform last = Put("Dome", show.FifthBoard, V(0f, 0.02f, 0f), 180f), old = Put("Dinner card", show.FifthBoard, V(-0.36f, 0.05f, -0.1f), 0f);
        show.FifthCover = In(last, "Cover");
        Put("Puzzle photo", last, V(0f, 0.03f, 0f), 180f);
        show.FifthKey = Put("Puzzle key", last, V(0.03f, 0.045f, 0.02f), 50f);
        Usable(Box("Touch", last, V(0f, 0.15f, 0f), V(0.5f, 0.3f, 0.5f)).gameObject, table, DinnerUse.Key, 0);
        Write(old, "One night.", Pen.Faded, V(0f, 0.022f, -0.0012f), Quaternion.identity, 0.108f, 0.0022f);

        show.Board = Named(hall, "Dining hall sideboard", 1)[0];
        var board = show.Board.gameObject.AddComponent<BoxCollider>();
        (board.center, board.size) = (V(0f, 1.14f, 0f), V(2.24f, 2.28f, 0.6f));
        Usable(show.Board.gameObject, table, DinnerUse.Sideboard, 0);
        Transform cord = Named(hall, "Puzzle bell cord", 1)[0];
        show.Cord = In(cord, "Cord");
        Usable(Box("Touch", show.Cord, V(0f, -0.5f, 0.06f), V(0.34f, 1f, 0.26f)).gameObject, table, DinnerUse.Cord, 0);
        Loose(show.FifthBoard, show.Board, cord);
    }

    // Two of them are the ends of one tunnel; the third one goes nowhere.
    static void OpenVents(Transform hall, DinnerShow show)
    {
        Transform[] vents = Named(hall, "Vent", 3);
        show.HiddenVents = vents.Take(2).SelectMany(v => new[] { In(v, "Dark").gameObject, In(v, "Duct").gameObject }).ToArray();
        Loose(vents[0], vents[1]);
        for (int i = 0; i < 2; i++) In(vents[i], "Lid").localRotation *= Quaternion.Euler(0f, -150f, 0f);
        Box("Shut vent", vents[2], Vector3.zero, V(1f, 1f, 0.12f));
    }

    // ---- Small helpers

    public static Transform Put(string name, Transform parent, Vector3 place, float turn)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {name}.");
        Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    static Transform Empty(string name, Transform parent, Vector3 place, float turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    public static BoxCollider Box(string name, Transform parent, Vector3 middle, Vector3 size)
    {
        var box = Empty(name, parent, Vector3.zero, 0f).gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (middle, size);
        return box;
    }

    public static void Usable(GameObject on, DinnerTable table, DinnerUse kind, int which)
    {
        var thing = on.AddComponent<DinnerThing>();
        (thing.Table, thing.Kind, thing.Which) = (table, kind, which);
    }

    // The top of the first line lies at the place; it is read from -z.
    static void Write(Transform on, string words, Pen pen, Vector3 top, Quaternion turn, float wide, float size)
    {
        var ink = new Ink(words.Length);
        ink.Write(pen, words, H(-wide / 2f, 0f), size, wide, true);
        var text = new GameObject("Words");
        text.transform.SetParent(on, false);
        text.transform.SetLocalPositionAndRotation(top, turn);
        text.AddComponent<MeshFilter>().sharedMesh = ink.ToMesh(null);
        var renderer = text.AddComponent<MeshRenderer>();
        (renderer.sharedMaterial, renderer.shadowCastingMode) = (Model.Clay(), ShadowCastingMode.Off);
    }

    // ---- Small models

    public static void MakeModels()
    {
        Paint paper = Paint.Of("#ded6c0", 0.1f), wood = Paint.Of("#6b5a45", 0.12f).With(Pattern.Wood, "#2a2018", 1f), grey = Paint.Of("#6d655f", 0.55f), gravy = Paint.Of("#2e1a10", 0.9f);
        Make("Dinner card", s => s.Box(paper, Vector3.zero, V(0.06f, 0.03f, 0.0009f), 0.0008f, null, 1));
        // The same drawing as on the chandelier, so that nobody has to guess who is meant.
        for (int i = 0; i < DinnerRules.Pictures.Length; i++)
        {
            int guest = DinnerRules.GuestOf[i];
            Make("Dinner guest " + DinnerRules.Pictures[i], s =>
            {
                s.Box(paper, Vector3.zero, V(0.06f, 0.045f, 0.0009f), 0.0008f, null, 1);
                DiningHall.DrawGuest(s, Paint.Of("#2a1712", 0.1f), guest, new Stonework.WallFace(V(0f, 0.02f, -0.001f), Vector3.right, Vector3.back), 0.02f, 0.0013f);
            });
        }
        for (int i = 0; i < DinnerRules.Signs.Length; i++)
        {
            int sign = i;
            Make("Dinner board " + DinnerRules.Signs[i], s => DiningHall.DrawBoardSign(s, sign));
        }
        Make("Dinner meat", s =>
        {
            s.Lathe(gravy, V(0f, 0.002f, 0f), Vector3.up, 26, H(0.17f, 0f), H(0.165f, 0.003f), H(0.15f, 0.005f), H(0f, 0.005f));
            // Three lumps that lie against each other.
            foreach ((Vector3 at, float wide, float high, Vector3 way) in new[] { (V(-0.03f, 0f, 0.02f), 0.085f, 0.075f, V(0.1f, 1f, 0f)), (V(0.06f, 0f, -0.01f), 0.065f, 0.055f, V(-0.2f, 1f, 0.1f)), (V(0f, 0f, -0.06f), 0.055f, 0.045f, V(0f, 1f, -0.3f)) })
                s.Lathe(grey, at, way, 18, H(wide, 0f), H(wide * 1.02f, high * 0.3f), H(wide * 0.86f, high * 0.65f), H(wide * 0.5f, high * 0.93f), H(0f, high));
        });
        Make("Dinner soot", s =>
        {
            foreach (float side in new[] { -1f, 1f }) s.Box(Paint.Of("#0d0b0b", 0.05f), V(0f, -0.27f, side * 0.036f), V(0.45f, 0.25f, 0.006f), 0.005f, null, 1);
        });

        Make("Dinner fifth place", s =>
        {
            s.Box(wood, Vector3.zero, V(0.46f, 0.018f, 0.33f), 0.008f, null, 2);
            foreach (float side in new[] { -0.3f, 0.3f }) s.Box(wood, V(side, -0.035f, 0.35f), V(0.035f, 0.018f, 0.6f), 0.006f, null, 1);
        });
        Make("Dinner red cheeks", s =>
        {
            foreach (float side in new[] { -1f, 1f }) s.Lathe(Paint.Of("#a8332f", 0.2f), V(side * 0.052f, -0.028f, 0.083f), V(side * 0.25f, 0f, 1f), 18, H(0.019f, 0f), H(0.014f, 0.005f), H(0f, 0.007f));
        });
    }

    public static void Make(string name, Action<Sculpt> build)
    {
        var model = new Model(name);
        var sculpt = new Sculpt();
        build(sculpt);
        model.Part("Shape", null, Vector3.zero, sculpt);
        model.Save();
    }
}
