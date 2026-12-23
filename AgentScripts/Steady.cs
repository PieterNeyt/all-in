using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

// Measures the whole opening at 30 frames a second: heads that jump or shiver, feet that slide.
public static class Steady
{
    const float Step = 1f / 30f;

    public static string Measure()
    {
        var opening = Object.FindAnyObjectByType<Opening>();
        var report = new StringBuilder("\n");
        int frames = Mathf.RoundToInt(Plan.Duration / Step);
        for (int i = 0; i < opening.Heads.Length; i++)
        {
            float fastest = 0f, when = 0f, jump = 0f, jumpAt = 0f;
            int turns = 0, seen = 0;
            Quaternion last = default;
            Vector2 spot = default, before = default;
            for (int f = 0; f < frames; f++)
            {
                float at = f * Step;
                opening.Show(at);
                if (f > 0)
                {
                    float speed = Quaternion.Angle(last, opening.Heads[i].localRotation) / Step;
                    if (speed > fastest) (fastest, when) = (speed, at);
                }
                last = opening.Heads[i].localRotation;
                bool isSame = f > 0 && Plan.ShotIndex(at) == Plan.ShotIndex(at - Step);
                Vector3 view = opening.Eye.WorldToViewportPoint(opening.Heads[i].position);
                bool isIn = Plan.ShotAt(at).View == View.Van && view.z > 0f && view.x > 0f && view.x < 1f && view.y > 0f && view.y < 1f;
                var now = new Vector2(view.x * 1920f, view.y * 1080f);
                Vector2 move = now - spot;
                if (isSame && isIn)
                {
                    seen++;
                    if (move.magnitude > jump) (jump, jumpAt) = (move.magnitude, at);
                    if (move.y * before.y < 0f && Mathf.Abs(move.y - before.y) > 1f) turns++;
                }
                before = move;
                spot = now;
            }
            report.AppendLine($"{(Speaker)i}: fastest {fastest:F0} deg/s at {when:F2}; on screen {seen * Step:F0} s, largest step {jump:F1} px at {jumpAt:F2}, {turns / Mathf.Max(0.1f, seen * Step):F1} shivers a second");
        }
        foreach (Walker walker in opening.Walkers)
        {
            float slide = 0f, slideAt = 0f, stretch = 0f, stretchAt = 0f, sink = 0f;
            var last = new Vector3[2];
            for (float at = Plan.Unload; at < Plan.Duration; at += Step)
            {
                opening.Show(at);
                if (!walker.gameObject.activeSelf) continue;
                for (int i = 0; i < 2; i++)
                {
                    Vector3 foot = walker.Legs[i].End.position;
                    float ground = Plan.Tread(foot).y + 0.085f, above = foot.y - ground;
                    bool isSame = Plan.ShotIndex(at) == Plan.ShotIndex(at - Step);
                    float moved = Vector3.ProjectOnPlane(foot - last[i], Vector3.up).magnitude;
                    if (isSame && Mathf.Abs(above) < 0.004f && Mathf.Abs(foot.y - last[i].y) < 0.002f && moved > slide) (slide, slideAt) = (moved, at);
                    sink = Mathf.Min(sink, above);
                    last[i] = foot;
                }
                float arm = Vector3.Distance(walker.Arms[1].End.position, walker.Cases[0].TransformPoint(0f, 0.522f, 0f));
                if (arm > stretch) (stretch, stretchAt) = (arm, at);
            }
            report.AppendLine($"{walker.Who} walking: slides {slide * 100f:F1} cm at {slideAt:F2}, under the ground {-sink * 100f:F1} cm");
        }
        return report.ToString();
    }
}
