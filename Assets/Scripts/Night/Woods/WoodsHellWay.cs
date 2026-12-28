using System;
using UnityEngine;

// The islands that are the way back, what falls out of the sky on them, and what happens to whoever jumps short. When: WoodsChase. What it does to a body, every computer does to its own.
public class WoodsHellWay : WoodsPart
{
    // Seconds that an island takes to go down, and how high above it the next one hangs before it comes.
    const float Sinks = 2.4f, Hangs = 70f, Falls = 0.85f, Lies = 1.3f;

    public Transform[] Slabs;
    public Collider[] Solids;
    // By number of WoodsChase.Strikes: what falls, and the ring on the ground.
    public Transform[] Rocks;
    public Renderer[] Marks;
    public Transform[] Islands;
    public Light Flash;

    static readonly int Mark = Shader.PropertyToID("_Mark");

    // For WoodsSounds: something begins to fall, it came down, an island gives way, somebody fell in.
    public static Action<Vector3> Falling, Struck, Gave, Burned;

    // How much of his own speed whoever plays here has lost, from 0 to 1.
    public static float Slowed { get; private set; }

    float lies;
    Vector3[] islandsAt;
    float[] broken;
    MaterialPropertyBlock block;
    float before, dark;
    int last;

    static Player Mine => Crew.Now.Mine;

    void Awake()
    {
        islandsAt = Array.ConvertAll(Islands, i => i.localPosition);
        (broken, block) = (new float[Slabs.Length], new MaterialPropertyBlock());
        Leave();
    }

    public override void Leave()
    {
        for (int i = 0; i < Slabs.Length; i++)
        {
            (broken[i], Solids[i].enabled) = (0f, true);
            Slabs[i].localPosition = WoodsChase.Slabs[i].At;
            Slabs[i].localRotation = Quaternion.identity;
        }
        for (int i = 0; i < Rocks.Length; i++) Rocks[i].gameObject.SetActive(Marks[i].enabled = false);
        (before, dark, last, lies, Slowed, Flash.enabled) = (0f, 0f, -1, 0f, 0f, false);
    }

    public override void Show(WoodsMoment now)
    {
        if (gameObject.activeSelf != now.SeesHell) gameObject.SetActive(now.SeesHell);
        Float(now);
        if (now.Stage != WoodsStage.Chase) return;
        Slowed = 0f;
        for (int i = 0; i < Slabs.Length; i++) Hold(i, now);
        for (int i = 0; i < Rocks.Length; i++) Fall(i, now);
        if (Woods.IsHunted(Crew.Now.Me)) Own(now);
        before = now.Since;
    }

    // Those that nobody walks on. While the world ends they come down one after the other.
    void Float(WoodsMoment now)
    {
        for (int i = 0; i < Islands.Length; i++)
        {
            float gone = now.Stage == WoodsStage.Chase ? Mathf.Max(0f, now.Since - 7f - 3.6f * i) : 0f;
            Islands[i].localPosition = islandsAt[i] + Vector3.up * (0.7f * Mathf.Sin(Time.time * 0.4f + i * 1.7f) - 4.9f * gone * gone);
            Islands[i].localRotation = Quaternion.Euler(3f * Mathf.Sin(Time.time * 0.3f + i) + 14f * gone, i * 70f + Time.time * 1.5f, 2.5f * Mathf.Cos(Time.time * 0.27f + i) + 9f * gone);
        }
    }

    // It trembles while he is on it, and goes once he is past.
    void Hold(int i, WoodsMoment now)
    {
        bool isGone = WoodsChase.IsBroken(i, now.Since);
        if (isGone && broken[i] == 0f) Gave?.Invoke(WoodsChase.Slabs[i].At);
        broken[i] = isGone ? broken[i] + now.Delta : 0f;
        Solids[i].enabled = !isGone;
        float t = broken[i] / Sinks, near = Mathf.Clamp01(1f - Mathf.Abs(WoodsChase.ManAt(now.Since) - WoodsChase.AlongSlab(i)) / 6f);
        Slabs[i].localPosition = WoodsChase.Slabs[i].At + Vector3.down * (14f * t * t) + UnityEngine.Random.insideUnitSphere * (0.03f * near * now.Calm);
        Slabs[i].localRotation = Quaternion.Euler(28f * t * Mathf.Sin(i * 2f), 0f, 28f * t * Mathf.Cos(i * 3f));
    }

