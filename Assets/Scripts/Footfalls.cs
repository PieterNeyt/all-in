using UnityEngine;

// Hears where the feet of a body really land, your own and those of the others. After Gait, before anything else takes the legs.
[DefaultExecutionOrder(1)]
public class Footfalls : MonoBehaviour
{
    // Metres per second and metres of a foot on its way, how much of its speed is left when it lands, and how long a jump and a step keep the feet silent.
    const float Swings = 0.6f, Faster = 1.3f, Least = 0.2f, Lands = 0.25f, AfterAir = 0.2f, AfterStep = 0.1f;

    OwnBody own;
    readonly Vector3[] before = new Vector3[2], from = new Vector3[2];
    readonly float[] fastest = new float[2];
    Vector3 place;
    float silent;
    bool isPlaced;

    public void Begin(OwnBody own) => this.own = own;

    void LateUpdate() => Listen(Time.deltaTime);

    public void Listen(float delta)
    {
        if (delta <= 0f) return;
        Player player = own.Player;
        bool isPut = !isPlaced || (player.transform.position - place).sqrMagnitude > 1f;
        (place, isPlaced) = (player.transform.position, own.Gait.enabled && !IsMoved(player));
        silent = player.InAir ? AfterAir : silent - delta;
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = own.Gait.Walker.Legs[i].End.position, way = at - before[i];
            float speed = new Vector2(way.x, way.z).magnitude / delta;
            before[i] = at;
            if (isPut || !isPlaced) fastest[i] = 0f;
            else if (fastest[i] > 0f)
            {
                fastest[i] = Mathf.Max(fastest[i], speed);
                if (speed > fastest[i] * Lands) continue;
                fastest[i] = 0f;
                if ((at - from[i]).magnitude < Least || silent > 0f) continue;
                silent = AfterStep;
                player.Landed(i);
            }
            else if (speed > Mathf.Max(Swings, player.Speed.magnitude * Faster)) (fastest[i], from[i]) = (speed, at);
        }
    }

    // He sits, or somebody else pulls him along.
    static bool IsMoved(Player player) => player.Seated > 0f || player.IsTied || Hunter.Now != null && Hunter.Now.Drags((int)player.Who);
}
