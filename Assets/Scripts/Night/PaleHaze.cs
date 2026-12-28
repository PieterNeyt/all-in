using UnityEngine;
using UnityEngine.UI;

// What whoever was bitten sees: a dark red edge that breathes with his heart, and with "Gore" on Less a grey one.
public class PaleHaze
{
    const float BeatsPerSecond = 0.75f, HitLasts = 1.6f, Fades = 8f, Full = 0.62f;
    const int Columns = 40;
    static readonly Color Blood = new Color(0.3f, 0.012f, 0.016f), Grey = new Color(0.16f, 0.15f, 0.17f);

    class Edge : MaskableGraphic
    {
        public float Inner = 1f;

        // An oval hole in the middle, soft to the outside.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 half = rectTransform.rect.size / 2f;
            Color32 full = color, half0 = new Color(color.r, color.g, color.b, color.a * 0.4f), none = new Color(color.r, color.g, color.b, 0f);
            for (int i = 0; i <= Columns; i++)
            {
                float angle = i * 2f * Mathf.PI / Columns;
                // Not a clean oval: wet edges are uneven.
                float uneven = 1f + 0.05f * Mathf.Sin(angle * 5f + 1f) + 0.035f * Mathf.Sin(angle * 9f);
                Vector2 way = new Vector2(Mathf.Cos(angle) * half.x, Mathf.Sin(angle) * half.y);
                mesh.AddVert(way * (Inner * uneven), none, Vector4.zero);
                mesh.AddVert(way * (Mathf.Lerp(Inner, 1.45f, 0.45f) * uneven), half0, Vector4.zero);
                mesh.AddVert(way * 1.5f, full, Vector4.zero);
                if (i == 0) continue;
                for (int row = 0; row < 2; row++)
                {
                    int a = i * 3 + row, b = a - 3;
                    mesh.AddTriangle(b, b + 1, a + 1);
                    mesh.AddTriangle(b, a + 1, a);
                }
            }
        }
    }

    Canvas canvas;
    Edge edge;
    float hit = HitLasts, beat;

    public void Hit() => hit = 0f;

    public void Forget()
    {
        if (canvas != null) Object.Destroy(canvas.gameObject);
    }

    // Left: seconds that he is still pale.
    public void Show(float left, float delta)
    {
        hit += delta;
        if (left <= 0f)
        {
            if (canvas != null && canvas.enabled) canvas.enabled = false;
            return;
        }
        if (canvas == null)
        {
            canvas = Paper.Screen("Pale", 2);
            edge = new GameObject("Edge").AddComponent<Edge>();
            edge.transform.SetParent(canvas.transform, false);
            edge.raycastTarget = false;
            (edge.rectTransform.anchorMin, edge.rectTransform.anchorMax, edge.rectTransform.offsetMin, edge.rectTransform.offsetMax) = (Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }
        canvas.enabled = true;
        float much = Mathf.Clamp01(left / Fades), before = beat;
        beat = (beat + delta * BeatsPerSecond) % 1f;
        if (beat < before) Mixer.Here.Play("Heartbeat", Crew.Now.View.transform.position, 0.45f * much);
        // Once strong when the teeth go in, and never faster than a slow heart after that.
        bool isCalm = Settings.CalmCamera.IsOn || Settings.FewFlashes.IsOn;
        float struck = isCalm ? 0f : Mathf.SmoothStep(1f, 0f, hit / HitLasts), pulse = isCalm ? 0.5f : Mathf.Pow(Mathf.Max(0f, Mathf.Sin(beat * Mathf.PI)), 2f);
        Color tint = Settings.Gore.IsOn ? Blood : Grey;
        tint.a = Mathf.Min(1f, much * Full * (0.82f + 0.18f * pulse) + 0.38f * struck);
        edge.color = tint;
        edge.Inner = Mathf.Lerp(0.95f, 0.56f, much) - 0.05f * pulse - 0.28f * struck;
        edge.SetVerticesDirty();
    }
}
