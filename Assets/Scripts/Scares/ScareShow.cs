using System;
using System.Collections;
using UnityEngine;

// Shows a scare on this machine, with its sound where it happens. Nothing here touches the camera. After NpcBody, for the flash.
[DefaultExecutionOrder(41)]
public class ScareShow : MonoBehaviour
{
    [Serializable]
    public struct Portrait
    {
        public Renderer[] Straight, Turned;
        // On the floor in front of it.
        public Transform Foot;
    }

    // From the start of a blink until it is surely black.
    public const float Black = 0.25f;
    // Its place lies within the wall; this far in front of it the corridor begins.
    public const float BeforeFace = 0.32f;
    const float RunSpeed = 5.2f, Upstairs = 5.4f, DropBy = 0.5f, KnockPause = 0.38f;
    const int MostDrops = 3;
    static readonly Vector3 RunFrom = new Vector3(11.7f, Upstairs, 18.4f), RunTo = new Vector3(11.7f, Upstairs, 1.6f);

    public NetStage Net;
    public Stage Stage;
    public HostActor Host;
    public GameObject Towels; // in his hands
    public Transform Hall;
    public Gait Somebody;
    public Transform Chandelier, Bell;
    public Portrait[] Portraits;
    public Transform CrackHinge, CrackFace;
    public GameObject CrackChain;
    public Transform BedEdge, Hand; // z points out from under the bed
    public Transform Wardrobe;
    public Transform[] Tags;
    public NpcBody Tourist;

    ScareCall flash;
    Coroutine host;
    Quaternion crackOpen;
    Vector3 crackOut;
    float flashUntil;
    int drops;

    public bool IsFaceThere { get; private set; }
    public bool IsHandOut { get; private set; }
    public bool IsPortraitTurned { get; private set; }
    public bool IsSomebodyOut => Somebody.gameObject.activeSelf || Time.time < flashUntil;
    public bool CanDrop => drops < MostDrops;

    Player Me => Net.Me;

    void Awake() => (crackOpen, crackOut) = (CrackHinge.localRotation, CrackFace.localPosition);

    public static bool IsHost(Scare what) => what == Scare.HostIsClose || what == Scare.HostFarAway || what == Scare.Towel;

    public void Play(ScareCall call)
    {
        if (call.Victim != ScareRules.Both && Net.Bodies[call.Victim] != Me) return;
        if (call.IsOver)
        {
            if (IsHost(call.What)) LoseHost();
            else StartCoroutine(PullBack(call));
            return;
        }
        switch (call.What)
        {
            case Scare.DoorSlams:
                Net.Doors[call.Which].Hurry();
                StartCoroutine(Later(Door.SlamTime, () => Sound("Door slams", call.Place)));
                break;
            case Scare.HostIsClose:
            case Scare.HostFarAway:
            case Scare.Towel: host = StartCoroutine(ShowHost(call)); break;
            case Scare.ChandelierDrops: StartCoroutine(Drop(call)); break;
            case Scare.GalleryRunner: StartCoroutine(Run(call)); break;
            case Scare.FaceInCrack:
                (IsFaceThere, CrackFace.localPosition) = (true, crackOut);
                CrackFace.gameObject.SetActive(true);
                break;
            // The camera needs a moment and a half.
            case Scare.FlashFigure: (flash, flashUntil) = (call, Time.time + 3f); break;
            case Scare.PortraitTurns: StartCoroutine(TurnPortrait(call)); break;
            case Scare.FriendsSteps: StartCoroutine(StepBehind(call)); break;
            case Scare.Breath: Sound("Breath behind", call.Place); break;
            case Scare.NameTag: StartCoroutine(Whisper(call)); break;
            case Scare.HandUnderBed: StartCoroutine(Reach(call)); break;
            case Scare.GhostTug:
                Vector3 way = call.Place - Me.transform.position;
                way.y = 0f;
                Me.Nudge(way.normalized * 1.6f);
                Sound("Chain tightens", call.Place, 0.8f);
                break;
            case Scare.WardrobeKnocks: StartCoroutine(KnockFrom(call, 0f)); break;
            case Scare.WardrobeAnswers: StartCoroutine(KnockFrom(call, 1.1f)); break;
            // Only here: on the other computer the handle never moved.
            case Scare.HandleTried: Net.Doors[call.Which].Try(); break;
            case Scare.BellRings: Sound("Bell", call.Place, 0.8f); break;
            default: throw new ArgumentOutOfRangeException(nameof(call));
        }
    }

