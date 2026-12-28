using UnityEngine;

// A thing on the plank of Gerald, to look at. It is bought in ShopPage.
public class Ware : MonoBehaviour
{
    public Good Good;
    public GameObject Tag;

    public void Show(bool isThere)
    {
        if (gameObject.activeSelf == isThere) return;
        gameObject.SetActive(isThere);
        Tag.SetActive(isThere);
    }
}
