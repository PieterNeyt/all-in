using UnityEngine;

// One blow on this computer: the act, the two who play in it, what is heard, and the camera of whoever it happens to.
public class BlowShow
{
    // How far a sound of the past still counts, how close the camera may come to a wall, and from how many metres he is less loud.
    const float Late = 0.25f, OffWall = 0.16f, Carries = 6f;
    // How dark the room gets for whoever dies, and how long his own head takes to turn.
    const float Darker = 0.8f, Turns = 0.4f;
    // With fewer flashes light and dark come this slowly, and his lamp is this much weaker.
    const float Slowly = 1.4f, Weaker = 0.55f;
    // Of a kill elsewhere: half as loud after this many metres, and what a shut door counts for.
    const float Halves = 200f, DoorCounts = 4f, FarLoud = 0.8f, FarCalm = 0.4f;
    const float Below = 0.35f, Changes = 0.4f, WoundWide = 9f, PoolGrows = 5f;

    static readonly int Dimmed = Shader.PropertyToID("_Dimmed"), Grown = Shader.PropertyToID("_Grown");
    static readonly RaycastHit[] hits = new RaycastHit[16];

    readonly LastBlow blows;
    readonly BlowAct act;
    readonly (float at, string name, float loud)[] sounds;
    readonly int body;
    readonly GameObject own;
    readonly BlowBlood[] blood;
    readonly Transform[] wounds = new Transform[2];
    readonly float danger;
    readonly bool isGory, isMoved;
    MeshRenderer pool;
    MaterialPropertyBlock block;
    int sound, cut = -1;
    float before = -1f;
    bool isMirrored, isOutside, hasBeenHeard;

    // Only of whoever plays here.
    readonly OwnBody inside;
    readonly Renderer[] head;
    readonly Vector3 eyeBefore;
    readonly Quaternion viewBefore;
    readonly float zoom;

    static Camera View => Crew.Now.View;
    bool IsMine => body == Crew.Now.Me;

    public BlowShow(LastBlow blows, Blow blow, DemonLook mould)
    {
        (this.blows, body, act, isGory) = (blows, blow.Body, BlowAct.Of(blow.How), Settings.Gore.IsOn);
        own = new GameObject($"Blow {blow.Body}");
        own.transform.SetParent(blows.transform, false);
        act.Stage = new BlowStage();
        act.Stage.Put(blow.At);
        Player who = Crew.Now.Bodies[body];
        act.Him = new BlowBody(who.GetComponentInChildren<Walker>(true), who.GetComponentInChildren<Face>(true));
        act.Belly = act.Him.Belly;
        act.Demon = new BlowDemon(Object.Instantiate(mould, own.transform));
        (act.On, act.IsFromBelow, act.IsFewer) = (own.transform, !blow.IsHis, !Settings.JumpScares.IsOn);
        // He goes on from where he was seen last.
        isMoved = act is not BlowHook && act.Him.IsFar(act.Stage.Origin);
        act.Starts = isMoved ? act.Stands : act.Stage.In(Hunter.Now.Look.transform.position);
        if (act is BlowHook hook) hook.Hangs = NightTied.Now.HookOf(body);
        sounds = act.Sounds;
        danger = blow.IsHis ? Night.Now.Looks : 1f;
        blood = new[] { new BlowBlood(act.Demon.Drop, own.transform, 34, 0f), new BlowBlood(act.Demon.Drop, own.transform, 14, 3f) };
        for (int i = 0; i < 2; i++) wounds[i] = Object.Instantiate(act.Demon.Drop, own.transform).transform;
        if (!IsMine) return;
        Trips.Now.Wake();
        Mixer.Here.Hold(act.Length);
        inside = who.GetComponentInChildren<OwnBody>(true);
        head = inside.Gait.Walker.Head.GetComponentsInChildren<Renderer>(true);
        (eyeBefore, viewBefore, zoom) = (View.transform.position, View.transform.rotation, Settings.View.Value);
    }

    // After everybody has moved.
    public void Show(Blow blow)
    {
        bool isHere = House.Now.IsPlaced(blow.At.Room), isSeen = isHere && (IsMine || House.Now.Rooms[blow.At.Room].IsShown);
        float t = blow.Since, delta = before < 0f ? 0f : Mathf.Clamp(t - before, 0f, 0.1f);
        before = t;
        act.Demon.Show(isSeen);
        if (isHere) act.Stage.Put(blow.At);
        if (isSeen)
        {
            (act.Demon.Danger, act.Demon.Delta) = (Mathf.Lerp(danger, 1f, Mathf.Clamp01(t / Changes)), delta);
            act.Demon.Blood = isGory ? Mathf.Lerp(danger * DemonLook.BloodEnds, 1.2f, act.Wounds(t)) : 0f;
            act.Pose(t);
            act.Him.Put(t);
            Bleed(blow.At, t);
        }
        if (IsMine) Film(blow, t);
        if (isSeen) act.Demon.Light(View.transform.position, act.Him.FaceAt + Vector3.ProjectOnPlane(View.transform.position - act.Him.FaceAt, Vector3.up).normalized * 0.6f + Vector3.up * 0.35f, Lamp(t));
        own.SetActive(isSeen);
        Hear(blow, t, isHere);
    }

    float Lamp(float t) => act.Lamp(t) * (Settings.FewFlashes.IsOn ? Weaker * Mathf.SmoothStep(0f, 1f, t / Slowly) : 1f);

    // ---- What flies and what stays

