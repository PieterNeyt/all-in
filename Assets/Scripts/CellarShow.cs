using UnityEngine;

// Shows on both computers what the rules decided: things that move, and what they sound like.
[DefaultExecutionOrder(12)]
public class CellarShow : MonoBehaviour
{
    const float DropFrom = 3.05f, DropEvery = 4.2f, DropFaster = 2.2f, LidOpen = 105f, DoorOpen = 100f, LeverDown = 100f, LampPulled = 24f, LampBrighter = 1.8f, Gravity = 9.81f;
    const int Hurried = 2;

    public CellarGame Game;
    public CellarStory Story;
    // Not seen, only heard: his voice has to come from where the story says.
    public Transform Host, HostVoice;
    public Transform Crate, CrateBox, Tongs, TongsArm, Drop, CaseLid, Padlock, CellDoor, Lever, Lamp, BookLeft;
    // On the hook, over the jaws on the crate, and between the bars as long as there is a chain.
    public Collider HookSolid, SqueezeSolid, GapSolid;
    public Light LampLight;
    public CellarBook Pages;
    public Gerald Gerald;

    int beginnings;
    float crate, lid, door, lever, pulled, shut, open = 1f, lampPower, sinceFlight = 100f, dropping, squeezed;
    Vector3 hookAt;
    Quaternion hookTurn;
    // What was heard of the last state: these are not remembered in it, because on the computer that decides it is always the same one.
    float heardCrate;
    bool heardTongs, heardLock, heardCase, heardLever, heardBook, heardCut;
    int heardSqueezes, heardFlights, heardLamp = -1, heardWritten;

    void Start()
    {
        (hookAt, hookTurn, lampPower) = (Tongs.position, Tongs.rotation, LampLight.intensity);
        beginnings = -1;
    }

    void Update()
    {
        CellarState now = Game.State;
        float delta = Time.deltaTime;
        bool isJump = beginnings != Game.Beginnings;
        beginnings = Game.Beginnings;
        if (!isJump) Sounds(now);
        Remember(now);
        Host.position += Story.State.HostAt - HostVoice.position;

        float Go(float at, float to, float seconds) => isJump ? to : Mathf.MoveTowards(at, to, delta / seconds);
        crate = Go(crate, now.Crate, 3.2f);
        MoveCrate();
        MoveTongs(now, isJump, delta);
        lid = Go(lid, now.IsCaseOpen ? 1f : 0f, 1.1f);
        CaseLid.localRotation = Quaternion.Euler(LidOpen * Mathf.SmoothStep(0f, 1f, lid), 0f, 0f);
        if (Padlock.gameObject.activeSelf == now.IsLockCut) Padlock.gameObject.SetActive(!now.IsLockCut);
        lever = Go(lever, now.IsLeverPulled ? 1f : 0f, 0.5f);
        Lever.localRotation = Quaternion.Euler(LeverDown * lever * lever, 0f, 0f);
        // The door waits for the lever.
        door = Go(door, now.IsLeverPulled && lever >= 1f ? 1f : 0f, 1.8f);
        CellDoor.localRotation = Quaternion.Euler(0f, DoorOpen * Mathf.SmoothStep(0f, 1f, door), 0f);
        shut = Go(shut, now.IsBookShut ? 1f : 0f, 0.7f);
        BookLeft.localRotation = Quaternion.Euler(0f, -179.5f * Mathf.SmoothStep(0f, 1f, shut), 0f);
        Pages.Write(now.Written);
        MoveLamp(now, isJump, delta);
        MoveDrop(now, delta);
        bool isLoose = now.Step >= CellarStep.Loose;
        if (GapSolid.enabled == isLoose) GapSolid.enabled = !isLoose;

        sinceFlight = isJump ? 100f : sinceFlight + delta;
        Gerald.Show(now.Gerald, now.GeraldAt, sinceFlight, CellarGame.Mine.Eye.position, delta);
    }

    void Remember(CellarState now)
    {
        (heardCrate, heardTongs, heardLock, heardCase, heardLever, heardBook, heardCut) = (now.Crate, now.HasTongs, now.IsLockCut, now.IsCaseOpen, now.IsLeverPulled, now.IsBookShut, now.Step >= CellarStep.Loose);
        (heardSqueezes, heardLamp, heardWritten) = (now.Squeezes, now.LampBy, now.Written);
        if (heardFlights == now.Flights) return;
        (heardFlights, sinceFlight) = (now.Flights, 0f);
    }

