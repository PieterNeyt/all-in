using UnityEngine;

// A loose part of the bomb is one of these, by its number, so everybody sees the same.
public class BombPartLook : MonoBehaviour
{
    public GameObject[] Kinds;

    public void Show(int id)
    {
        for (int i = 0; i < Kinds.Length; i++) Kinds[i].SetActive(i == id % Kinds.Length);
    }
}