    void Bleed(RoomSpot at, float t)
    {
        float floor = act.Stage.Origin.y, since = act.Flies(t), much = act.Wounds(t);
        if (isGory)
        {
            blood[0].Show(since, act.Him.ChestAt, act.Sprays, floor);
            blood[1].Show(since < 0f ? -1f : t - act.Falls, act.Him.ChestAt, Vector3.up * 0.8f, floor);
            (Vector3 at, Vector3 way)[] places = { (act.Him.Front, act.Him.Turn * Vector3.forward), (act.Him.Back, act.Him.Turn * Vector3.back) };
            for (int i = 0; i < 2; i++)
            {
                wounds[i].gameObject.SetActive(much > 0f);
                wounds[i].SetPositionAndRotation(places[i].at, Quaternion.LookRotation(places[i].way, act.Him.Turn * Vector3.up));
                wounds[i].localScale = new Vector3(WoundWide * much, WoundWide * 1.3f * much, 0.7f);
            }
        }
        // Drowned in the dark leaves none.
        if (since < 0f || t < act.Falls) return;
        pool ??= blows.Spill(at);
        block ??= new MaterialPropertyBlock();
        block.SetFloat(Grown, Mathf.Lerp(0.15f, 1f, Mathf.Sqrt(Mathf.Clamp01((t - act.Falls) / PoolGrows))));
        pool.SetPropertyBlock(block);
    }

    // ---- The camera of whoever dies

    void Film(Blow blow, float t)
    {
        Player mine = Crew.Now.Mine;
        // Every frame, because menus and hiding places give the keyboard back.
        (mine.HasControl, mine.Seated) = (false, mine.EyeHeight);
        mine.Place(act.Stage.Origin, act.Stage.Turn.eulerAngles.y, 0f);
        BlowShot shot = act.Film(t);
        bool isCut = shot.Cut != cut;
        cut = shot.Cut;
        Vector3 eye = shot.IsOwn ? act.Him.Eye : Free(shot, isCut);
        Quaternion turn = Quaternion.LookRotation(shot.At - eye) * Quaternion.Euler(0f, 0f, shot.Tilt);
        if (shot.IsOwn && t < Turns && !isMoved)
        {
            float s = Mathf.SmoothStep(0f, 1f, t / Turns);
            (eye, turn) = (Vector3.Lerp(eyeBefore, eye, s), Quaternion.Slerp(viewBefore, turn, s));
        }
        if (!Settings.CalmCamera.IsOn && !act.IsFewer) turn *= Jolt(t - act.Hits);
        View.transform.SetPositionAndRotation(eye, turn);
        View.fieldOfView = shot.View > 0f ? shot.View : zoom;
        if (isCut) ShowHead(!shot.IsOwn);
        Shader.SetGlobalFloat(Dimmed, Darker * Mathf.SmoothStep(0f, 1f, t / (Settings.FewFlashes.IsOn ? Slowly : Changes)));
        NightEyes.Now.Hold(isMoved ? Mathf.Max(act.Shut(t), 1f - Mathf.SmoothStep(0f, 1f, (t - 0.1f) / Turns)) : act.Shut(t));
    }

    static Quaternion Jolt(float since)
    {
        if (since < 0f) return Quaternion.identity;
        float much = 3f * Mathf.Exp(-since * 7f);
        return Quaternion.Euler(much * Mathf.Sin(since * 47f), much * Mathf.Sin(since * 39f + 1f), 0f);
    }

    // From inside it would be in the picture.
    void ShowHead(bool isSeen)
    {
        isOutside = isSeen;
        foreach (Renderer part in head) if (part != null) part.forceRenderingOff = !isSeen;
        if (isSeen) inside.Pose(true);
    }

    // Not through a wall: on the side with the most room, and nearer when it has to be.
    Vector3 Free(BlowShot shot, bool isCut)
    {
        Vector3 other = act.Stage.Mirrored(shot.Eye);
        if (isCut) isMirrored = Reach(shot.At, other) > Reach(shot.At, shot.Eye) + Below;
        Vector3 eye = isMirrored ? other : shot.Eye;
        return shot.At + (eye - shot.At).normalized * Reach(shot.At, eye);
    }

    static float Reach(Vector3 from, Vector3 to)
    {
        float far = (to - from).magnitude;
        int count = Physics.SphereCastNonAlloc(from, OffWall, (to - from) / far, hits, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        // A distance of 0 is what he already stands in.
        for (int i = 0; i < count; i++) if (hits[i].distance > 0f && !(hits[i].collider is CharacterController)) far = Mathf.Min(far, hits[i].distance);
        return far;
    }

    // ---- What is heard

    void Hear(Blow blow, float t, bool isHere)
    {
        while (sound < sounds.Length && sounds[sound].at <= t)
        {
            (float at, string name, float loud) = sounds[sound++];
            if (isHere && t - at < Late) Mixer.Here.Play(name, name == "Heartbeat" && IsMine ? View.transform.position : act.Stage.At(0f, 1.2f, 0f), loud).minDistance = Carries;
        }
        if (hasBeenHeard || t < act.Hits) return;
        hasBeenHeard = true;
        if (isHere || t - act.Hits > Late || !House.Now.Hear(blow.At, out Vector3 from, out float length, out int shut)) return;
        Mixer.Here.Play(act.IsFewer ? "Demon growls" : "Demon screams", from, Mathf.Min(act.IsFewer ? FarCalm : FarLoud, Halves / (Halves + length + shut * DoorCounts))).minDistance = Carries;
    }

    // Everything back; whoever is dead watches from now on, see Spectate.
    public void Stop()
    {
        Object.Destroy(own);
        if (!IsMine) return;
        if (!isOutside) ShowHead(true);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        View.fieldOfView = zoom;
        Crew.Now.Mine.Seated = 0f;
    }
}
