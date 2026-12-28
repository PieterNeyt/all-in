using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// Editor: the board of the tasks where the door between the toilet and Gerald was, and the place of the bomb.
public static class ChoresSetup
{
    const int Port = NightRing.Previous;

    // In the great hall against the right wall, between the dining hall and the clock.
    static readonly Vector3 BasketPlace = new Vector3(12.5f, 0f, 11.9f);
    // Between two lamps.
    static readonly Vector3 BoardPlace = new Vector3(-13.57f, 0f, 11.3f);

    // House counts on a leaf in every doorway, so it stays, but nobody sees or touches it. The board stands where the bricks were.
    public static void TakeDoor(House house)
    {
        int i = System.Array.FindIndex(house.Doors, d => d.Room == NightRing.Bedroom && d.Port == Port);
        foreach (Transform leaf in house.Doors[i].Door.Leaves) leaf.gameObject.SetActive(false);
        Object.DestroyImmediate(house.Doors[i].Bricks);
        Transform board = CastleSetup.Put(TaskBoardModels.Board, house.Rooms[NightRing.Bedroom].At(NightRing.PortName(NightRing.Bedroom, Port)));
        house.Doors[i].Bricks = board.gameObject;
        var solid = board.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new Vector3(0f, 1.7f, -0.64f), new Vector3(2.7f, 3.4f, 0.24f));
    }

    // After BombSetup, whose solid is what one touches.
    public static void Add(House house)
    {
        Room bedroom = house.Rooms[NightRing.Bedroom];
        var chores = new GameObject("Chores").AddComponent<Chores>();

        Transform place = CastleSetup.Named(bedroom, "Bomb place");
        chores.Bomb = place.gameObject.AddComponent<BombPlace>();
        chores.Bomb.Look = place.GetComponent<BombLook>();

        Transform basket = CastleSetup.Put(LostBasketModel.Name, house.Rooms[NightRing.Hall].transform);
        basket.SetLocalPositionAndRotation(BasketPlace, Quaternion.Euler(0f, -90f, 0f));
        basket.gameObject.AddComponent<LostBasket>();
        var side = basket.gameObject.AddComponent<BoxCollider>();
        (side.center, side.size) = (new Vector3(0f, LostBasketModel.High / 2f, 0f), new Vector3(LostBasketModel.Wide, LostBasketModel.High, LostBasketModel.Deep));

        AddBoard(bedroom, CastleSetup.Named(bedroom, TaskBoardModels.Board));
        // The same again in the hall, on the wall beside the bedroom door. There it hangs on bare stone, just before the pilaster.
        Room hall = house.Rooms[NightRing.Hall];
        Transform outside = CastleSetup.Put(TaskBoardModels.Board, hall.transform);
        outside.SetLocalPositionAndRotation(BoardPlace, Quaternion.Euler(0f, -90f, 0f));
        Object.DestroyImmediate(outside.Find("Planks").gameObject);
        AddBoard(hall, outside);
        WallDrawingSetup.Add(bedroom);
    }

    static void AddBoard(Room room, Transform board)
    {
        var look = board.gameObject.AddComponent<TaskBoard>();
        look.Room = room;
        Transform middle = Child("Notes", board, new Vector3(0f, TaskBoardModels.NotesHigh, TaskBoardModels.Front - 0.006f));
        look.Notes = Enumerable.Range(0, Crew.Most).Select(i =>
        {
            Transform note = CastleSetup.Put($"{TaskBoardModels.Note} {i + 1}", middle);
            note.name = $"Note {i + 1}";
            foreach (MeshRenderer part in note.GetComponentsInChildren<MeshRenderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            return note;
        }).ToArray();
        look.Written = look.Notes.Select(n => Writing(n, new Vector3(0f, 0f, -0.013f))).ToArray();
        look.Title = Writing(board, new Vector3(0f, TaskBoardModels.TitleHigh, TaskBoardModels.Front - 0.004f));
        look.Below = Writing(board, new Vector3(0f, TaskBoardModels.BelowHigh, TaskBoardModels.Front - 0.004f));
    }

    static Transform Child(string name, Transform parent, Vector3 at)
    {
        Transform child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = at;
        return child;
    }

    public static MeshFilter Writing(Transform parent, Vector3 at)
    {
        Transform writing = Child("Writing", parent, at);
        var look = writing.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Model.Clay(), ShadowCastingMode.Off);
        return writing.gameObject.AddComponent<MeshFilter>();
    }
}
