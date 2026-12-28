using UnityEngine;

// A task that can be tonight's, in the room where it is done. Only what it is; how it is done is for a ChoreWork.
public class Chore : MonoBehaviour
{
    // Room * 2, and one more for the task that takes two.
    public int Task, Room;
    public bool IsTogether;
    // As it stands on the board.
    public string Words;
    // On the floor, where the part for the bomb appears.
    public Transform Drop;

    public static int Number(int room, bool isTogether) => room * 2 + (isTogether ? 1 : 0);
}