    void Update()
    {
        if (Time.time >= flashUntil || !Tourist.Flash.enabled) return;
        // In the light of the flash there is one more of you, and in the next picture not.
        flashUntil = 0f;
        Somebody.Crouch = 0f;
        Somebody.transform.SetPositionAndRotation(flash.Place, Quaternion.Euler(0f, flash.Turn, 0f));
        Somebody.gameObject.SetActive(true);
        Sound("Scare jumps", flash.Place + Vector3.up * 1.6f, 0.8f);
        StartCoroutine(Later(0.07f, () => Somebody.gameObject.SetActive(false)));
    }

    static void Sound(string name, Vector3 place, float loudness = 1f) => Mixer.Here.Play(name, place, loudness);

    static IEnumerator Later(float seconds, Action then)
    {
        yield return new WaitForSeconds(seconds);
        then();
    }

    IEnumerator ShowHost(ScareCall call)
    {
        Host.Elsewhere = new HostActor.Standing { At = call.Place, Turn = call.Turn };
        Towels.SetActive(call.What == Scare.Towel);
        Sound(call.What == Scare.HostFarAway ? "Creak" : "Breath behind", call.Place + Vector3.up * 1.6f);
        if (call.What != Scare.HostIsClose) yield break;
        // The blow comes with the look, not with him.
        while (!Sight.Sees(Me.Eye, call.Place) || !Scares.IsAhead(Me, call.Place + Vector3.up * 1.6f, 40f)) yield return null;
        Sound("Scare jumps", call.Place + Vector3.up * 1.8f);
    }

    void LoseHost()
    {
        if (host != null) StopCoroutine(host);
        Host.Elsewhere = null;
        Towels.SetActive(false);
    }

