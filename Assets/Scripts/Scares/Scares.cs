using System;
using System.Collections;
using UnityEngine;

// When and where something scares somebody. On the machine that decides ScareRules says when, and here is looked up whether and where
// it can be done; ScareShow does it on every machine. After the bodies and the flash of the tourist.
[DefaultExecutionOrder(40)]
public class Scares : MonoBehaviour
{
    const float CalmAfter = 4f, Running = 3.2f, Standing = 0.25f;
    static bool isOn = true;
    static float Adds = 0.45f, HostClose = 2.4f;

    public NetStage Net;
    public Teller Story;
    public ScareShow Show;
    public GameObject Figure; // of Unease: he cannot be in two places
    public Room Hall, Arched;
    public Transform[] HostSpots;

    public static Scares Here { get; private set; }

    readonly float[] calm = new float[2], looking = new float[2];
    ScareRules rules;
    NpcAct wasDoing;
    float tension, untilAnswer, untilAskHand;
    int told = -1, knocks;
    bool isSilent, isHostAway, isGuestFewer;
    bool? toldFewer;
    string note = "";

    Player Me => Net.Me;
    static bool IsFewer => !Settings.JumpScares.IsOn;

    void Awake() => Here = this;

    void OnDestroy()
    {
        if (Here == this) Here = null;
    }

    void Start()
    {
        rules = new ScareRules(Environment.TickCount, (what, victim) => Find(what, victim) != null);
        Tune.Toggle("Scares/On", () => isOn, v => isOn = v, this);
        Tune.Text("Scares/Now", () => $"{rules.Now}  {rules.Tension:0.00}  {rules.Last}  {note}", this);
        Tune.Slider("Scares/Music gets worse by", () => Adds, v => Adds = v, 0f, 1f);
        Tune.Slider("Scares/Host stands at (m)", () => HostClose, v => HostClose = v, 1.6f, 6f);
        Tune.Slider("Scares/Rest between big ones (s)", () => ScareRules.BigRest, v => ScareRules.BigRest = v, ScareRules.LeastRest, 600f);
        Tune.Slider("Scares/Build-up, shortest (s)", () => ScareRules.BuildShort, v => ScareRules.BuildShort = v, 5f, 300f);
        Tune.Slider("Scares/Build-up, longest (s)", () => ScareRules.BuildLong, v => ScareRules.BuildLong = v, 5f, 300f);
        Tune.Slider("Scares/Small ones, soonest (s)", () => ScareRules.SmallShort, v => ScareRules.SmallShort = v, 5f, 300f);
        Tune.Slider("Scares/Small ones, latest (s)", () => ScareRules.SmallLong, v => ScareRules.SmallLong = v, 5f, 300f);
        foreach (Scare what in Enum.GetValues(typeof(Scare))) Tune.Button($"Scares/{(ScareRules.IsJump(what) ? "Jump" : ScareRules.IsBig(what) ? "Big" : "For me alone")}/{what}", () => Try(what), this);
    }

    // From the dev menu: at once, whatever the rules say, but only where it can be done.
    void Try(Scare what)
    {
        ScareCall? call = Find(what, ScareRules.IsBig(what) ? ScareRules.Both : Array.IndexOf(Net.Bodies, Me));
        note = call == null ? $"{what} cannot be done here now" : "";
        if (call == null) return;
        if (Session.Decides) Send(call.Value);
        else Show.Play(call.Value);
    }

