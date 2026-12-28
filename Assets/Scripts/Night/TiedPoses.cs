using UnityEngine;

// Who hangs, comes down or holds up a friend, as every computer shows it: from Night.Now.State, Knots and what is played here. After Gait and Voice, that let them stand.
[DefaultExecutionOrder(32)]
public class TiedPoses : MonoBehaviour
{
    // Strands a second, how fast he goes along when he throws himself aside, and how soft the eyes come down with the body. In seconds: how long they turn back, and how often the chain clinks.
    const float Wears = 6f, Pulls = 5f, EyesSoft = 16f, TurnsBack = 1.5f, Levels = 2.5f, Clinks = 6f;

    public NightTied Tied;
    public Knots Knots;
    public Freer Freer;
    // By number of the body.
    public Walker[] Walkers;

    readonly TiedMan[] men = new TiedMan[Crew.Most];
    readonly float[] untilClink = new float[Crew.Most];
    // Of whoever plays here, on his way down: his eyes, and how far his view is still turned over.
    Vector3 eye;
    float rolled;
    bool hasEye;

    static Player Mine => Crew.Now.Mine;

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            men[i] = new TiedMan(Walkers[i], Walkers[i].GetComponent<Face>());
            Tied.Ropes[i].Cords.GetComponent<MeshFilter>().sharedMesh = men[i].Knot.Mesh.Mesh;
            Tied.Ropes[i].Show(false, false);
        }
        Mixer.Here.Prepare(new[] { "Hook sways", "Chain clink", "Rope snaps", "Hung lands", "Wood knock" });
    }

    // In the world: where the feet of a helper stand.
    public Vector3 Place(int helper, int body)
    {
        Hook hook = Tied.HookOf(body);
        return hook.IsCross ? hook.Top.TransformPoint(CrossFreeing.Place(Walkers[helper], Walkers[body])) : hook.transform.TransformPoint(Freeing.Place(Walkers[helper], Walkers[body]));
    }
    // What the hands of a friend go to.
    public Vector3 HoldOf(int body) => Tied.HookOf(body).IsCross ? men[body].Knot.Knot : men[body].Shoulders;
    public bool IsBusy(int body) => men[body].IsBusy;
    public bool IsAtIt(int body) => men[body].IsBusy && men[body].Stands <= 0f;

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        for (int i = 0; i < Crew.Most; i++) Change(i);
        for (int i = 0; i < Crew.Most; i++) if (men[i].IsTied || men[i].IsRising) Move(i, delta);
        for (int i = 0; i < Crew.Most; i++) if (IsHere(i) && !men[i].IsTied && !men[i].IsRising) men[i].Help(delta, FriendOf(i));
        for (int i = 0; i < Crew.Most; i++) if (Tied.Ropes[i].Cords.enabled) men[i].ShowRope(delta);
        Look(delta);
    }

    static bool IsHere(int body) => Crew.Now.Bodies[body].gameObject.activeSelf;

    void Change(int body)
    {
        TiedMan man = men[body];
        TiedRope rope = Tied.Ropes[body];
        Hook hook = IsHere(body) ? Tied.Shown(body) : null;
        // Home in bed, dead, or in the hands of the demon: then somebody else has his body, and nobody comes down.
        bool isOver = Night.Now.State.Phase == NightPhase.Home || !IsHere(body) || Night.Now.IsDead(body) || LastBlow.Now.Has(body);
        if (IsHere(body)) man.Read();
        if (hook != null && (!man.IsTied || man.Hook != hook)) Tie(body, hook);
        else if (hook == null && man.IsTied && !isOver)
        {
            man.Loosen();
            rope.Show(true, false);
            Mixer.Here.Play("Rope snaps", man.Knot.Knot, 0.8f);
            Mixer.Here.Play(Holds(man), man.Knot.Knot, 0.8f);
            if (body == Crew.Now.Me) TurnOver();
        }
        else if (hook == null && isOver)
        {
            if (body == Crew.Now.Me && man.IsRising) Stand();
            man.Stop();
            if (rope.Cords.enabled) rope.Show(false, false);
        }
        if (body == Crew.Now.Me && man.IsRising && (!Mine.HasControl || Hunter.Now.HoldsMe))
        {
            man.Stop();
            Stand();
        }
    }

    // What the rope pulls at.
    static string Holds(TiedMan man) => man.Hook.IsCross ? "Wood knock" : "Chain clink";

    void Tie(int body, Hook hook)
    {
        TiedMan man = men[body];
        man.Tie(hook, Tied.Was(body), body == Crew.Now.Me ? Tied.Saw : new Pose(Freeing.Eye(Tied.Was(body), Walkers[body]), Tied.Was(body).Head));
        TiedRope rope = Tied.Ropes[body];
        rope.HangOn(hook, Walkers[body]);
        rope.Show(true, true);
        House.Mark(rope.Cords, hook.Room);
        rope.Cords.forceRenderingOff = !House.Now.Rooms[hook.Room].IsShown;
        untilClink[body] = Clinks;
    }

    void Move(int body, float delta)
    {
        TiedMan man = men[body];
        bool isMine = body == Crew.Now.Me;
        (man.IsCalm, man.IsGripped) = (isMine && Settings.CalmCamera.IsOn, LastBlow.Now.Has(body));
        if (man.IsTied) Follow(body, delta);
        float before = man.Since;
        bool wasRising = man.IsRising;
        TiedMan helper = HelperOf(body);
        man.Hang(delta, isMine ? Tied.Look : Tied.LookOf(body, man.Hook, man.Turned), helper == null ? 0f : helper.IsAt(man));
        if (wasRising)
        {
            if (before < Freeing.Lowers && man.Since >= Freeing.Lowers && !man.Hook.IsCross) Mixer.Here.Play("Hung lands", man.Shoulders, 0.8f);
            if (isMine && !man.IsRising) Stand();
            return;
        }
        Clink(body, delta);
        if (isMine) Tied.Turned = man.Turned;
        else Crew.Now.Bodies[body].EyeAt = man.Eye;
    }

    void Clink(int body, float delta)
    {
        TiedMan man = men[body];
        if (man.Hook.IsCross) return;
        untilClink[body] -= delta;
        if (untilClink[body] > 0f) return;
        untilClink[body] = Clinks;
        Mixer.Here.Play("Hook sways", man.Hook.Ring.position, 0.5f);
    }

    // His feet are on the floor below the hook already, and he goes on looking the same way: his eyes come down and the room turns back.
    void TurnOver()
    {
        Vector3 angles = men[Crew.Now.Me].View.eulerAngles;
        rolled = Mathf.DeltaAngle(0f, angles.z);
        // Over the same side as his body, see Freeing.Rise.
        if (rolled > 90f) rolled -= 360f;
        Mine.Seated = Mine.EyeHeight;
        Mine.Place(men[Crew.Now.Me].Hook.transform.position + Vector3.up * Freeing.OnFloor, angles.y, -Mathf.DeltaAngle(0f, angles.x));
    }

    static void Stand() => (Mine.Seated, Mine.IsTied) = (0f, false);

    // The truth comes in steps and the hands go on.
    void Follow(int body, float delta)
    {
        TiedMan man = men[body];
        // While the demon has him he goes no further.
        if (NightTied.IsHung(body)) man.Hung = Tied.Hung(body);
        int before = (int)man.Worn;
        bool isMine = body == Crew.Now.Me;
        man.Worn = Mathf.MoveTowards(man.Worn, isMine ? Mathf.Max(Knots.Mine, Knots.State.Worn[body]) : Knots.State.Worn[body], Wears * delta);
        man.Pull = Mathf.MoveTowards(man.Pull, isMine ? Knots.Pull.At : Knots.State.Pull[body], Pulls * delta);
        if ((int)man.Worn == before) return;
        Mixer.Here.Play("Rope snaps", man.Knot.Knot, 0.5f).pitch = 1.3f;
        Mixer.Here.Play(Holds(man), man.Knot.Knot, 0.6f);
    }

    TiedMan HelperOf(int body)
    {
        if (Freer.Friend == body) return men[Crew.Now.Me];
        int helper = Knots.State.Helper[body];
        return helper < 0 || helper == Crew.Now.Me ? null : men[helper];
    }

    // Who hangs in his hands. Whoever plays here does not wait for the host.
    TiedMan FriendOf(int body)
    {
        if (body == Crew.Now.Me) return Freer.IsThere ? men[Freer.Friend] : null;
        int friend = System.Array.IndexOf(Knots.State.Helper, body);
        return friend < 0 ? null : men[friend];
    }

    // The eyes of whoever plays here go along with his body. After Player.Pose, that only knows heads that stand up.
    void Look(float delta)
    {
        TiedMan man = men[Crew.Now.Me];
        Vector3 stands = Mine.transform.position + Vector3.up * Mine.EyeHeight;
        if (man.IsTied) See(eye = man.Eye, man.View);
        else if (man.IsRising)
        {
            eye = Vector3.Lerp(eye, man.Eye, 1f - Mathf.Exp(-EyesSoft * delta));
            // Wherever he looked, he ends up looking ahead.
            if (man.Since < TurnsBack) Mine.Place(Mine.transform.position, Mine.transform.eulerAngles.y, Mathf.Lerp(Mine.State.Up, 0f, 1f - Mathf.Exp(-Levels * delta)));
            See(Vector3.Lerp(eye, stands, man.Stands), Quaternion.Euler(-Mine.State.Up, Mine.transform.eulerAngles.y, rolled * (1f - Mathf.SmoothStep(0f, 1f, man.Since / TurnsBack))));
        }
        else if (man.IsBusy) See(Vector3.Lerp(man.Eye, stands, man.Stands), Mine.Eye.rotation);
        else if (hasEye) (hasEye, Mine.EyeAt) = (false, null);
    }

    void See(Vector3 at, Quaternion view)
    {
        (hasEye, Mine.EyeAt) = (true, at);
        Mine.Eye.SetPositionAndRotation(at, view);
    }
}
