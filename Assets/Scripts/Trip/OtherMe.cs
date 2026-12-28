using UnityEngine;

// You, up on the folded floor. He is put on the floor as it really is, and the shader folds him along with it.
// Everything follows from how far he went, so any moment can be shown.
public class OtherMe
{
    const float Sole = 0.085f, Lifted = 0.4f;

    readonly Transform squeeze;
    readonly Walker walker;
    readonly Face face;
    readonly float leg, arm;

    public Renderer[] Parts { get; }
    // From the floor to his neck.
    public float Tall { get; }

    public OtherMe(GameObject model, Speaker who)
    {
        squeeze = new GameObject("Other me").transform;
        walker = Object.Instantiate(model, squeeze).AddComponent<Walker>();
        walker.Find(who, Walker.Hold.Side);
        face = walker.gameObject.AddComponent<Face>();
        face.Find();
        Parts = squeeze.GetComponentsInChildren<Renderer>();
        leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;
        arm = walker.ArmLength;
        Tall = walker.Head.position.y;
    }

    public void Gone() => Object.DestroyImmediate(squeeze.gameObject);

    public struct Moment
    {
        // Metres past the hinge where he began, and metres he went since. He comes towards the hinge.
        public float From, Went, Across;
        // From 0 to 1: how far he has come out of the floor.
        public float Grown;
        // From 0 to 1: on his feet or on hands and feet, looking at you, reaching for you, mouth open.
        public float Crawls, Looks, Reaches, Opens;
        // How much longer the bend makes him; that is taken off again.
        public float Stretched;
        public Vector3 Eye;
    }

    static float Side(int i) => i == 0 ? -1f : 1f;

    public void Show(TripFolding fold, Moment now)
    {
        Vector3 forward = -fold.Way, right = Vector3.Cross(Vector3.up, forward);
        Vector3 Path(float went) => fold.At(now.From - went, now.Across);
        // Where a foot or a hand stands until it is lifted.
        Vector3 Plant(float half, float stride, float ahead, float high)
        {
            float phase = now.Went / stride + half, n = Mathf.Floor(phase), t = Mathf.Clamp01((phase - n) / Lifted);
            float At(float step) => (step + Lifted + 0.3f - half) * stride + ahead;
            return Vector3.Lerp(Path(At(n - 1f)), Path(At(n)), Mathf.SmoothStep(0f, 1f, t)) + Vector3.up * Mathf.Sin(t * Mathf.PI) * high;
        }

        squeeze.localScale = Vector3.one;
        // Everything is posed at his own size: so you stand as much nearer as he will grow.
        Vector3 eye = Path(now.Went) + (now.Eye - Path(now.Went)) / Mathf.Max(1f, now.Grown);
        Quaternion heading = Quaternion.LookRotation(forward);
        Vector3 place = Path(now.Went);
        squeeze.SetPositionAndRotation(place, heading);
        walker.transform.SetPositionAndRotation(place, heading);

        float down = Mathf.SmoothStep(0f, 1f, now.Crawls), step = leg * 1.3f, creep = leg * 1.05f;
        float wave = now.Went / Mathf.Lerp(step, creep, down) * 2f * Mathf.PI;
        float hips = Mathf.Lerp(leg * 0.97f + Sole, leg * 0.5f, down) + Mathf.Sin(down * Mathf.PI) * leg * -0.12f;
        walker.Body.localPosition = new Vector3(Mathf.Sin(wave) * 0.03f * (1f + down), hips, -0.32f * leg * down);
        walker.Body.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 84f, down), Mathf.Sin(wave) * Mathf.Lerp(4f, 3f, down), Mathf.Cos(wave) * Mathf.Lerp(2f, 9f, down));

        for (int i = 0; i < 2; i++)
        {
            float wide = Mathf.Abs(walker.Legs[i].Upper.localPosition.x) * 1.15f;
            Vector3 stands = Plant(i * 0.5f, step, 0f, 0.1f * leg) + right * Side(i) * wide;
            Vector3 creeps = Plant(i * 0.5f, creep, -0.45f * leg, 0.14f * leg) + right * Side(i) * (wide + 0.33f * leg);
            // On hands and feet the knees and elbows stand out and up, like those of a spider.
            walker.Legs[i].Reach(Vector3.Lerp(stands, creeps, down) + Vector3.up * Sole, Vector3.Lerp(forward, right * Side(i) + Vector3.up * 0.9f, down), forward);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(0f, Side(i) * Mathf.Lerp(7f, 35f, down), 0f);

            float shoulder = Mathf.Abs(walker.Arms[i].Upper.localPosition.x);
            Vector3 hangs = walker.Hanging(i) + forward * (Mathf.Sin(wave + i * Mathf.PI) * arm * 0.35f);
            Vector3 holds = Plant(0.5f - i * 0.5f, creep, 0.75f * arm + 0.2f * leg, 0.16f * leg) + right * Side(i) * (shoulder + 0.28f * arm) + Vector3.up * 0.05f;
            Vector3 hand = Vector3.Lerp(hangs, holds, down);
            hand = Vector3.Lerp(hand, walker.Arms[i].Upper.position + (eye + right * Side(i) * 0.12f - walker.Arms[i].Upper.position).normalized * arm * 0.98f, now.Reaches);
            walker.Arms[i].Reach(hand, Vector3.Lerp(-forward, right * Side(i) + Vector3.up * 0.8f, down), forward);
            float flat = down * (1f - now.Reaches);
            walker.Arms[i].End.rotation = Quaternion.Slerp(walker.Arms[i].Lower.rotation, heading * Quaternion.Euler(-85f, Side(i) * 20f, 0f), flat);
        }

        // What he sees is folded, he is not: so the way to you is turned back.
        Vector3 at = walker.Head.position;
        Vector3 way = Quaternion.AngleAxis(-fold.TurnAt(fold.Of(at)), fold.Axis) * (eye - fold.Folded(at));
        Quaternion ahead = Quaternion.Slerp(walker.Body.rotation, heading, 0.8f);
        walker.Head.rotation = Quaternion.Slerp(ahead, Quaternion.LookRotation(way, Quaternion.Slerp(Quaternion.identity, ahead, 0.5f) * Vector3.up), now.Looks);
        face.Show(now.Opens, 0f, 0f, Vector2.zero, 0f);
        squeeze.localScale = new Vector3(now.Grown, now.Grown, now.Grown / now.Stretched);
    }
}