    void Update()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        if (Session.Decides) Direct(delta);
        else if (NetWorld.Now != null && NetWorld.Now.Scene == Net.Scene && toldFewer != IsFewer)
        {
            toldFewer = IsFewer;
            NetWorld.Now.FewerScaresRpc(IsFewer);
        }
        // Stage has just put it back to what the chapter wants.
        Mixer.Here.Danger = Mathf.Min(1f, Mixer.Here.Danger + tension * Adds);
        if (isSilent) Mixer.Here.Hold(0.3f);
        CountKnocks(delta);
    }

    // ---- When: only on the machine that decides ----

    void Direct(float delta)
    {
        for (int i = 0; i < 2; i++) calm[i] = Net.Bodies[i].Speed.magnitude > Running || Net.Bodies[i].InAir ? 0f : calm[i] + delta;
        // The story needs him itself.
        if (isHostAway && Story.State.IsHostWalking) EndHost();
        if (!isOn)
        {
            Tell(0f, false);
            return;
        }
        ScareRules.Moment moment = Moment();
        Give(rules.Step(delta, moment));
        Tell(rules.Tension, rules.Now == ScareRules.Phase.Top);

        NpcAct doing = Show.Tourist.Act;
        if (doing == NpcAct.Photo && wasDoing != NpcAct.Photo) Give(rules.Ask(Scare.FlashFigure, ScareRules.Both, moment));
        wasDoing = doing;

        untilAskHand -= delta;
        for (int i = 0; i < 2; i++)
        {
            looking[i] = IsLookingUnder(Net.Bodies[i]) ? looking[i] + delta : 0f;
            if (looking[i] < 1f || untilAskHand > 0f) continue;
            untilAskHand = 3f;
            Give(rules.Ask(Scare.HandUnderBed, i, moment));
        }
    }

    ScareRules.Moment Moment() => new ScareRules.Moment
    {
        IsBusy = isHostAway || !Me.HasControl || Story.State.IsHeld || Story.State.IsHushed || Story.State.Chapter == Chapter.End || !Story.IsQuiet || Mixer.IsTalking(),
        IsFirstCalm = calm[0] > CalmAfter, IsSecondCalm = calm[1] > CalmAfter,
        IsFewer = IsFewer || isGuestFewer && !Net.Partner.enabled,
    };

    void Tell(float now, bool isQuiet)
    {
        (tension, isSilent) = (now, isQuiet);
        int packed = ScareNet.Pack(now, isQuiet);
        if (packed == told || NetWorld.Now == null) return;
        told = packed;
        NetWorld.Now.Set(ScareNet.FactName, packed);
    }

    // What the host told, on the other computer.
    public void Hear(int packed) => (tension, isSilent) = ScareNet.Unpack(packed);

    public void AskFewer(bool isFewer) => isGuestFewer = isFewer;

    void Give(ScareRules.Order? order)
    {
        if (order != null) Send(Find(order.Value.What, order.Value.Victim).Value);
    }

    void Send(ScareCall call)
    {
        if (call.What == Scare.DoorSlams) Net.Doors[call.Which].Slam();

        ScareNet.Send(call);
        Show.Play(call);
        if (ScareShow.IsHost(call.What)) StartCoroutine(LeadHost(call));
        if (call.What == Scare.FaceInCrack) StartCoroutine(LeadFace(call));
        if (call.What == Scare.DoorSlams || call.What == Scare.ChandelierDrops) NpcCast.Hear("bang", call.Place, 0.9f);
    }

    // He goes when nobody looks. Whoever keeps looking gets the dark again, never within a second of the light.
    IEnumerator LeadHost(ScareCall call)
    {
        isHostAway = true;
        // He is there before anybody looks. Never looked at: gone again.
        for (float t = 0f; t < 10f && isHostAway && !IsInView(call.Place); t += Time.deltaTime) yield return null;
        if (call.What == Scare.Towel)
        {
            yield return new WaitForSeconds(1.6f);
            if (!isHostAway) yield break;
            Lines.Entry entry = Lines.All[Lines.ById("scare.towel.1")];
            Voice.Of(Speaker.Host).Say(entry, 0, 1f);
            // NetWorld brings it to the other computer.
            StoryLinks.Chat(entry, 0);
            yield return new WaitForSeconds(3f);
        }
        float hidden = 0f;
        for (float t = 0f; t < (call.What == Scare.HostIsClose ? 1.5f : 8f) && isHostAway; t += Time.deltaTime)
        {
            bool isSeen = Sees(call.Place) || Story.State.IsHostHere && Sees(Story.State.HostAt);
            hidden = isSeen || t < 1f ? 0f : hidden + Time.deltaTime;
            if (hidden > 0.4f) break;
            yield return null;
        }
        if (!isHostAway) yield break;
        if (hidden <= 0.4f)
        {
            Story.State.Blinks++;
            yield return new WaitForSeconds(ScareShow.Black);
        }
        if (isHostAway) EndHost();
    }

    void EndHost()
    {
        isHostAway = false;
        End(new ScareCall { What = Scare.HostFarAway });
    }

    // It pulls back as soon as somebody has really seen it.
    IEnumerator LeadFace(ScareCall call)
    {
        float seen = 0f;
        for (float t = 0f; t < 40f && seen < 0.3f; t += Time.deltaTime)
        {
            if (Array.Exists(Net.Bodies, b => IsHuman(b) && IsAhead(b, call.Place, 24f) && IsClear(b.Eye.position, call.Place))) seen += Time.deltaTime;
            yield return null;
        }
        End(new ScareCall { What = Scare.FaceInCrack, Which = seen >= 0.3f ? 1 : 0, Place = call.Place });
    }

    void End(ScareCall call)
    {
        (call.Scene, call.Victim, call.IsOver) = (Net.Scene, ScareRules.Both, true);
        ScareNet.Send(call);
        Show.Play(call);
    }

    // ---- Where: null when it cannot be done now ----

    ScareCall? Find(Scare what, int victim)
    {
        Player who = victim < 0 ? null : Net.Bodies[victim], other = victim < 0 ? null : Net.Bodies[1 - victim];
        // The computer is not afraid.
        if (who != null && !IsHuman(who)) return null;
        ScareCall? At(Vector3 place, int which = 0, float turn = 0f) => new ScareCall { Scene = Net.Scene, What = what, Victim = victim, Place = place, Turn = turn, Which = which };
        switch (what)
        {
            case Scare.DoorSlams:
                // The other doors belong to the story.
                int slams = Array.FindIndex(Net.Doors, d => d.ShutsAfter > 0f && d.Now.IsOpen && !d.IsSomebodyIn() && !Sees(d.transform.position) && IsNear(d.transform.position, 2f, 12f));
                return slams < 0 ? null : At(Net.Doors[slams].transform.position + Vector3.up * 1.4f, slams);
            case Scare.HostFarAway:
                if (!IsHostFree()) return null;
                Transform best = null;
                foreach (Transform spot in HostSpots)
                    if (IsNear(spot.position, 7f, 22f) && !Sees(spot.position) && Array.Exists(Net.Bodies, b => IsHuman(b) && IsClear(b.Eye.position, spot.position + Vector3.up * 1.6f)) && (best == null || Away(spot.position) > Away(best.position))) best = spot;
                return best == null ? null : At(best.position, 0, Towards(best.position, Nearest(best.position)));
            case Scare.HostIsClose:
            case Scare.Towel:
                if (!IsHostFree() || !(Behind(what == Scare.Towel ? 1.7f : HostClose) is Vector3 close)) return null;
                return At(close, 0, Towards(close, Nearest(close)));
            case Scare.ChandelierDrops:
                return Show.CanDrop && AreAllBelow() ? At(Show.Chandelier.position + Vector3.down * 4.6f) : null;
            case Scare.GalleryRunner:
                if (Show.IsSomebodyOut || !AreAllBelow()) return null;
                // On the side where you do not look.
                Player listener = Array.Find(Net.Bodies, IsHuman);
                return At(Hall.transform.position, Vector3.Dot(listener.Eye.forward, Hall.transform.right) > 0f ? -1 : 1);
            case Scare.FaceInCrack:
                Vector3 face = Show.CrackFace.position, before = face + Show.CrackFace.forward * 0.6f;
                before.y = Arched.transform.position.y;
                return !Show.IsFaceThere && IsNear(face, 0.8f, 14f) && Array.Exists(Net.Bodies, b => IsHuman(b) && IsIn(Arched, b)) && !Sees(before) ? At(face + Show.CrackFace.forward * ScareShow.BeforeFace) : null;
            case Scare.FlashFigure:
                if (Show.Tourist.Act != NpcAct.Photo || Show.IsSomebodyOut) return null;
                Transform camera = Show.Tourist.transform;
                foreach (float turn in new[] { 18f, -18f, 32f, -32f })
                {
                    Vector3? stands = Sight.Floor(camera.position + Quaternion.Euler(0f, turn, 0f) * camera.forward * 3.2f);
                    if (stands != null && Sight.IsFree(camera.position, stands.Value) && Away(stands.Value) > 0.9f && IsInView(stands.Value)) return At(stands.Value, 0, Towards(stands.Value, camera));
                }
                return null;

            case Scare.PortraitTurns:
                if (Show.IsPortraitTurned) return null;
                int hangs = Array.FindIndex(Show.Portraits, p => IsWithin(who, p.Foot.position, 2f, 9f) && !Sight.Sees(who.Eye, p.Foot.position));
                return hangs < 0 ? null : At(Show.Portraits[hangs].Foot.position + Vector3.up * 2f, hangs);
            case Scare.FriendsSteps:
                // You have to see that it is not your friend.
                Vector3 behind = who.transform.position - who.transform.forward * 3f;
                return other.Speed.magnitude < Standing && IsAhead(who, other.Eye.position, 45f) && IsWithin(who, other.transform.position, 0f, 7f) && Sight.Floor(behind) != null && Sight.IsFree(who.transform.position, behind)
                    ? At(who.transform.position, 0, who.transform.eulerAngles.y) : null;
            case Scare.Breath:
                Vector3 neck = who.Eye.position - who.transform.forward * 0.45f;
                return who.Speed.magnitude < Standing && Vector3.Distance(other.Eye.position, neck) > 1.3f && IsClear(who.Eye.position, neck) ? At(neck) : null;
            case Scare.NameTag:
                int tag = who.Who == Speaker.Nerd ? 0 : 1;
                Vector3 hook = Show.Tags[tag].position;
                return IsWithin(who, hook + Vector3.down * 1.5f, 0f, 2.4f) && IsAhead(who, hook, 60f) && IsClear(who.Eye.position, hook + Show.Tags[tag].forward * 0.3f) ? At(hook, tag) : null;
            case Scare.HandUnderBed:
                return !Show.IsHandOut && IsLookingUnder(who) ? At(Show.BedEdge.TransformPoint(Show.BedEdge.InverseTransformPoint(who.transform.position).x, 0f, 0f)) : null;
            case Scare.GhostTug:
                Vector3 between = (who.transform.position + other.transform.position) / 2f;
                return Net.Chain.IsOn && who.Speed.magnitude < Standing && other.Speed.magnitude < Standing && IsWithin(who, other.transform.position, 0.9f, 3f) ? At(between + Vector3.up * 0.7f) : null;
            case Scare.WardrobeKnocks:
            case Scare.WardrobeAnswers:
                Transform wardrobe = Show.Wardrobe;
                return IsWithin(who, wardrobe.position, 0f, 5f) && IsClear(who.Eye.position, wardrobe.position + wardrobe.forward * 0.8f) ? At(wardrobe.position, what == Scare.WardrobeKnocks ? 3 : knocks) : null;
            case Scare.HandleTried:
                int tried = Array.FindIndex(Net.Doors, d => d.IsShut && IsWithin(who, d.transform.position, 2f, 8f) && !IsAhead(who, d.transform.position + Vector3.up, 60f));
                return tried < 0 ? null : At(Net.Doors[tried].transform.position + Vector3.up, tried);
            case Scare.BellRings:
                Vector3 bell = Show.Bell.position;
                return IsIn(Hall, who) && IsWithin(who, bell, 5f, 22f) && !IsWithin(other, bell, 0f, 4f) ? At(bell) : null;
            default: throw new ArgumentOutOfRangeException(nameof(what));
        }
    }

    bool IsHuman(Player body) => body == Me || !Net.Partner.enabled;

    // Close enough for one of them, and too close to nobody.
    bool IsNear(Vector3 place, float least, float most) => Away(place) > least && Away(place) < most;

    float Away(Vector3 place) => Vector3.Distance(Nearest(place).position, place);

    static bool IsWithin(Player who, Vector3 place, float least, float most)
    {
        float far = Vector3.Distance(who.transform.position, place);
        return far >= least && far <= most;
    }

    Transform Nearest(Vector3 place)
    {
        Transform nearest = null;
        foreach (Player body in Net.Bodies)
            if (IsHuman(body) && (nearest == null || (body.transform.position - place).sqrMagnitude < (nearest.position - place).sqrMagnitude)) nearest = body.transform;
        return nearest;
    }

    static float Towards(Vector3 from, Transform to)
    {
        Vector3 way = to.position - from;
        return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    }

    public static bool IsAhead(Player who, Vector3 place, float within) => Vector3.Angle(who.Eye.forward, place - who.Eye.position) < within;

    static bool IsClear(Vector3 from, Vector3 to) => !Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;

    bool Sees(Vector3 place) => Array.Exists(Net.Bodies, b => IsHuman(b) && Sight.Sees(b.Eye, place));

    // Not only somewhere at the edge of the picture.
    bool IsInView(Vector3 place) => Array.Exists(Net.Bodies, b => IsHuman(b) && IsAhead(b, place + Vector3.up * 1.6f, 40f) && Sight.Sees(b.Eye, place));

    static bool IsIn(Room room, Player who) => room.Bounds.Contains(room.transform.InverseTransformPoint(who.transform.position + Vector3.up * 0.5f));

    bool AreAllBelow() => Array.TrueForAll(Net.Bodies, b => !IsHuman(b) || IsIn(Hall, b) && b.transform.position.y < 2f);

    // First he has to be introduced; at the end the story makes its own darkness. While he walks the friends walk along behind him.
    bool IsHostFree() => !isHostAway && Story.State.Chapter > Chapter.Welcome && Story.State.Chapter < Chapter.Tied && !Story.State.IsHostWalking && !Figure.activeSelf;

    // Where they do not look, but will when they hear something.
    Vector3? Behind(float metres)
    {
        foreach (Player who in Net.Bodies)
        {
            if (!IsHuman(who)) continue;
            foreach (float turn in new[] { 110f, -110f, 140f, -140f, 180f })
            {
                Vector3? place = Sight.Floor(who.transform.position + Quaternion.Euler(0f, turn, 0f) * who.transform.forward * metres);
                if (place != null && Mathf.Abs(place.Value.y - who.transform.position.y) < 0.3f && Sight.IsFree(who.transform.position, place.Value) && Array.TrueForAll(Net.Bodies, b => !IsWithin(b, place.Value, 0f, 1.4f)) && !Sees(place.Value)) return place;
            }
        }
        return null;
    }

    bool IsLookingUnder(Player who)
    {
        if (who.Crouched < 0.6f) return false;
        Vector3 at = Show.BedEdge.InverseTransformPoint(who.transform.position);
        return Mathf.Abs(at.x) < 1.2f && Mathf.Abs(at.y) < 0.3f && at.z > 0.25f && at.z < 1.2f && IsAhead(who, Show.BedEdge.TransformPoint(at.x, 0.2f, -0.5f), 40f);
    }

    // ---- Knocking on the wardrobe yourself ----

    public void Knock()
    {
        Mixer.Here.Play("Wood knock", Show.Wardrobe.position + Show.Wardrobe.forward * 0.4f, 0.7f);
        (knocks, untilAnswer) = (Mathf.Min(knocks + 1, 6), 0.9f);
    }

    void CountKnocks(float delta)
    {
        if (knocks == 0) return;
        untilAnswer -= delta;
        if (untilAnswer > 0f) return;
        if (Session.Decides) Knocked(Me, knocks);
        else NetWorld.Now.KnockRpc(knocks);
        knocks = 0;
    }

    // Only on the machine that decides.
    public void Knocked(Player who, int times)
    {
        NpcCast.Hear("knock", Show.Wardrobe.position, 0.4f);
        if (!isOn) return;
        int own = knocks;
        knocks = times;
        Give(rules.Ask(Scare.WardrobeAnswers, Array.IndexOf(Net.Bodies, who), Moment()));
        knocks = own;
    }
}
