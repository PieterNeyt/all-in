using UnityEngine;

// One body at the hooks and the crosses: hanging, coming down, or freeing a friend. Every way he can be goes over into the next one. Drives the model and the chain, and nothing else.
public class TiedMan
{
    const float Comes = 2.3f, Near = 3f;
    // In seconds: up from the floor, and until the chain has lost the turn he came with.
    const float Hoists = 1.15f, Untwists = 6f;
    // In degrees: how far he swings when he hangs still, what squirming adds, when he was just lifted, and when he swings to get loose. In seconds: how fast that calms down.
    const float Swings = 1.4f, Works = 1.6f, Lifted = 7f, Pulls = 15f, Calms = 2.2f;
    // How far he folds up when he grasps at his ankle, and what is left of all that for whoever is sick of swinging.
    const float Grasps = 0.45f, Folds = 5f, Calm = 0.25f;

    public readonly Walker Body;
    public readonly TiedKnot Knot = new TiedKnot();
    // As it is shown: the strands that gave way, and how long he hangs there.
    public float Worn, Hung;
    // How far he throws himself aside to get loose, from -1 to 1.
    public float Pull;
    // Whose eyes are sick of swinging.
    public bool IsCalm;
    // The demon has him: the chain turns back, so that he faces him.
    public bool IsGripped;

    readonly Face face;
    readonly Stance was = new Stance(), gait = new Stance(), hangs = new Stance(), works = new Stance(), now = new Stance();
    TiedBody.Effort effort;
    Quaternion rest, lands;
    // Of whoever comes down: for how long. Of a friend: how far his hands are at the shoulders, and whose they are.
    float since, near;
    float hoisted, untwisted, twisted, swings, steady;
    // Pitch and turn of his eyes, and where they were, when he was lifted.
    Vector2 looked;
    Vector3 slips;
    TiedMan friend;

    public bool IsTied { get; private set; }
    public bool IsRising { get; private set; }
    // Where he hangs, or hung last.
    public Hook Hook { get; private set; }
    // In degrees, around the chain.
    public float Turned { get; private set; }
    public float Since => since;
    public bool IsBusy => near > 0f;
    public Vector3 Eye => Freeing.Eye(now, Body) + slips * (1f - Ease(hoisted));
    // While he hangs.
    public Quaternion View { get; private set; }
    public Vector3 Shoulders => (now.Shoulder(Body, 0) + now.Shoulder(Body, 1)) / 2f;
    // From 0, where the eyes are Eye, to 1, where he just stands.
    public float Stands => IsRising ? Ease(1f - (Lasts - since) / (Freeing.Stands * 0.5f)) : 1f - Ease(near);
    // In seconds, to come down.
    float Lasts => Hook.IsCross ? CrossFreeing.Lasts : Freeing.Lasts;
    // His own directions as long as he hangs.
    Quaternion Straight => Hook.IsCross ? Hook.Top.rotation : TiedBody.Down(effort);

    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    public TiedMan(Walker body, Face face) => (Body, this.face) = (body, face);

    // Before is how he lay there and looks where his eyes were, when he is lifted from the floor below. Null: he hangs already.
    public void Tie(Hook hook, Stance before, Pose looks)
    {
        Stop();
        (IsTied, Hook, rest, Worn, near, friend, effort) = (true, hook, hook.Top.localRotation, 0f, 0f, null, default);
        Pull = 0f;
        (steady, swings, twisted, untwisted, hoisted, slips) = (0f, Swings, 0f, 1f, 1f, Vector3.zero);
        effort.Time = (int)Body.Who * 5f;
        Knot.Tie(hook);
        if (before != null && (before.Hips - hook.transform.position).magnitude < Near)
        {
            was.Mix(before, before, 0f);
            // By his feet: his chest comes to look where his head lay.
            Vector3 head = Vector3.ProjectOnPlane(before.Turn * Vector3.up, Vector3.up);
            twisted = head.magnitude < 0.3f ? 0f : Mathf.DeltaAngle(hook.transform.eulerAngles.y, Mathf.Atan2(head.x, head.z) * Mathf.Rad2Deg);
            (hoisted, untwisted, swings) = (0f, 0f, Lifted);
        }
        Swing(0f);
        if (hoisted == 1f) return;
        looked = Angles(Quaternion.Inverse(Straight) * (looks.rotation * Vector3.forward));
        slips = looks.position - Freeing.Eye(was, Body);
    }

