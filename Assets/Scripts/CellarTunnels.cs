using UnityEngine;
using UnityEngine.Rendering.Universal;

// What only happens to whoever plays on this computer: left is a circle, the lamp at the table, and something that pulls at a wrist.
// The corridor on the left is the same piece over and over, so whoever turns around can be put back in it without seeing it.
[DefaultExecutionOrder(6)]
public class CellarTunnels : MonoBehaviour
{
    static float WarmPower = 2.6f, Warmer = 0.4f, GlideBack = 4f, TugPush = 2.2f, PullRest = 0.9f;

    public CellarGame Game;
    // At the little table of the tunnel you are in.
    public Light Warm;
    // Where the fresh air comes from, one in every tunnel.
    public Transform[] Drafts;

    bool isDeep;
    float ahead, sincePull = 10f, power;
    int tugged = -1, beginnings;

    void Start()
    {
        foreach (Transform draft in Drafts) Mixer.Here.Loop("Corridor draught", draft, 0.7f);
        Tune.Slider("Cellar/Left/Light", () => WarmPower, v => WarmPower = v, 0f, 12f);
        Tune.Slider("Cellar/Left/Warmer every time", () => Warmer, v => Warmer = v, 0f, 2f);
        Tune.Slider("Cellar/Left/Light glides back in (s)", () => GlideBack, v => GlideBack = v, 0.2f, 12f);
        Tune.Slider("Cellar/The last tug", () => TugPush, v => TugPush = v, 0f, 6f);
    }

    void Update()
    {
        Player me = CellarGame.Mine;
        int tunnel = CellarMap.TunnelOf(me.transform.position);
        if (tunnel >= 0) Circle(me, tunnel);
        Shine(tunnel);
        Tug(me);
        // The hand still knows the chain.
        sincePull += Time.deltaTime;
        if (!me.HasControl || me.Chain != null || sincePull < PullRest || !Keys.Down(Do.Tug)) return;
        sincePull = 0f;
        Game.Touch(CellarUse.Pull);
    }

    void Circle(Player me, int tunnel)
    {
        float depth = CellarMap.LeftDepth(CellarMap.Own(tunnel, me.transform.position));
        if (depth > CellarMap.Deep) isDeep = true;
        if (!isDeep) return;
        // The table is at the end, towards -x of the tunnel: that is -z here.
        bool isTurned = me.Eye.forward.z > 0.42f;
        if (depth > CellarMap.TurnsFrom && !isTurned) return;
        isDeep = false;
        Game.Touch(CellarUse.Left);
        // Whoever walked out backwards saw everything, and gets no trick.
        if (depth < CellarMap.TurnsFrom) return;
        Shift(me);
        // The one of the computer walks right behind you.
        if (!CellarGame.PlaysAlone) return;
        Player other = CellarGame.OfBody(1 - CellarGame.MyBody);
        if (CellarMap.TunnelOf(other.transform.position) == tunnel && CellarMap.LeftDepth(CellarMap.Own(tunnel, other.transform.position)) > CellarMap.Back) Shift(other);
    }

    void Shift(Player player)
    {
        var body = player.GetComponent<CharacterController>();
        body.enabled = false;
        player.transform.position += Vector3.forward * CellarMap.Back;
        body.enabled = true;
        if (player != CellarGame.Mine) return;
        ahead = CellarMap.Back;
        NetStage.Now.View.GetUniversalAdditionalCameraData().resetHistory = true;
    }

    // The light comes along when you are put back, and then goes home.
    void Shine(int tunnel)
    {
        Warm.enabled = tunnel >= 0;
        if (tunnel < 0) return;
        ahead = Mathf.MoveTowards(ahead, 0f, CellarMap.Back / GlideBack * Time.deltaTime);
        Warm.transform.position = CellarMap.World(tunnel, new Vector3(CellarMap.MouthX - CellarMap.Deepest + 1.15f + ahead, 1.45f, CellarMap.MiddleZ));
        power = Mathf.MoveTowards(power, WarmPower * (1f + Mathf.Min(4, Game.State.Lefts) * Warmer), Time.deltaTime);
        Warm.intensity = power * Mathf.Lerp(0.82f, 1.05f, Mathf.PerlinNoise(Time.time * 5f, 0.3f));
        Warm.range = 6f + Mathf.Min(4, Game.State.Lefts);
    }

    void Tug(Player me)
    {
        int now = Game.State.Tugged;
        bool isNew = now != tugged && beginnings == Game.Beginnings;
        (tugged, beginnings) = (now, Game.Beginnings);
        if (!isNew || now != CellarGame.MyBody) return;
        Vector3 going = me.Speed.magnitude > 0.3f ? me.Speed.normalized : me.transform.forward;
        me.Nudge(-going * TugPush);
        // Behind you, and there is nothing. For a while there is not even music.
        Mixer.Here.Hold(3f);
        Mixer.Here.Play("Chain tightens", me.transform.position + Vector3.up * 0.9f - going * 0.8f, 0.7f);
    }
}
