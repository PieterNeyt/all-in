using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the tasks of the portrait gallery and the clock room. Called by NightSetup after what stands in the rooms, and before the hooks look for room.
public static class ChoreSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    const int Gallery = 9;
    public static readonly Vector3 MovementAt = new Vector3(0f, 0f, 3.5f), GiantAt = new Vector3(0.15f, 0f, -3.3f);

    // Small portraits that hide nothing, by name and where they hang along z, and how high for the shortest arms: just above the wainscot, also when they hang crooked.
    static readonly (string name, float z, float high)[] Crooked = { ("Portrait gallery nearer 2", -1.32f, 1.53f), ("Portrait gallery painting 4", 1.32f, 1.53f), ("Portrait gallery painting 2", -4.72f, 1.75f), ("Portrait gallery painting 3", -3.92f, 1.53f) };

    public static void Add(House house)
    {
        new GameObject("Chore hands").AddComponent<ChoreHands>();
        Portraits(house.Rooms[Gallery]);
        Pose(house.Rooms[Gallery]);
        Midnight(house.Rooms[NightRing.Clock]);
        Wheels(house.Rooms[NightRing.Clock]);
    }

    // For another setup too: a task of a room with its own light, and the place on the floor where the part appears.
    public static T Task<T>(Room room, int number, bool isTogether, string words, Vector3 drop) where T : MonoBehaviour
    {
        Transform own = Place(room.transform, isTogether ? "Chore together" : "Chore alone", Vector3.zero, Quaternion.identity);
        var chore = own.gameObject.AddComponent<Chore>();
        (chore.Task, chore.Room, chore.IsTogether, chore.Words, chore.Drop) = (Chore.Number(number, isTogether), number, isTogether, words, Place(own, "Drop", drop, Quaternion.identity));
        var work = own.gameObject.AddComponent<T>();
        typeof(T).GetField("Chore").SetValue(work, chore);
        typeof(T).GetField("Room").SetValue(work, room);
        return work;
    }

    static ChoreLight Light(Room room)
    {
        if (room.TryGetComponent(out ChoreLight light)) return light;
        light = room.gameObject.AddComponent<ChoreLight>();
        light.Room = room;
        return light;
    }

    // How large it is, along its own axes.
    static Bounds SizeOf(Transform thing)
    {
        Bounds? all = null;
        foreach (MeshFilter part in thing.GetComponentsInChildren<MeshFilter>(true))
            foreach (Vector3 point in part.sharedMesh.vertices)
            {
                Vector3 at = thing.InverseTransformPoint(part.transform.TransformPoint(point));
                Bounds now = all ?? new Bounds(at, Vector3.zero);
                now.Encapsulate(at);
                all = now;
            }
        return all.Value;
    }

    static void Portraits(Room room)
    {
        var work = Task<PortraitsChore>(room, Gallery, false, "Hang three portraits straight", V(2.3f, 0.01f, 0f));
        Transform things = Group(room, "Things");
        work.Portraits = Crooked.Select(c => things.Cast<Transform>().Where(t => t.name == c.name && t.localPosition.y < 2.4f).OrderBy(t => Mathf.Abs(t.localPosition.z - c.z)).First()).ToArray();
        if (work.Portraits.Distinct().Count() != Crooked.Length) throw new InvalidOperationException("Not all different portraits.");
        Transform[] lids = room.GetComponentsInChildren<Stash>(true).Select(s => s.Lid).ToArray();
        (work.Halves, work.Deeps) = (new Vector2[Crooked.Length], new float[Crooked.Length]);
        for (int i = 0; i < Crooked.Length; i++)
        {
            Transform portrait = work.Portraits[i];
            portrait.localPosition = V(portrait.localPosition.x, Crooked[i].high, portrait.localPosition.z);
            if (lids.Contains(portrait)) throw new InvalidOperationException($"{portrait.name} hides something.");
            // One can poke some of them, but not one that has to be hung straight.
            if (portrait.Find("Touch the portrait") is Transform poke) UnityEngine.Object.DestroyImmediate(poke.gameObject);
            Bounds size = SizeOf(portrait);
            work.Halves[i] = new Vector2(Mathf.Min(size.max.x, -size.min.x), -size.min.y);
            work.Deeps[i] = Mathf.Min(size.max.z, 0.06f);
            Touch(Box(portrait, "Touch the frame", V(0f, size.center.y, size.max.z / 2f), V(size.size.x, size.size.y, size.size.z), Quaternion.identity).gameObject, work, i);
        }
        work.Eyes = things.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Eyes" && t.parent.name.StartsWith("Portrait gallery sitter")).ToArray();
        work.Light = Light(room);
    }

    static void Pose(Room room)
    {
        var work = Task<PoseChore>(room, Gallery, true, "One poses in the frame, one paints", V(0.6f, 0.01f, -0.9f));
        Quaternion right = Quaternion.Euler(0f, 90f, 0f), left = Quaternion.Euler(0f, -90f, 0f);
        Transform frame = Put(ChoreModels.PoseFrame, room.transform, V(-3.47f, 0f, -1.98f), right), canvas = Put(ChoreModels.PoseCanvas, room.transform, V(1.9f, 0f, -1.98f), left);
        Transform sketch = work.Sketch = Put(ChoreModels.PoseSketch, room.transform, V(-1.55f, 0f, -2.75f), Quaternion.Euler(0f, -62f, 0f));
        Box(Group(room, "Solid"), "Easel of the pose", V(2.05f, 1f, -1.98f), V(0.55f, 2f, 1.2f), Quaternion.identity);
        (work.PoseAt, work.PaintAt) = (Place(frame, "Stands here", V(0f, 0f, 0.42f), Quaternion.identity), Place(canvas, "Paints here", V(0f, 0f, 0.62f), Quaternion.Euler(0f, 180f, 0f)));
        (work.Picture, work.Brush, work.Doll, work.Light) = (Of(canvas, "Picture"), Of(canvas, "Brush"), Of(frame, "Doll"), Light(room));
        work.Blanks = Enumerable.Range(0, PoseChore.Columns).Select(i => Of(canvas, $"Blank {i}")).ToArray();
        work.Splashes = Enumerable.Range(0, 3).Select(i => Of(canvas, $"Splash {i}").gameObject).ToArray();
        Transform[] Both(Transform of, string name) => Enumerable.Range(0, 2).Select(i => Of(of, $"{name} {i}")).ToArray();
        (work.PaintedArms, work.Goals, work.Lines, work.DollArms) = (Both(canvas, "Painted arm"), Both(sketch, "Goal"), Both(sketch, "Line"), Both(frame, "Doll arm"));
        Touch(Box(frame, "Touch the frame", V(0f, 1.15f, 0.03f), V(1.1f, 2.1f, 0.06f), Quaternion.identity).gameObject, work, PoseChore.Frame);
        Touch(Box(canvas, "Touch the canvas", V(0f, 1.21f, 0.02f), V(1.2f, 1f, 0.06f), Quaternion.identity).gameObject, work, PoseChore.Canvas);
    }

    static void Midnight(Room room)
    {
        var work = Task<MidnightChore>(room, NightRing.Clock, true, "Push the giant hand to midnight", V(1.9f, 0.01f, 2.7f));
        Transform shell = Group(room, "Shell"), movement = Put(ChoreModels.Movement, room.transform, MovementAt, Quaternion.identity);
        // The ground of the demon is made of the boxes in here.
        BoxCollider solid = Box(Group(room, "Solid"), "Clock movement", MovementAt + V(0f, 0.85f, 0.02f), V(1.6f, 1.7f, 0.76f), Quaternion.identity);
        (work.Movement, work.Light, work.Pendulum) = (movement, Light(room), room.GetComponent<NightPendulum>());
        (work.HourHand, work.MinuteHand) = (Of(shell, "Dial hour hand"), Of(shell, "Dial minute hand"));
        (work.LittleHour, work.LittleMinute) = (Of(movement, "Little hour hand"), Of(movement, "Little minute hand"));
        work.Giant = Put(ChoreModels.Giant, room.transform, GiantAt, Quaternion.identity);
        Box(Group(room, "Solid"), "Axle of the giant hand", GiantAt + V(0f, 0.55f, 0f), V(0.24f, 1.1f, 0.24f), Quaternion.identity);
        (work.Wheels, work.Ratios) = (ChoreModels.Cogs.Select(c => Of(movement, c.Name)).ToArray(), ChoreModels.Cogs.Select(c => -c.Ratio).ToArray());
        work.SmallHands = Enumerable.Range(1, ClockRoom.SmallClocks.Length).Select(i => Of(shell, "Small minute hand " + i)).ToArray();
        Touch(Box(work.Pendulum.Pendulum, "Touch the bob", V(0f, -11.7f, 0f), V(1.35f, 1.35f, 0.44f), Quaternion.identity).gameObject, work, MidnightChore.Bob);
        BoxCollider hand = Box(work.Giant, "Touch the hand", V(0f, 0.95f, 0.85f), V(0.16f, 0.4f, 1.3f), Quaternion.identity);
        work.Touches = hand;
        Touch(hand.gameObject, work, MidnightChore.Hand);
    }

    static void Wheels(Room room)
    {
        var work = Task<WheelsChore>(room, NightRing.Clock, false, "Put two wheels back in the clock", V(-1.5f, 0.01f, 2.1f));
        var midnight = room.GetComponentInChildren<MidnightChore>();
        (work.Midnight, work.Movement, work.Light) = (midnight, midnight.Movement, Light(room));
        ChoreModels.Cog[] cogs = ChoreModels.Fallen.Select(f => ChoreModels.Cogs[f.cog]).ToArray();
        (work.Cogs, work.Radii) = (cogs.Select(c => Of(work.Movement, c.Name)).ToArray(), cogs.Select(c => c.Radius).ToArray());
        work.Thick = work.Cogs.Select(c => -SizeOf(c).min.z).ToArray();
        work.Solids = new Collider[cogs.Length];
        for (int i = 0; i < cogs.Length; i++)
        {
            float wide = cogs[i].Radius * 1.8f;
            BoxCollider lying = Box(work.Cogs[i], "Touch the wheel", Vector3.zero, V(wide, wide, 0.12f), Quaternion.identity);
            work.Solids[i] = lying;
            Touch(lying.gameObject, work, i);
            float half = cogs[i].Radius * 1.3f;
            Touch(Box(work.Movement, "Touch the axle", V(cogs[i].At.x, cogs[i].At.y, -0.36f), V(half, half, 0.04f), Quaternion.identity).gameObject, work, cogs.Length + i);
        }
    }
}
