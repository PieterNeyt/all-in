using System;
using UnityEngine;

[Serializable]
public class CryptState
{
    // How often every bell rang.
    public int[] Rings = new int[0];
}

[Serializable]
public struct CryptAsk
{
    public int Which;
}

// The crypt. Six guests sleep with a cord in their hand: whoever walks into one rings for service, and that is heard far away.
// They snore, and hold their breath when he is near: when it is quiet, hide. Only the bells are the same on every computer, the rest is seen and heard.
public class CryptSleepers : Post<CryptState, CryptAsk>
{
    // Further than a welder (12): he comes from two rooms away, not from the other end of the castle.
    const float Carries = 22f, RingAgain = 2.5f, Swings = 2.2f, SwingTurn = 38f, SwingsPerSecond = 2.6f;
    // Metres of floor between him and whoever listens, with ShutDoor for a door that is shut. A bell keeps them quiet for a while too.
    const float HoldsBreath = 13f, ShutDoor = 5f, QuietAfter = 7f, WakesFor = 3f, Rises = 26f, Breathes = 0.09f, Soft = 0.32f;
    const float TurnsHead = 70f, HeadSpeed = 55f, LooksAfter = 1.2f;

    // Out of his own window, to look in at his neighbour.
    static readonly Vector3 Leans = new Vector3(0.04f, 0.01f, 0.17f);

    public int Number;
    public Room Room;
    // Of every sleeper: the cord in the room, his bell, and the parts of him that move.
    public Vector3[] From, To;
    public Transform[] Bells, Heads, Blankets;
    // He shares the double room, and turns to whoever comes in.
    public Transform GuestHead;
    public HidePlace Shared;

    Quaternion[] rest, hang;
    Quaternion guestRest;
    Vector3 guestAt;
    int[] rung;
    bool[] isAgainst;
    float[] since, untilRing, breath, pace;
    float untilLook, quiet, breathing = 1f, guestTurn, sharedFor;
    bool isKnown;

    protected override string Line => "crypt";

    void Awake()
    {
        int count = From.Length;
        guestAt = GuestHead.localPosition;
        State.Rings = new int[count];
        (rung, isAgainst, since, untilRing, breath, pace) = (new int[count], new bool[count], new float[count], new float[count], new float[count], new float[count]);
        (rest, hang, guestRest) = (Array.ConvertAll(Heads, h => h.localRotation), Array.ConvertAll(Bells, b => b.localRotation), GuestHead.localRotation);
        for (int i = 0; i < count; i++)
        {
            since[i] = 100f;
            // No two in step.
            (breath[i], pace[i]) = (i * 0.37f % 1f, 3.4f + i * 0.71f % 1.3f);
        }
    }

    protected override void Judge(CryptAsk ask, int body)
    {
        State.Rings[ask.Which]++;
        Changed();
    }

    // What rang before somebody came in is over.
    protected override void Heard(CryptState before)
    {
        if (before == null) rung = (int[])State.Rings.Clone();
    }

    protected override void Update()
    {
        base.Update();
        bool isSeen = House.Now.IsPlaced(Number);
        for (int i = 0; i < From.Length; i++)
        {
            since[i] += Time.deltaTime;
            untilRing[i] -= Time.deltaTime;
            if (rung[i] != State.Rings[i])
            {
                (rung[i], since[i], quiet) = (State.Rings[i], 0f, QuietAfter);
                if (isSeen) Mixer.Here.Play("Crypt bell", Bells[i].position, 0.9f).pitch = 1.12f - 0.05f * i;
            }
        }
        if (!isSeen) return;
        if (House.Now.Here == Number) Walk();
        Sleep();
        Share();
    }

    // ---- Walking into a cord, on the computer of whoever does

    void Walk()
    {
        Player me = Crew.Now.Mine;
        Vector3 feet = Room.transform.InverseTransformPoint(me.transform.position);
        BodyState body = me.State;
        float tall = Mathf.Lerp(me.Physique.Tall, me.Physique.Low, body.Crouched);
        bool isFree = me.HasControl && !Hunter.Now.IsHidden(Crew.Now.Me);
        for (int i = 0; i < From.Length; i++)
        {
            bool was = isAgainst[i];
            isAgainst[i] = isFree && CryptCords.Touches(From[i], To[i], feet, tall, me.Physique.Radius);
            if (!isAgainst[i] || was || untilRing[i] > 0f) continue;
            untilRing[i] = RingAgain;
            Hunter.Now.Noise(new RoomSpot(Number, feet), Carries);
            Ask(new CryptAsk { Which = i });
        }
    }

    // ---- What is seen and heard

    bool IsHeNear()
    {
        HunterState him = Hunter.Now.State;
        if (him.Mood == HunterMood.Away) return false;
        return him.At.Room == Number || House.Now.Hear(him.At, out _, out float length, out int shut) && length + shut * ShutDoor < HoldsBreath;
    }

    void Sleep()
    {
        untilLook -= Time.deltaTime;
        quiet -= Time.deltaTime;
        if (untilLook <= 0f)
        {
            untilLook = 0.25f;
            if (IsHeNear()) quiet = Mathf.Max(quiet, 1.5f);
        }
        breathing = Mathf.MoveTowards(breathing, quiet > 0f ? 0f : 1f, Time.deltaTime * (quiet > 0f ? 4f : 0.5f));
        for (int i = 0; i < From.Length; i++)
        {
            if (breathing > 0f && (breath[i] += Time.deltaTime / pace[i]) >= 1f)
            {
                breath[i] -= 1f;
                if (quiet <= 0f) Mixer.Here.Play("Crypt snore", Heads[i].position, Soft).pitch = 0.86f + 0.07f * i;
            }
            Blankets[i].localScale = new Vector3(1f, 1f + Breathes * breathing * Mathf.Sin(Mathf.PI * Mathf.Clamp01(breath[i] * 1.6f)), 1f);
            // Who is rung for looks up for a moment, with the mask still on.
            float up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since[i] * 3f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(WakesFor - since[i]));
            Heads[i].localRotation = Quaternion.Euler(Rises * up, 0f, 0f) * rest[i];
            float left = Mathf.Clamp01(1f - since[i] / Swings);
            Bells[i].localRotation = hang[i] * Quaternion.Euler(Mathf.Sin(since[i] * SwingsPerSecond * 2f * Mathf.PI) * SwingTurn * left * left, 0f, 0f);
        }
    }

    // Not at once: first it is dark, then he moves.
    void Share()
    {
        sharedFor = Hunter.Now.IsTaken(Shared) ? sharedFor + Time.deltaTime : 0f;
        float wanted = sharedFor > LooksAfter ? TurnsHead : 0f;
        if (guestTurn == 0f && wanted > 0f && Hunter.Now.IsHidden(Crew.Now.Me)) Mixer.Here.Play("Breath", GuestHead.position, 0.35f);
        guestTurn = Mathf.MoveTowards(guestTurn, wanted, HeadSpeed * Time.deltaTime);
        GuestHead.localRotation = Quaternion.Euler(0f, guestTurn, 0f) * guestRest;
        GuestHead.localPosition = guestAt + Leans * Mathf.SmoothStep(0f, 1f, guestTurn / TurnsHead);
    }
}
