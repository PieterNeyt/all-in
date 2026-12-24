using UnityEngine;

// Three candles above a door. At midnight they burn above the one that leads to the table, and the flames are drawn towards it.
public class CandleShelf : MonoBehaviour
{
    const float Lean = 48f;

    public Transform[] Flames; // 3, each with its origin on the wick

    float seed;

    void Awake() => seed = transform.GetSiblingIndex() * 3.7f + transform.position.x;

    public void Show(bool isWay)
    {
        foreach (Transform flame in Flames) flame.gameObject.SetActive(isWay);
        enabled = isWay;
    }

    void Update()
    {
        for (int i = 0; i < Flames.Length; i++)
        {
            float pull = Mathf.PerlinNoise(Time.time * 2.6f, seed + i);
            Flames[i].localRotation = Quaternion.Euler(-Lean * (0.6f + 0.6f * pull), 0f, 14f * (pull - 0.5f));
            Flames[i].localScale = new Vector3(1f, 1.15f + 0.5f * pull, 1f);
        }
    }

}