    void Fall(int i, WoodsMoment now)
    {
        float glow = WoodsChase.Glow(i, now.Since), left = (1f - glow) * WoodsChase.Glows, hit = WoodsChase.SinceHit(i, now.Since);
        // He is there already: nothing falls on him any more.
        bool isOver = WoodsChase.ManAt(now.Since) > WoodsChase.Progress(WoodsChase.Strikes[i].at), isMarked = glow > 0f && !isOver, isDown = hit < Lies;
        Marks[i].enabled = isMarked;
        if (isMarked)
        {
            block.SetFloat(Mark, glow);
            Marks[i].SetPropertyBlock(block);
        }
        bool isThere = !isOver && (isDown || glow > 0f && left < Falls);
        if (isThere && !isDown && !Rocks[i].gameObject.activeSelf) Falling?.Invoke(WoodsChase.Strikes[i].at);
        if (Rocks[i].gameObject.activeSelf != isThere) Rocks[i].gameObject.SetActive(isThere);
        if (!isThere) return;
        float high = isDown ? -2.6f * Mathf.SmoothStep(0f, 1f, hit / Lies) : Hangs * (left / Falls);
        Rocks[i].localPosition = WoodsChase.Strikes[i].at + Vector3.up * high;
        Rocks[i].localRotation = Quaternion.Euler(isDown ? 18f : 90f * left, i * 80f, 11f);
        if (hit >= now.Since - before) return;
        Struck?.Invoke(WoodsChase.Strikes[i].at);
        (Flash.enabled, Flash.transform.localPosition) = (!Settings.FewFlashes.IsOn, WoodsChase.Strikes[i].at + Vector3.up * 1.5f);
    }

    void Own(WoodsMoment now)
    {
        Vector3 at = transform.InverseTransformPoint(Mine.transform.position);
        lies -= now.Delta;
        Slowed = lies > 0f ? 1f : 0f;
        Flash.intensity = Mathf.Max(0f, Flash.intensity - 90f * now.Delta);
        for (int i = 0; i < Rocks.Length; i++)
        {
            if (WoodsChase.SinceHit(i, now.Since) < now.Since - before && Rocks[i].gameObject.activeSelf) Flash.intensity = 60f;
            if (!WoodsChase.Hits(i, before, now.Since, at) || !Rocks[i].gameObject.activeSelf) continue;
            Lie(WoodsChase.Down);
            Mine.Tell("Stay out of the glowing rings");
        }
        if (at.y > WoodsChase.Burns && at.x < WoodsMap.RimX) for (int i = 0; i < Slabs.Length; i++) if (at.y > -0.4f && (at - WoodsChase.Slabs[i].At).magnitude < WoodsChase.Slabs[i].Wide) last = i;
        if (at.y < WoodsChase.Burns && dark <= 0f)
        {
            dark = WoodsChase.Dark;
            Burned?.Invoke(at);
        }
        if (dark <= 0f) return;
        NightEyes.Now.Hold(1f);
        if ((dark -= now.Delta) > 0f) return;
        // Something pulls you out again, on the last one you stood on that still holds.
        int on = last;
        while (on >= 0 && on < Slabs.Length - 1 && WoodsChase.IsBroken(on, now.Since)) on++;
        Vector3 to = on < 0 ? WoodsChase.TongueEnd + Vector3.right * 1.5f : WoodsChase.Slabs[on].At, next = on >= Slabs.Length - 1 ? WoodsMap.WayOut : WoodsChase.Slabs[on + 1].At;
        Mine.Place(transform.TransformPoint(to + Vector3.up * 0.25f), Quaternion.LookRotation(next - to).eulerAngles.y, 0f);
        Lie(WoodsChase.Lies);
    }

    void Lie(float seconds)
    {
        lies = seconds;
        Mine.Stagger(seconds);
    }
}
