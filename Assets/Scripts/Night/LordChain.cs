using UnityEngine;

// The chain hangs from his wrist and is always a little late. After LordFilm: only then his hand is where it stays.
[DefaultExecutionOrder(60)]
public class LordChain : MonoBehaviour
{
    const float Falls = 26f, Link = 0.105f;

    readonly Vector3[] at = new Vector3[7], before = new Vector3[7];
    Lord he;
    bool isFresh;

    void Awake() => he = GetComponent<Lord>();
    void OnEnable() => isFresh = true;

    void LateUpdate()
    {
        Transform[] links = he.Bones.Chain;
        Transform wrist = links[0].parent;
        Vector3 root = links[0].position;
        float delta = Mathf.Min(Time.deltaTime, 0.05f) * he.Tempo;
        // Another shot of a film: it hangs still there.
        if (isFresh || (at[0] - root).sqrMagnitude > 0.25f) for (int i = 0; i < at.Length; i++) at[i] = before[i] = root + Vector3.down * (Link * i);
        isFresh = false;
        at[0] = root;
        for (int i = 1; i < at.Length; i++)
        {
            Vector3 speed = Vector3.ClampMagnitude(at[i] - before[i], 0.3f);
            before[i] = at[i];
            at[i] += speed * Mathf.Exp(-1.6f * delta) + Vector3.down * (Falls * delta * delta);
        }
        for (int round = 0; round < 5; round++)
            for (int i = 1; i < at.Length; i++)
            {
                Vector3 way = (at[i] - at[i - 1]).normalized * Link - (at[i] - at[i - 1]);
                at[i] += i == 1 ? way : way * 0.5f;
                if (i > 1) at[i - 1] -= way * 0.5f;
                at[i].y = Mathf.Max(at[i].y, he.transform.position.y + 0.02f);
            }
        for (int i = 0; i < links.Length; i++)
        {
            Vector3 way = at[i + 1] - at[i];
            if (way.sqrMagnitude > 1e-6f) links[i].rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(wrist.forward, way), -way);
            if (i > 0) links[i].position = at[i];
        }
    }
}
