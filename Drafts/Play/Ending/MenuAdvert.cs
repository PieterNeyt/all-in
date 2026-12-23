using UnityEngine;

// What guests wrote about the place, on the signpost of the menu. Before the first ending nobody wrote anything.
public class MenuAdvert : MonoBehaviour
{
    public GameObject Home, Breakfast;

    void Awake()
    {
        Home.SetActive(Endings.Last == Ending.Home);
        Breakfast.SetActive(Endings.Last == Ending.Breakfast);
    }
}