    // Beyond straight up they go on over the top, so that nobody spins around.
    static Vector2 Angles(Vector3 way)
    {
        float up = Mathf.Asin(Mathf.Clamp(-way.y, -1f, 1f)) * Mathf.Rad2Deg;
        return way.z < 0f ? new Vector2(180f - up, Mathf.Atan2(-way.x, -way.z) * Mathf.Rad2Deg) : new Vector2(up, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
    }

    public void Loosen()
    {
        was.Mix(now, now, 0f);
        Hook.Unbind();
        (IsTied, IsRising, since, Worn, hoisted) = (false, true, 0f, KnotRules.Strands, 1f);
        Vector3 ahead = Vector3.ProjectOnPlane(was.Turn * Vector3.forward, Vector3.up);
        if (ahead.magnitude < 0.2f) ahead = Vector3.ProjectOnPlane(was.Turn * Vector3.down, Vector3.up);
        lands = Quaternion.LookRotation(ahead);
    }

    public void Stop()
    {
        if (IsTied || IsRising)
        {
            Open();
            Hook.Unbind();
            Hook.Top.localRotation = rest;
        }
        (IsTied, IsRising, near, friend) = (false, false, 0f, null);
    }

    void Open()
    {
        for (int i = 0; i < 2; i++) Stance.Shut(Body, i, false);
    }

    // After Gait has let everybody stand.
    public void Read() => gait.Read(Body);

    // The chain and he are two pendulums, and he is a moment later.
    void Swing(float delta)
    {
        effort.Time += delta;
        if (Hook.IsCross) return;
        float time = effort.Time, calm = IsCalm ? 0f : 1f, empty = IsRising ? 1f - Ease(since / (Freeing.Lasts - Freeing.Stands)) : 1f;
        swings = Mathf.Lerp(swings, Swings + Works * effort.Squirm, 1f - Mathf.Exp(-delta / Calms));
        untwisted = Mathf.Min(1f, untwisted + delta / Untwists);
        float much = swings * (1f - 0.8f * steady) * empty * calm;
        Turned = Mathf.Lerp(twisted, (34f * Mathf.Sin(time * 0.3f) + 20f * Mathf.Sin(time * 0.17f + 2f)) * Mathf.Lerp(0.4f, 1f, calm), Ease(untwisted)) * (1f - steady) * empty;
        Quaternion Sway(float at) => Quaternion.Euler(Mathf.Sin(at * 1.9f) * much, 0f, 0.7f * Mathf.Sin(at * 1.6f + 1f) * much);
        Hook.Top.localRotation = Quaternion.Slerp(Quaternion.identity, Sway(time), 0.6f) * Quaternion.Euler(0f, Turned, 0f) * rest;
        Quaternion stands = Hook.transform.rotation;
        (effort.Ankle, effort.Floor, effort.Faces, effort.Sways) = (Hook.Ring.position, Hook.transform.position.y, stands * Quaternion.Euler(0f, Turned, 0f), Quaternion.AngleAxis(-Pulls * effort.Pull, stands * Quaternion.Euler(0f, Turned, 0f) * Vector3.forward) * stands * Sway(time - 0.25f) * Quaternion.Inverse(stands));
    }

    // Look is where he looks himself, see NightTied. Helper is how far a friend is at his shoulders.
    public void Hang(float delta, Vector2 look, float helper)
    {
        steady = Mathf.MoveTowards(steady, helper > 0f || IsGripped ? 1f : 0f, delta);
        // In the hands of a friend he holds still, and whoever is sick of swinging hardly moves.
        float calm = IsCalm ? Calm : 1f, grasps = Mathf.InverseLerp(0.4f, 1f, Mathf.Abs(Pull));
        (effort.Pull, effort.Grasp, effort.Lift) = (Mathf.Sin(Pull * Mathf.PI / 2f) * calm, grasps, helper * Freeing.Heaves(Worn));
        effort.Squirm = Mathf.MoveTowards(effort.Squirm, (Pull == 0f ? TiedBody.Squirms(Hung) : Grasps * grasps) * (1f - steady) * calm, Folds * delta);
        Swing(delta);
        if (IsRising)
        {
            since += delta;
            if (Hook.IsCross) CrossFreeing.Rise(now, was, gait, Body, Hook.transform.position, Hook.transform.rotation, since);
            else Freeing.Rise(now, was, gait, Body, Hook.transform.position, lands, since);
            now.Put(Body);
            now.Ease(Body);
            for (int i = 0; i < 2; i++) Stance.Shut(Body, i, false);
            if (since < Lasts) return;
            IsRising = false;
            Hook.Top.localRotation = rest;
            return;
        }
        hoisted = Mathf.Min(1f, hoisted + delta / Hoists);
        if (Hook.IsCross) CrossBody.Hang(hangs, Body, Hook.Top, effort);
        else TiedBody.Hang(hangs, Body, effort);
        See(look);
        now.Mix(hoisted < 1f ? was : hangs, hangs, Ease(hoisted));
        now.Put(Body);
        now.Ease(Body);
        Seen.Face(Body, face, View);
        now.Head = Body.Head.rotation;
        for (int i = 0; i < 2; i++) Stance.Shut(Body, i, false);
        Knot.Follow(Hook.IsCross ? CrossBody.Knot(now, Body) : TiedKnot.At(effort));
        if (Hook.IsCross) Hook.Bind(Body);
    }

    Vector3 Neck => hangs.Hips + hangs.Turn * Body.Head.localPosition;

    // Only pitch and turn change, so it never rolls. Squirming does not turn it.
    void See(Vector2 look)
    {
        float lifted = Ease(hoisted);
        View = Straight * Quaternion.Euler(Mathf.Lerp(looked.x, -look.y, lifted), Mathf.Lerp(looked.y, look.x, lifted), 0f);
    }

    // To look at a place in the world, as far as a neck goes. For the trailer.
    public Vector2 Towards(Vector3 place)
    {
        Vector3 way = (Quaternion.Inverse(Straight) * (place - Neck)).normalized;
        return new Vector2(Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -60f, 60f), Mathf.Clamp(Mathf.Asin(way.y) * Mathf.Rad2Deg, -45f, 45f));
    }

    // How far his hands are at this one.
    public float IsAt(TiedMan whose) => friend == whose ? Ease(near) : 0f;

    // To whom his hands go, or null. After that one has his place.
    public void Help(float delta, TiedMan whose)
    {
        if (whose != null && near == 0f) friend = whose;
        if (friend == null) return;
        bool isCross = friend.Hook.IsCross, letsDown = !isCross && friend.IsRising && friend.since < Freeing.Held, holds = friend.IsTied && whose == friend;
        near = Mathf.MoveTowards(near, holds || letsDown && near > 0.5f ? 1f : 0f, Comes * delta);
        if (isCross) CrossFreeing.Work(works, Body, friend.Body, friend.Hook.Top, friend.Knot.Knot, friend.Worn, Time.time);
        else Freeing.Work(works, Body, friend.now, friend.Body, friend.Hook.transform, friend.Knot.Knot, friend.Worn, Time.time);
        now.Mix(gait, works, Ease(near));
        now.Put(Body);
        now.Ease(Body);
        if (near == 0f) friend = null;
    }

    // Last of all.
    public void ShowRope(float delta) => Knot.Show(delta, now, Body, effort, Worn, IsRising || !IsTied);
}
