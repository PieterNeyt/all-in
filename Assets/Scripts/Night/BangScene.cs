using UnityEngine;
using static FilmTrack;

// The bomb takes the front door along: fire, then smoke, dust and splinters, and behind it the morning. The film around it is LordLeap; the dust still hangs when that is over.
// After whoever sets the view.
[DefaultExecutionOrder(52)]
public class BangScene : MonoBehaviour
{
    // In seconds: the dust that hangs in the light.
    const float Settles = 26f;
    const int Fires = 34, Smokes = 46, Dusts = 40;

    Transform door;
    Puffs fire, smoke, dust;
    float since = Settles;

    static Camera View => Crew.Now.View;

    public void Begin(Transform door)
    {
        (this.door, since) = (door, 0f);
        fire = new Puffs(Fires, new Color(5.5f, 1.9f, 0.45f), 0.25f);
        smoke = new Puffs(Smokes, new Color(0.075f, 0.065f, 0.06f), 0.92f);
        dust = new Puffs(Dusts, new Color(0.5f, 0.38f, 0.24f), 0.22f);
    }

    void OnDestroy() => Forget();

    void Forget()
    {
        fire?.Gone();
        smoke?.Gone();
        dust?.Gone();
        (fire, smoke, dust) = (null, null, null);
    }

    void LateUpdate()
    {
        if (fire == null) return;
        since += Time.deltaTime;
        if (since >= Settles) Forget();
        else if (House.Now.IsPlaced(NightRing.Hall)) Draw();
    }

    // Everything follows from the seconds since the bang. In places of the door: z into the hall.
    void Draw()
    {
        float t = since, few = Settings.FewFlashes.IsOn ? 0.35f : 1f;
        if (t < 1.1f) fire.Draw(View, NightRing.Hall, i =>
        {
            float a = Own(i, 1f), b = Own(i, 2f), c = Own(i, 3f), born = 0.1f * a, own = t - born, goes = 1f - Mathf.Exp(-5f * own);
            Vector3 way = new Vector3((a - 0.5f) * 3.4f, 0.3f + 2.7f * b, 0.2f + 3.6f * c);
            return (door.TransformPoint(BombRun.AtDoor + Vector3.up * 0.5f + way * goes), Mathf.Lerp(0.8f, 3.1f, goes), own < 0f ? 0f : few * Mathf.Clamp01(own * 30f) * Mathf.Exp(-4.6f * own) * Mathf.Lerp(0.5f, 1.2f, c));
        });
        if (t < 9f) smoke.Draw(View, NightRing.Hall, i =>
        {
            float a = Own(i, 5f), b = Own(i, 6f), c = Own(i, 7f), own = t - 0.06f - 0.35f * a, goes = 1f - Mathf.Exp(-2.4f * own);
            // Up along the ceiling, and part of it out through the hole.
            Vector3 way = new Vector3((b - 0.5f) * (3f + 4f * goes), 0.6f + 3.4f * c * goes + 0.22f * own, i % 4 == 0 ? -1f - 2f * goes : (0.5f + 5.5f * a) * goes);
            return (door.TransformPoint(way), Mathf.Lerp(0.9f, 3.6f, goes) + 0.12f * own, own < 0f ? 0f : 0.95f * Mathf.Clamp01(own * 6f) * Mathf.Exp(-0.62f * own));
        });
        if (t > 0.5f) dust.Draw(View, NightRing.Hall, i =>
        {
            float a = Own(i, 8f), b = Own(i, 9f), c = Own(i, 10f), far = 0.3f + 6.5f * c;
            Vector3 way = new Vector3((a - 0.5f) * (3.4f + far * 0.5f) + 0.3f * Mathf.Sin(t * 0.3f + 6f * a), 0.3f + 2.9f * b + 0.15f * Mathf.Sin(t * 0.21f + 6f * c), far);
            return (door.TransformPoint(way), Mathf.Lerp(1.1f, 2.3f, a), 0.5f * Rise(t, 0.5f, 2f) * (1f - Rise(t, 14f, Settles - 14f)) * (1f - c * 0.6f));
        });
    }
}
