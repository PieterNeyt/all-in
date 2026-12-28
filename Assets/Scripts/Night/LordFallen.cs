using System;
using UnityEngine;

// Whoever Gerald threw, as every computer shows it: through the air, on his side on the floor, and up again by himself or by the hand of a friend. From LordHunt.Now.State alone; each computer only moves its own body.
// After Gait and TiedPoses, that let him stand.
[DefaultExecutionOrder(33)]
public class LordFallen : MonoBehaviour
{
    const float High = 0.9f, EyesSoft = 14f, Rolled = 38f, HandHigh = 0.35f;
    static readonly Vector3 Solid = new Vector3(1.3f, 0.7f, 1.3f);

    class Man
    {
        public Walker Walker;
        public readonly Stance Hit = new Stance(), Stands = new Stance(), Now = new Stance();
        public LordHelp Help;
        public int Throws;
        // Seconds since he was hit.
        public float Since;
        public bool IsDown, HasLanded;
        public Quaternion Faces;
    }

    readonly Man[] men = new Man[Crew.Most];
    RoomSpot from;
    Vector3 eye;
    bool hasView;

    static Player Mine => Crew.Now.Mine;

    void Start()
    {
        for (int i = 0; i < men.Length; i++)
        {
            men[i] = new Man { Walker = Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true), Help = new GameObject($"Fallen {i}").AddComponent<LordHelp>() };
            men[i].Help.transform.SetParent(transform, false);
            men[i].Help.Begin(i, Solid);
        }
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        LordHunt hunt = LordHunt.Now;
        for (int i = 0; i < men.Length; i++)
        {
            Man man = men[i];
            bool isHere = Crew.Now.IsPlaying(i) && Crew.Now.Bodies[i].gameObject.activeSelf, isDown = isHere && hunt.IsDown(i);
            // Also when he was thrown again before he stood.
            if (isDown && (!man.IsDown || man.Throws != hunt.State.Throws[i])) Fall(i);
            else if (!isDown && man.IsDown && i == Crew.Now.Me) Stand();
            (man.IsDown, man.Throws) = (isDown, hunt.State.Throws[i]);
            if (isDown) Move(i, delta);
            man.Help.Show(isDown && i != Crew.Now.Me && hunt.State.Down[i] is > LordRules.Rises and < LordRules.Rises + LordRules.Lies && !Night.Now.IsDead(i), Crew.Now.Bodies[i].transform.position);
        }
    }

    void Fall(int body)
    {
        Man man = men[body];
        man.Hit.Read(man.Walker);
        RoomSpot lands = LordHunt.Now.State.Lands[body];
        man.Faces = House.Now.Rooms[lands.Room].transform.rotation * Quaternion.Euler(0f, lands.Turn + 90f, 0f);
        (man.Since, man.HasLanded) = (0f, false);
        Mixer.Here.Play("Blow falls", Crew.Now.Bodies[body].transform.position + Vector3.up, 1f);
        if (body != Crew.Now.Me) return;
        Trips.Now.Wake();
        from = Crew.Now.At(body);
        eye = Mine.Eye.position;
        hasView = true;
        (Mine.IsTied, Mine.Seated) = (true, Mine.EyeHeight);
    }

    void Stand()
    {
        hasView = false;
        (Mine.IsTied, Mine.Seated, Mine.EyeAt) = (false, 0f, null);
    }

    void Move(int body, float delta)
    {
        Man man = men[body];
        man.Since += delta;
        float left = LordHunt.Now.State.Down[body];
        bool isMine = body == Crew.Now.Me;
        if (isMine) Fly(Mathf.Clamp01(man.Since / LordRules.Flies));
        if (man.Since >= LordRules.Flies && !man.HasLanded)
        {
            man.HasLanded = true;
            Mixer.Here.Play("Hung lands", Crew.Now.Bodies[body].transform.position, 1f);
            if (Crew.Now.Loudness(body) == 0f) Mixer.Here.Play("Hung groans", Crew.Now.Bodies[body].transform.position, 0.7f).pitch = Crew.Now.Bodies[body].Physique.Pitch;
        }
        man.Stands.Read(man.Walker);
        Freeing.Rise(man.Now, man.Hit, man.Stands, man.Walker, Crew.Now.Bodies[body].transform.position + Vector3.up * Freeing.OnFloor, man.Faces, Moment(man.Since, left));
        if (man.HasLanded && left > LordRules.Rises) Breathe(man);
        man.Now.Put(man.Walker);
        if (isMine) See(man, left, delta);
    }

    // On the clock of Freeing.Rise: lands, rolls over, lies there, and stands up in the last seconds.
    static float Moment(float since, float left)
    {
        const float lies = Freeing.Lowers + Freeing.Rolls;
        if (left <= LordRules.Rises) return lies + (1f - left / LordRules.Rises) * (Freeing.Kneels + Freeing.Stands);
        return since < LordRules.Flies ? since / LordRules.Flies * Freeing.Lowers : Mathf.Min(lies - 0.001f, Freeing.Lowers + since - LordRules.Flies);
    }

    static void Breathe(Man man)
    {
        float breath = Mathf.Sin(man.Since * 3.4f);
        man.Now.Turn *= Quaternion.Euler(breath * 1.4f, 0f, 0f);
        man.Now.Head *= Quaternion.Euler(-breath * 2f, Mathf.Sin(man.Since * 0.9f) * 9f, 0f);
    }

    // Only whoever plays here: over an arc to where the host found floor. The others see it because his own computer tells them.
    void Fly(float t)
    {
        RoomSpot lands = LordHunt.Now.State.Lands[Crew.Now.Me];
        // Hit in a doorway he can be drawn in the next room already.
        Vector3 to = House.Now.World(lands), start = House.Now.World(House.Now.IsPlaced(from.Room) ? from : lands);
        if (t >= 1f && (Mine.transform.position - to).sqrMagnitude < 0.01f) return;
        Mine.Place(Vector3.Lerp(start, to, t) + Vector3.up * (High * 4f * t * (1f - t) + 0.03f), Mine.transform.eulerAngles.y, Mine.State.Up);
    }

    // His eyes go down with his head; the mouse still turns them.
    void See(Man man, float left, float delta)
    {
        if (!hasView) return;
        float stands = Mathf.SmoothStep(0f, 1f, 1f - left / LordRules.Rises), lies = Mathf.Clamp01(man.Since / LordRules.Flies) * (1f - stands);
        Vector3 own = Freeing.Eye(man.Now, man.Walker), up = Mine.transform.position + Vector3.up * Mine.EyeHeight;
        eye = Vector3.Lerp(eye, own, 1f - Mathf.Exp(-EyesSoft * delta));
        eye.y = Mathf.Max(eye.y, Mine.transform.position.y + 0.22f);
        Vector3 at = Vector3.Lerp(eye, up, stands);
        Mine.EyeAt = at;
        Mine.Eye.SetPositionAndRotation(at, Quaternion.Euler(-Mine.State.Up, Mine.transform.eulerAngles.y, Settings.CalmCamera.IsOn ? 0f : Rolled * lies));
        if (man.HasLanded && left > LordRules.Rises) Mine.Tell(LordHunt.Now.CatchesOf(Crew.Now.Me) == LordHunt.Now.State.Lives - 1 ? $"You get up in {left - LordRules.Rises:0}. Once more and he kills you." : $"You get up in {left - LordRules.Rises:0}. A friend can pull you up.");
    }
}
