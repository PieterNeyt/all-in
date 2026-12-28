using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static RoomPuzzleSetup;

// What the rooms of the castle have besides their model: floors that sound right, notes, and things that answer when they are touched. No puzzles, and nothing to finish.
public static class RoomScenery
{
    const string Holder = "Scenery";
    // The storey of the library.
    const float Up = 4.7f;

    static readonly List<Curios.Curio> all = new List<Curios.Curio>();
    static Curios curios;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Quaternion Around(float turn) => Quaternion.Euler(0f, turn, 0f);

    public static void Build(IEnumerable<Room> rooms, Transform viewer)
    {
        curios = new GameObject("Curios").AddComponent<Curios>();
        all.Clear();
        foreach (Room room in rooms)
        {
            Transform own = Place(room.transform, Holder, Vector3.zero, Quaternion.identity);
            switch (room.Name)
            {
                case "Library": Library(room, own); break;
                case "BathHouse": Bath(room, own); break;
                case "Clock room": Clock(room, own); break;
                case "Portrait gallery": Gallery(room, own, viewer); break;
                case "Arched corridor": Arched(room, own); break;
                case "Crypt": Crypt(room, own); break;
                case "Laundry corridor": Ground(own, Floor.Water, V(-0.3f, 0.05f, -0.8f), V(1.8f, 0.2f, 3.4f)); break;
                case "Boot corridor": Ground(own, Floor.Carpet, V(0f, 0.05f, 0f), V(1.5f, 0.2f, 12f)); break;
                case "Dungeon corridor": Ground(own, Floor.Water, V(0.3f, 0.05f, -1.7f), V(1.2f, 0.2f, 1.5f)); break;
                case "Jester theatre": Theatre(own); break;
                case "Gambling room": Ground(own, Floor.Carpet, V(0f, 0.05f, 1.2f), V(8f, 0.2f, 6.2f)); break;
                case "Ballroom": Ground(own, Floor.Wood, V(0f, Ballroom.StageHigh + 0.05f, 6f), V(14f, 0.2f, 4f)); break;
                case "Wedding hall":
                    Ground(own, Floor.Carpet, V(0f, 0.05f, -1.6f), V(1.45f, 0.2f, 11f));
                    Ground(own, Floor.Carpet, V(0f, WeddingHall.StepHigh + 0.05f, 4.75f), V(1.4f, 0.2f, 1.5f));
                    break;
                case "Shrinking corridor": Ground(own, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.4f, 0.2f, 13.6f)); break;
            }
        }
        curios.All = all.ToArray();
    }

    static void Add(Component thing, Curios.Curio curio)
    {
        Touch(thing.gameObject, curios, all.Count);
        curio.At = thing.transform;
        all.Add(curio);
    }

    static Curios.Curio Knocks(int answers) => new Curios.Curio { Prompt = "Knock", Sound = "Wood knock", Answers = answers, AnswerPitch = 0.75f };

    static void Library(Room room, Transform own)
    {

        Write(Of(Thing(room, "Library lectern"), "Page"), "Last line", V(0f, 0f, -0.003f), Quaternion.identity, Drawing.Words, Written.Hand.Host, "Two guests come in. They walk to the big book. They read this line. They do not look up.", 0.0062f, 0.8f);
        Note(own, "Rules of the library", Around(180f) * V(-0.6f, Up + 1.62f, 8.02f), Around(180f), new Vector2(0.34f, 0.42f), Written.Hand.Neat, "Rules. 1: No running. 2: No eating. 3: Nobody asks who else is reading.", 0.0031f);
        Note(own, "Late book", Around(90f) * V(1.8f, Up + 1.5f, 8.02f), Around(90f), new Vector2(0.3f, 0.32f), Written.Hand.Round, "I brought the book back late. They kept me instead.", 0.003f);
    }

    static void Bath(Room room, Transform own)
    {
        foreach (RoomPlan.Loud wet in BathHouse.Plan.Louds) Ground(own, Floor.Water, wet.At, wet.Size);
        // Everybody hides in a cubicle, and he knows.
        foreach (HidePlace place in room.GetComponentsInChildren<HidePlace>(true)) if (place.Leaf != null && place.Leaf.name == "Door") place.OneIn = 3;
        string[] wiped = { "Behind you", "Do not turn around", "Still wet" };
        float[] basins = { 1.3f, 2.75f, 4.2f };
        for (int i = 0; i < wiped.Length; i++)
        {
            Vector3 mirror = V(basins[i], 1.62f, -5.5f);
            GameObject words = Write(own, "In the steam", mirror + V(0f, 0f, 0.05f), Around(180f), Drawing.Words, Written.Hand.Faded, wiped[i], 0.006f, 0.42f).gameObject;
            Add(Box(own, "Touch the mirror", mirror + V(0f, 0.05f, 0.06f), V(0.5f, 0.6f, 0.03f), Quaternion.identity), new Curios.Curio { Prompt = "Wipe the mirror", Sound = "Cloth slides", Pitch = 1.3f, Shows = words });
        }

    }

    // In the night.
    public static void Pendulum(Room room)
    {
        Transform shell = Group(room, "Shell");
        ClockRoom.Wheel[] wheels = ClockRoom.Wheels;
        var clock = room.gameObject.AddComponent<NightPendulum>();
        (clock.Room, clock.Pendulum, clock.TurnPerBeat) = (room, Of(shell, "Pendulum"), ClockRoom.TurnPerBeat);
        (clock.Wheels, clock.Starts, clock.Ratios) = (wheels.Select(w => Of(shell, w.Name)).ToArray(), wheels.Select(w => Quaternion.Euler(0f, w.Turn, 0f) * Quaternion.Euler(0f, 0f, w.Phase)).ToArray(), wheels.Select(w => w.Ratio).ToArray());
    }

    static void Theatre(Transform own)
    {
        Ground(own, Floor.Wood, V(0f, JesterTheatre.StageHigh + 0.05f, 5.35f), V(12f, 0.2f, 6.3f));
        Ground(own, Floor.Carpet, V(0f, 0.05f, -4f), V(1.5f, 0.2f, 8.4f));
        // It is turned with its pipes to the door.
        Vector3 axle = TheatreTrades.OrganAt + Around(180f) * TheatreTrades.CrankAt;
        Transform crank = Put(TheatreTrades.Crank, own, axle, Around(180f) * Quaternion.Euler(0f, 0f, -90f));
        Add(Box(own, "Turn the crank", axle + V(-0.1f, -0.05f, 0f), V(0.28f, 0.44f, 0.44f), Quaternion.identity), new Curios.Curio { Prompt = "Turn the crank", Sound = "Music box plays", Pitch = 0.8f, Spins = crank });
        Note(own, "Playbill", V(1.72f, 1.72f, -8.49f), Around(180f), new Vector2(0.4f, 0.52f), Written.Hand.Neat, "TONIGHT. The public plays the public. Doors close when all seats are taken.", 0.0042f);
        Note(own, "House rules", V(-1.68f, 1.7f, -8.49f), Around(180f), new Vector2(0.32f, 0.42f), Written.Hand.Round, "Clap when your hands are lifted. Do not look up.", 0.0038f);
        Note(own, "Tag of the next guest", V(5.45f, 0.846f, -7.72f), Quaternion.Euler(90f, 82f, 0f), new Vector2(0.2f, 0.14f), Written.Hand.Host, "Seat 7. For whoever comes in tonight.", 0.002f);
    }

    static void Clock(Room room, Transform own)
    {
        // Something behind the wall keeps the time as well.
        Add(Box(own, "Listen here", Around(-15f) * V(0f, 1.4f, 6.93f), V(0.7f, 0.9f, 0.08f), Around(-15f)), new Curios.Curio { Prompt = "Listen at the wall", Sound = "Heartbeat", Answers = 4, Pitch = 0.8f, AnswerPitch = 0.8f });
        Note(own, "Minute", Around(-9f) * V(0f, 1.45f, 6.85f), Around(-9f), new Vector2(0.34f, 0.34f), Written.Hand.Faded, "I only sat down for a minute. It is still that minute.", 0.0034f);
        Note(own, "Seven", Around(9f) * V(0f, 4.8f, 6.85f), Around(9f), new Vector2(0.3f, 0.36f), Written.Hand.Neat, "Breakfast is at seven. Seven is when we say so.", 0.0034f);
    }

    static void Gallery(Room room, Transform own, Transform viewer)
    {
        Transform things = Group(room, "Things");
        Transform[] sitters = things.Cast<Transform>().Where(t => t.name.StartsWith("Portrait gallery sitter")).ToArray();
        var eyes = own.gameObject.AddComponent<Onlookers>();
        (eyes.Room, eyes.Viewer, eyes.Eyes) = (room, viewer, sitters.Select(s => Of(s, "Eyes")).ToArray());
        // The ones at eye level, and only a few of them; not one that hides something, for that one turns aside.
        const float tooHigh = 2.3f;
        Transform[] lids = room.GetComponentsInChildren<Stash>(true).Select(s => s.Lid).ToArray();
        foreach (Transform sitter in sitters.Where(s => s.localPosition.y < tooHigh && !lids.Contains(s)).Where((_, i) => i % 5 == 0))
            Add(Box(sitter, "Touch the portrait", V(0f, -0.1f, 0.07f), V(0.8f, 1f, 0.12f), Quaternion.identity), new Curios.Curio { Prompt = "Poke it", Sound = "Breath", Pitch = 1.5f });
        foreach (Transform bench in AllOf(things, "Portrait gallery bench"))
            Add(Box(bench, "Touch the cushion", V(0f, 0.6f, 0f), V(1.2f, 0.12f, 0.45f), Quaternion.identity), new Curios.Curio { Prompt = "Feel the cushion", Says = "Still warm. On one side." });
        Write(Of(Thing(room, "Portrait gallery empty frame"), "Name plate"), "Reserved", V(0f, 0f, 0.014f), Around(180f), Drawing.Words, Written.Hand.Neat, "Reserved", 0.0045f, 0.3f);
        Note(own, "Do not feed", V(3.42f, 1.3f, -3.2f), Around(90f), new Vector2(0.3f, 0.36f), Written.Hand.Neat, "Please do not feed the portraits. They had a guest.", 0.0034f);
        Ground(own, Floor.Carpet, V(0f, 0.05f, 0f), V(2.2f, 0.2f, 20.6f));
    }

    static void Crypt(Room room, Transform own)
    {
        // On the front and the back of the desk, and on the coffin for two.
        foreach (float side in new[] { -1f, 1f }) Write(own, "Service", V(0f, 0.675f, side * 0.512f), Around(side > 0f ? 180f : 0f), Drawing.Words, Written.Hand.Neat, "Ring for service", 0.0052f, 0.62f);
        Write(own, "Double room", V(-6.44f, 1.93f, 4.52f), Around(270f), Drawing.Words, Written.Hand.Neat, "Double room. Shared.", 0.0042f, 0.6f);
        Note(own, "Rules of the dormitory", V(-7.13f, 1.4f, 0.5f), Around(270f), new Vector2(0.34f, 0.44f), Written.Hand.Neat, "Quiet after ten. Do not wake the other guests. If they stop snoring, they heard him first.", 0.0031f);
        Transform things = Group(room, "Things");
        string[] says = { "Five more minutes, says his hand.", "He turns over. He should not be able to.", "Room 4 does not wish to be cleaned." };
        for (int i = 0; i < says.Length; i++)
            Add(Box(Of(things, CryptThings.SleeperName(i + 1)), "Touch the sleeper", V(0f, 0.94f, 0.32f), V(0.22f, 0.24f, 0.26f), Quaternion.identity), new Curios.Curio { Prompt = "Poke him", Says = says[i], Sound = "Breath", Pitch = 0.7f + 0.1f * i });
    }

    static void Arched(Room room, Transform own)
    {
        Ground(own, Floor.Carpet, V(0f, 0.05f, -1.4f), V(1.7f, 0.2f, 13.9f));
        Ground(own, Floor.Water, V(0f, 0.05f, 7.1f), V(2.6f, 0.2f, 3.6f));
        Add(Box(own, "Touch the crack door", V(1.97f, 1.1f, 2.625f), V(0.06f, 1.7f, 0.7f), Quaternion.identity), Knocks(2));
    }
}
