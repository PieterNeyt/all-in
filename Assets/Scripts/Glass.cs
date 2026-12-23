using UnityEngine;

// The glowing glass of a lamp: dark when its lamp is out.
public class Glass : MonoBehaviour
{
    public Light Lamp;

    Renderer glass;
    float full;

    void Awake() => (glass, full) = (GetComponent<Renderer>(), Lamp.intensity);

    void LateUpdate() => glass.enabled = Lamp.intensity > full * 0.08f;
}
