using UnityEngine;

// The joints of a marionette, or of her shadow. Its origin is on the floor of her little stage, and her back is to whoever plays her.
public class PuppetFigure : MonoBehaviour
{
    // Head, hands and knees.
    public const int Tied = 5;
    public const float HipHigh = 0.2f;

    public Transform Hip, Head;
    // The left one first, seen from whoever plays her.
    public Transform[] Arms, Legs, Shins, Ties;

    // Of the cross: where that string is tied.
    public static Vector3 On(int tie) => tie == 0 ? Vector3.zero : tie < 3 ? new Vector3(tie == 1 ? -0.17f : 0.17f, 0f, 0f) : new Vector3(tie == 3 ? -0.06f : 0.06f, 0f, -0.12f);

    // Aside and up, both from -1 to 1. Down is how far she has fallen together, and turn is around her own strings.
    public void Pose(Vector2 at, float down, float turn, Vector3? looksAt)
    {
        float low = Mathf.Max(0f, -at.y);
        Hip.localPosition = new Vector3(0.05f * at.x, HipHigh + 0.05f * Mathf.Max(0f, at.y) - 0.075f * low - 0.13f * down, 0f);
        Hip.localRotation = Quaternion.Euler(24f * low + 38f * down, turn, -16f * at.x);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, up = Mathf.Clamp(35f + 75f * at.y + 70f * at.x * side, 0f, 165f) * (1f - down);
            Arms[i].localRotation = Quaternion.Euler(0f, 0f, side * up);
            Legs[i].localRotation = Quaternion.Euler(-62f * low - 80f * down, 0f, side * (4f + 14f * Mathf.Abs(at.x)));
            Shins[i].localRotation = Quaternion.Euler(95f * low + 60f * down, 0f, 0f);
        }
        Quaternion rest = Hip.rotation * Quaternion.Euler(-24f * low + 30f * down, 0f, 10f * at.x);
        Head.rotation = looksAt is Vector3 there ? Quaternion.RotateTowards(rest, Quaternion.LookRotation(there - Head.position, Vector3.up), 70f) : rest;
    }
}
