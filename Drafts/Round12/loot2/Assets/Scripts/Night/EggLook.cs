using UnityEngine;

// The egg gets bigger, until it lies in pieces.
public class EggLook : MonoBehaviour
{
    const float Biggest = 1.35f;

    public GameObject Whole, Pieces;

    // Both are there in the prefab, so that a room can switch off both.
    void Start() => Show(0);

    public void Show(int extra)
    {
        bool isBroken = extra == Quirks.Broken;
        if (Whole.activeSelf == isBroken) Whole.SetActive(!isBroken);
        if (Pieces.activeSelf != isBroken) Pieces.SetActive(isBroken);
        Whole.transform.localScale = Vector3.one * Mathf.Lerp(1f, Biggest, extra / (float)Quirks.MostGrown);
    }
}
