using UnityEngine;

// The large plant in the bed of the orangery shuts while somebody stands beside it, so slowly that nobody sees it move. Every computer by itself, and it touches nobody.
public class SlowTrap : MonoBehaviour
{
    // Metres, seconds to shut and to open again, and degrees of a lobe.
    const float Feels = 2.2f, Shuts = 24f, Opens = 70f, Open = 58f, Shut = 5f;

    public Room Room;
    public Transform Left, Right;

    float shut;

    void Update()
    {
        if (!Room.IsShown) return;
        Vector3 to = Crew.Now.Mine.transform.position - transform.position;
        to.y = 0f;
        bool isFelt = to.magnitude < Feels;
        shut = Mathf.MoveTowards(shut, isFelt ? 1f : 0f, Time.deltaTime / (isFelt ? Shuts : Opens));
        float turn = Mathf.Lerp(Open, Shut, Mathf.SmoothStep(0f, 1f, shut));
        Left.localRotation = Quaternion.Euler(0f, 0f, turn);
        Right.localRotation = Quaternion.Euler(0f, 0f, -turn);
    }
}