    // The mount comes loose: half a metre, and then it holds after all.
    IEnumerator Drop(ScareCall call)
    {
        drops++;
        Sound("Chandelier drops", call.Place);
        Vector3 from = Chandelier.localPosition, to = from + Vector3.down * DropBy;
        for (float t = 0f; Chandelier.localPosition != to; t += Time.deltaTime)
        {
            Chandelier.localPosition = Vector3.MoveTowards(from, to, 4.9f * t * t);
            yield return null;
        }
        Quaternion rest = Chandelier.localRotation;
        for (float t = 0f; t < 14f; t += Time.deltaTime)
        {
            float much = Mathf.Exp(-t * 0.3f) * Mathf.Clamp01(14f - t);
            Chandelier.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.45f) * 2.4f * much, 0f, Mathf.Sin(t * 1.45f) * 1.3f * much) * rest;
            yield return null;
        }
        Chandelier.localRotation = rest;
    }

    // Comes up from behind the rail, runs, and ducks behind it again.
    IEnumerator Run(ScareCall call)
    {
        const float duck = 0.35f;
        Vector3 side = new Vector3(call.Which, 1f, 1f), from = Hall.TransformPoint(Vector3.Scale(RunFrom, side)), to = Hall.TransformPoint(Vector3.Scale(RunTo, side));
        Transform body = Somebody.transform;
        body.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        Somebody.Crouch = 1f;
        Somebody.gameObject.SetActive(true);
        float length = Vector3.Distance(from, to), untilStep = 0f;
        for (float gone = 0f; gone < length;)
        {
            float moved = RunSpeed * Time.deltaTime;
            (gone, untilStep) = (gone + moved, untilStep - moved);
            body.position = Vector3.MoveTowards(from, to, gone);
            Somebody.Crouch = Mathf.Clamp01(1f - Mathf.Min(gone, length - gone) / (RunSpeed * duck));
            if (untilStep <= 0f)
            {
                untilStep = 1.3f;
                Mixer.Here.Step(body.position, 1f);
            }
            yield return null;
        }
        Somebody.gameObject.SetActive(false);
        yield return new WaitForSeconds(0.8f);
        Sound("Creak", to, 0.6f);
    }

    // Seen: gone, and the door shuts behind it. Never seen: it was not there.
    IEnumerator PullBack(ScareCall call)
    {
        const float away = 0.16f, shut = 0.28f;
        if (call.Which == 1)
        {
            Sound("Scare jumps", call.Place, 0.9f);
            Vector3 back = crackOut + new Vector3(0.06f, 0f, -0.2f);
            for (float t = 0f; t < away; t += Time.deltaTime)
            {
                CrackFace.localPosition = Vector3.Lerp(crackOut, back, t / away);
                yield return null;
            }
        }
        CrackFace.gameObject.SetActive(false);
        if (call.Which == 1)
        {
            CrackChain.SetActive(false);
            yield return Swing(Quaternion.identity, shut);
            Sound("Door shuts", call.Place, 0.35f);
            yield return new WaitForSeconds(25f);
            Sound("Creak", call.Place, 0.4f);
            yield return Swing(crackOpen, 3f);
            CrackChain.SetActive(true);
        }
        IsFaceThere = false;
    }

    IEnumerator Swing(Quaternion to, float time)
    {
        Quaternion from = CrackHinge.localRotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            CrackHinge.localRotation = Quaternion.Slerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        CrackHinge.localRotation = to;
    }

    // Looks away until you have seen it. When you come back with your friend it looks at you both as always.
    IEnumerator TurnPortrait(ScareCall call)
    {
        Portrait portrait = Portraits[call.Which];
        IsPortraitTurned = true;
        Turn(portrait, true);
        Sound("Canvas creaks", call.Place, 0.8f);
        float seen = 0f, hidden = 0f;
        for (float t = 0f; hidden < 1.5f || seen < 0.8f && t < 90f; t += Time.deltaTime)
        {
            bool isSeen = Sight.Sees(Me.Eye, portrait.Foot.position);
            if (isSeen && Scares.IsAhead(Me, call.Place, 25f)) seen += Time.deltaTime;
            hidden = isSeen ? 0f : hidden + Time.deltaTime;
            yield return null;
        }
        Turn(portrait, false);
        IsPortraitTurned = false;
    }

    static void Turn(Portrait portrait, bool isTurned)
    {
        foreach (Renderer part in portrait.Straight) part.enabled = !isTurned;
        foreach (Renderer part in portrait.Turned) part.enabled = isTurned;
    }

    // In the pace of somebody who walks along with you, and one step too many.
    static IEnumerator StepBehind(ScareCall call)
    {
        Vector3 way = Quaternion.Euler(0f, call.Turn, 0f) * Vector3.back;
        for (int i = 0; i < 6; i++)
        {
            Mixer.Here.Step(call.Place + way * Mathf.Lerp(3f, 1.1f, i / 5f), 0.55f);
            yield return new WaitForSeconds(i == 4 ? 1.3f : 0.5f);
        }
    }

    IEnumerator Whisper(ScareCall call)
    {
        Sound("Host close", call.Place);
        Stage.Read(Lines.All[Lines.ById("scare.tag.1")], 0);
        Transform tag = Tags[call.Which];
        Quaternion rest = tag.localRotation;
        for (float t = 0f; t < 4f; t += Time.deltaTime)
        {
            tag.localRotation = rest * Quaternion.Euler(0f, 0f, Mathf.Sin(t * 7f) * 16f * Mathf.Exp(-t * 0.9f));
            yield return null;
        }
        tag.localRotation = rest;
    }

    // Finds the shoe, pats it twice as you would a dog, and goes home.
    IEnumerator Reach(ScareCall call)
    {
        const float hidden = -0.45f;
        IsHandOut = true;
        float across = BedEdge.InverseTransformPoint(call.Place).x, far = Mathf.Clamp(BedEdge.InverseTransformPoint(Me.transform.position).z - 0.3f, 0.05f, 0.65f);
        void Put(float z, float up) => Hand.localPosition = new Vector3(across, 0.05f + up, z);
        Put(hidden, 0f);
        Hand.gameObject.SetActive(true);
        Sound("Cloth slides", call.Place, 0.7f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.3f)
        {
            Put(Mathf.Lerp(hidden, far, Mathf.SmoothStep(0f, 1f, t)), 0.04f * Mathf.Sin(t * Mathf.PI));
            yield return null;
        }
        for (int pat = 0; pat < 2; pat++)
        {
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                Put(far, 0.09f * Mathf.Sin(t * Mathf.PI));
                yield return null;
            }
            Sound("Shoe pat", Hand.position);
        }
        yield return new WaitForSeconds(0.7f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.7f)
        {
            Put(Mathf.Lerp(far, hidden, Mathf.SmoothStep(0f, 1f, t)), 0f);
            yield return null;
        }
        Hand.gameObject.SetActive(false);
        IsHandOut = false;
    }

    // As often as you did. After three or more there is one that you did not knock.
    static IEnumerator KnockFrom(ScareCall call, float after)
    {
        yield return new WaitForSeconds(after);
        for (int i = 0; i < call.Which; i++)
        {
            Sound("Wood knock", call.Place, 0.8f);
            yield return new WaitForSeconds(KnockPause);
        }
        if (call.What == Scare.WardrobeKnocks || call.Which < 3) yield break;
        yield return new WaitForSeconds(1.2f);
        Sound("Wood knock", call.Place, 0.45f);
    }
}