    void Sounds(CellarState now)
    {
        Mixer mixer = Mixer.Here;
        if (now.Crate > heardCrate) mixer.Play("Crate pushed", Crate.position + Vector3.up * 0.2f);
        if (now.HasTongs && !heardTongs) mixer.Play("Key picked up", hookAt);
        if (now.Squeezes > heardSqueezes) mixer.Play("Chain tightens", Tongs.position, 0.7f);
        if (now.Step >= CellarStep.Loose && !heardCut)
        {
            mixer.Play("Bolt cutters", Tongs.position);
            squeezed = 0.6f;
        }
        if (now.IsLockCut && !heardLock) mixer.Play("Bolt cutters", Padlock.position, 0.7f);
        if (now.IsCaseOpen && !heardCase) mixer.Play("Creak", CaseLid.position, 0.4f);
        if (now.IsLeverPulled && !heardLever)
        {
            mixer.Play("Lever pulled", Lever.position);
            mixer.Play("Cage swings", CellDoor.position);
        }
        if (now.LampBy != heardLamp) mixer.Play("Chain clink", LampLight.transform.position);
        if (now.IsBookShut != heardBook) mixer.Play(now.IsBookShut ? "Book shuts" : "Paper rustles", BookLeft.position);
        if (now.Written > heardWritten) mixer.Play("Pen scratches", BookLeft.position);
    }

    void MoveCrate()
    {
        var at = new Vector3(CellarMap.CrateX(crate), 0f, CellarMap.CrateZ);
        if (at == Crate.position) return;
        Crate.position = at;
        CrateBox.position = at + Vector3.up * CellarMap.CrateHigh / 2f;
    }

    void MoveTongs(CellarState now, bool isJump, float delta)
    {
        squeezed -= delta;
        // One handle does half of it.
        float wide = squeezed > 0f ? 0f : now.SqueezedBy >= 0 ? 0.55f : 1f;
        open = Mathf.MoveTowards(open, wide, delta * 7f);
        TongsArm.localRotation = Quaternion.Euler(0f, 0f, 22f * open);
        // They sway where they hang: that is how you notice them.
        float sway = Mathf.Sin(Time.time * 1.9f) * (now.Hints >= Hurried ? 5f : 1.6f);
        Vector3 at = hookAt;
        Quaternion turn = hookTurn * Quaternion.Euler(0f, 0f, sway);
        if (now.HasTongs) (at, turn) = (new Vector3(CellarMap.CrateTo - 0.28f, CellarMap.CrateHigh + 0.045f, CellarMap.CrateZ + 0.03f), Quaternion.Euler(90f, 8f, 0f) * Quaternion.Euler(0f, 0f, -11f * open));
        float soon = isJump || !now.HasTongs ? 1f : 1f - Mathf.Exp(-9f * delta);
        Tongs.SetPositionAndRotation(Vector3.Lerp(Tongs.position, at, soon), Quaternion.Slerp(Tongs.rotation, turn, soon));
        if (HookSolid.enabled == now.HasTongs) HookSolid.enabled = !now.HasTongs;
        // Not under the feet of whoever still stands there.
        bool isReady = now.HasTongs && CellarGame.OfBody(0).transform.position.y < CellarRules.OnTop && CellarGame.OfBody(1).transform.position.y < CellarRules.OnTop;
        if (SqueezeSolid.enabled != isReady) SqueezeSolid.enabled = isReady;
    }

    void MoveLamp(CellarState now, bool isJump, float delta)
    {
        pulled = Mathf.Lerp(pulled, now.LampBy >= 0 ? 1f : 0f, isJump ? 1f : 1f - Mathf.Exp(-3.5f * delta));
        float free = 1f - pulled;
        Lamp.localRotation = Quaternion.Euler(LampPulled * pulled + Mathf.Sin(Time.time * 1.1f) * 2.2f * free, 0f, Mathf.Sin(Time.time * 0.83f) * 1.8f * free);
        LampLight.intensity = lampPower * Mathf.Lerp(1f, LampBrighter, pulled);
    }

    // It falls where the crate has to stand.
    void MoveDrop(CellarState now, float delta)
    {
        float every = now.Hints >= Hurried ? DropFaster : DropEvery, floor = Mathf.Abs(Crate.position.x - CellarMap.CrateTo) < CellarMap.CrateHalfX ? CellarMap.CrateHigh : 0f;
        float before = DropFrom - Gravity / 2f * dropping * dropping;
        dropping += delta;
        float high = DropFrom - Gravity / 2f * dropping * dropping;
        Drop.position = new Vector3(CellarMap.CrateTo + 0.1f, Mathf.Max(floor, high), CellarMap.CrateZ + 0.12f);
        bool isFalling = high > floor;
        if (Drop.gameObject.activeSelf != isFalling) Drop.gameObject.SetActive(isFalling);
        if (!isFalling && before > floor) Mixer.Here.Play("Blood drip", Drop.position, now.Step <= CellarStep.Work ? 0.6f : 0.35f);
        if (dropping > every) dropping = 0f;
    }
}
