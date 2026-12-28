using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The end of the woods, for everybody who was inside or watches one of them, at the same moment: the Glutton swallows, it comes back up, and he spits out everybody who was in him. Then he sleeps for good, and whoever lives wakes up where he lies.
// It takes nothing from where the bodies are: it makes its own out of who was in there, who was too late and who has the heart. The time is that of the stage Spit. After Woods, SoulFlight and whoever else sets the view.
[DefaultExecutionOrder(49)]
public class WoodsSpit : MonoBehaviour
{
    // The view, in the room: low before him, and how near it comes meanwhile.
    const float Stands = -0.95f, Low = 0.3f, Nears = 0.22f, Fov = 56f;
    // From the last one out: when the view goes to whoever plays here, and when it is behind his lids. And how long he is too late to keep his eyes open.
    const float Goes = 2.7f, Shuts = 3.3f, Dies = 0.5f;
    // Of whoever wakes up: how high his eyes are on hands and knees, and how far ahead.
    const float Lying = 0.5f, Ahead = 0.4f;
    // Of who was too late: seconds in the air and over the floor.
    const float Falls = 0.55f, Slides = 0.6f;
    static readonly Vector3 Lips = new Vector3(0f, 0.95f, 0.6f);
    static readonly float[] Full = GluttonMouth.Pose(0.5f, 0f, 0.1f, 0.45f, 0.6f, 0.9f, 0.6f, 0f, 0f, 0.3f, 0.15f), Burst = GluttonMouth.Pose(1f, 0f, 0.15f, 0.85f, 0.95f, 0.9f, 0.3f, 0f, 0f, -0.3f, 0.6f);
    static readonly string[] Sounds = { "Woods spits", "Woods wet", "Loot thuds" };

    // By number of the Speaker.
    public GameObject[] Friends;
    // How high the floor of his room is, from the door to his wall, and half as long as that.
    public float[] Floors;
    public float Half;

    readonly Dictionary<int, WoodsSpitFriend> living = new Dictionary<int, WoodsSpitFriend>();
    readonly Dictionary<int, Transform> late = new Dictionary<int, Transform>();
    readonly List<Renderer> unseen = new List<Renderer>();
    WoodsSpitPlan plan;
    WoodsSpitSlime slime;
    int inside;
    float before, zoom, kick;
    bool isOn, isHome;

    static Player Mine => Crew.Now.Mine;
    static Camera View => Crew.Now.View;
    static int Me => Crew.Now.Me;
    static GluttonMouth Mouth => GluttonFeed.Now.Mouth;
    static Transform Room => GluttonFeed.Now.Room.transform;
    static WoodsState State => Woods.Now.State;
    float Since => Mathf.Min(State.Since, plan.Lasts);

    float FloorAt(float z)
    {
        float at = Mathf.Clamp01((z + Half) / (2f * Half)) * (Floors.Length - 1);
        int low = Mathf.Min((int)at, Floors.Length - 2);
        return Mathf.Lerp(Floors[low], Floors[low + 1], at - low);
    }

    // Bodies are bits by number; heart is the body that has it, or -1. The room of the Glutton stands in the castle again, and whoever plays here is in it.
    public void Begin(int inside, int lost, int heart)
    {
        if (isOn) End();
        (this.inside, plan, before, zoom, kick, isOn, isHome) = (inside, new WoodsSpitPlan(inside, lost), -1f, View.fieldOfView, 0f, true, false);
        int[] bodies = Enumerable.Range(0, Crew.Most).Where(body => NightRules.Has(inside, body)).ToArray();
        foreach (int body in bodies)
        {
            if (!plan.IsLate(body))
            {
                living[body] = new WoodsSpitFriend(Friends[body], (Speaker)body, WoodsRules.PlaceOf(inside, body), body == heart ? Bags.Now.Models[(int)Good.WoodHeart] : null, body == Me);
                continue;
            }
            // WoodsBarkDead lets the bark grow on him, as on every body of who was too late.
            GameObject dead = Instantiate(Bags.Now.Models[(int)Goods.BodyOf(body)], Room);
            foreach (Collider solid in dead.GetComponentsInChildren<Collider>()) Destroy(solid);
            dead.GetComponent<BodyLook>().Lie(true);
            dead.transform.localScale = Vector3.zero;
            House.Mark(dead.transform, NightRing.Glutton);
            late[body] = dead.transform;
        }
        slime = new WoodsSpitSlime(Room, Mouth.Slime.Filter, bodies.Length);
        Hide(bodies);
        Mouth.Film = Acts();
        Mixer.Here.Prepare(Sounds);
        SkipVote.Now.Begin(SkipVote.Spit);
    }

    void Hide(int[] bodies)
    {
        unseen.Clear();
        foreach (int body in bodies)
        {
            unseen.AddRange(Crew.Now.Bodies[body].GetComponentsInChildren<Renderer>(true));
            Transform held = Bags.Now.InHand(body);
            if (held != null) unseen.AddRange(held.GetComponentsInChildren<Renderer>(true));
        }
        unseen.RemoveAll(part => part.forceRenderingOff);
    }

    void End()
    {
        isOn = false;
        foreach (WoodsSpitFriend friend in living.Values) friend.Gone();
        foreach (Transform dead in late.Values) Destroy(dead.gameObject);
        living.Clear();
        late.Clear();
        slime.Gone();
        Mouth.Film = null;
        SkipVote.Now.End();
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        View.fieldOfView = zoom;
        if (NightRules.Has(inside, Me) && !plan.IsLate(Me)) Mine.HasControl = true;
    }

    void Update()
    {
        if (!isOn) return;
        if (State.Stage != WoodsStage.Spit || !Woods.Now.IsMine)
        {
            End();
            return;
        }
        // The host goes on to the next stage then, and everybody with him.
        if (SkipVote.Now.IsSkipped) State.Since = plan.Lasts;
        Mine.HasControl = false;
    }

    void LateUpdate()
    {
        if (!isOn) return;
        float since = Since;
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = true;
        Mouth.FilmAt = since;
        isHome = living.ContainsKey(Me) && since >= plan.LastOut + Shuts;
        Swallow(since);
        ComeOut(since);
        Sound(since);
        Look(since);
        // The host puts the clock right now and then; nothing is heard twice.
        before = Mathf.Max(before, since);
    }

    // ---- The Glutton

    // He swallows, his gorge rises, and for each of them he heaves; before the dead he chews. Then never again.
    GluttonMouth.Key[] Acts()
    {
        var keys = new List<GluttonMouth.Key>();
        void Add(float at, float[] pose) => keys.Add(new GluttonMouth.Key(at, pose));
        Add(0f, GluttonMouth.Shut);
        Add(0.35f, GluttonMouth.Gulp);
        Add(1f, GluttonMouth.Gulp);
        float first = living.Count > 0 ? plan.FirstOut : plan.ChewsFrom;
        int gags = 0;
        for (float at = 1.35f; at < first - 0.25f; at += 0.12f) Add(at, gags++ % 2 == 0 ? GluttonMouth.Sick : GluttonMouth.SickToo);
        foreach (float at in living.Keys.Select(plan.OutAt).OrderBy(t => t)) Heave(at);
        if (plan.HasLate)
        {
            for (int bite = 0; bite < 3; bite++)
            {
                Add(plan.ChewsFrom + 0.15f + 0.45f * bite, GluttonMouth.Shut);
                Add(plan.ChewsFrom + 0.35f + 0.45f * bite, GluttonMouth.Bite(bite % 2 == 0 ? 1f : -0.8f));
            }
            Add(plan.ChewsFrom + 1.45f, GluttonMouth.Shut);
            foreach (float at in late.Keys.Select(plan.OutAt).OrderBy(t => t)) Heave(at);
        }
        Add(plan.LastOut + 0.6f, Burst);
        Add(plan.LastOut + 1f, GluttonMouth.Shut);
        Add(plan.LastOut + 1.2f, GluttonMouth.Gulp);
        Add(plan.LastOut + 1.7f, GluttonMouth.Gulp);
        Add(plan.LastOut + 2.7f, GluttonMouth.Asleep);
        return keys.ToArray();

        void Heave(float at)
        {
            Add(at - 0.14f, Full);
            Add(at + 0.02f, Burst);
            Add(at + 0.2f, Burst);
        }
    }

    // Down, up again, and the last time only his spit.
    void Swallow(float since)
    {
        float down = (since - 0.45f) / 0.9f, up = (plan.FirstOut - 0.1f - since) / 1.2f, last = (since - plan.LastOut - 1.3f) / 1.1f;
        if (down is >= 0f and < 1f) Mouth.Stone.Swallow(down, 1.3f);
        else if (up is > 0f and < 1f) Mouth.Stone.Swallow(up, 1.5f);
        else if (last is >= 0f and < 1f) Mouth.Stone.Swallow(last, 0.5f);
    }

    // ---- Whoever was in him

    void ComeOut(float since)
    {
        Vector3 lips = Room.InverseTransformPoint(Mouth.transform.TransformPoint(Lips));
        int count = 0;
        foreach ((int body, WoodsSpitFriend friend) in living)
        {
            float gone = since - plan.OutAt(body);
            friend.Show(gone, Room, lips, PlaceOf(body).At, FloorAt);
            if (isHome && body == Me) friend.See(false);
            slime.Show(count++, gone, lips, Room.InverseTransformPoint(friend.Hips), FloorAt);
        }
        foreach ((int body, Transform dead) in late)
        {
            float gone = since - plan.OutAt(body);
            Fall(dead, gone, lips, PlaceOf(body));
            slime.Show(count++, gone, lips, dead.localPosition, FloorAt);
        }
        slime.Send();
    }

    // Feet first, limp and on his back, once over in the air. He lies where the night lays him down later.
    static void Fall(Transform dead, float gone, Vector3 lips, RoomSpot lies)
    {
        dead.localScale = gone < 0f ? Vector3.zero : Vector3.one;
        if (gone < 0f) return;
        Vector3 lands = lies.At + new Vector3(-0.25f * lies.At.x, 0f, 0.35f);
        float air = Mathf.Clamp01(gone / Falls), slides = 1f - Mathf.Pow(1f - Mathf.Clamp01((gone - Falls) / Slides), 2f), bounce = Mathf.Clamp01((gone - Falls) / 0.22f);
        Vector3 at = Vector3.Lerp(lips + Vector3.forward * 0.7f, lands, air);
        at.y = Mathf.Lerp(lips.y - 0.2f, lands.y, air * air) + 0.09f * Mathf.Sin(bounce * Mathf.PI);
        at = air < 1f ? at : Vector3.Lerp(lands, lies.At, slides) + Vector3.up * (0.09f * Mathf.Sin(bounce * Mathf.PI));
        float side = Mathf.Sign(lies.At.x), loose = 1f - slides;
        dead.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, lies.Turn + side * 35f * loose * air, 0f) * Quaternion.Euler(-32f * Mathf.Sin(air * Mathf.PI), 0f, side * (360f * (air - 1f) * air + 7f * Mathf.Sin(bounce * Mathf.PI))));
    }

    // ---- Heard and seen

    void Sound(float since)
    {
        bool IsNow(float when) => before < when && since >= when;
        Vector3 mouth = Mouth.transform.TransformPoint(Lips);
        void Say(string sound, float loud) => Mixer.Here.Play(sound, mouth, loud).minDistance = 3f;
        if (IsNow(0.3f)) Say("Glutton swallows", 1f);
        if (IsNow(1.35f)) Say("Glutton stretches", 0.9f);
        // Its cry comes this much later than it begins.
        if (IsNow(plan.FirstOut - 1.3f)) Say("Woods spits", 1f);
        if (plan.HasLate)
        {
            for (int bite = 0; bite < 3; bite++) if (IsNow(plan.ChewsFrom + 0.4f + 0.45f * bite)) Say("Glutton chews", 1f);
            if (living.Count > 0 && IsNow(plan.ChewsFrom + 1.4f)) Say("Glutton gags", 1f);
        }
        foreach (int body in living.Keys.Concat(late.Keys))
        {
            float comes = plan.OutAt(body);
            if (IsNow(comes)) (kick, _) = (1f, Mixer.Here.Play("Woods wet", mouth, 1f));
            if (IsNow(comes + WoodsSpitFriend.Flies)) Mixer.Here.Play("Loot thuds", Room.TransformPoint(PlaceOf(body).At), 0.9f);
        }
        if (IsNow(plan.LastOut + 1.15f)) Say("Glutton swallows", 1f);
    }

    void Look(float since)
    {
        float calm = Settings.CalmCamera.IsOn ? 0.2f : 1f, out_ = since - plan.LastOut;
        kick = Mathf.MoveTowards(kick, 0f, Time.deltaTime * 2.2f);
        NightEyes.Now.Hold(Mathf.Clamp01(1.5f - since / 0.4f));
        Transform view = View.transform;
        living.TryGetValue(Me, out WoodsSpitFriend mine);
        if (isHome)
        {
            // Past midnight he wakes up at home: his eyes stay shut until then.
            if (Night.Now.State.Phase == NightPhase.Demon) NightEyes.Now.Hold(1f);
            WakeUp(view, Mathf.SmoothStep(0f, 1f, (since - plan.LastOut - Shuts - 0.15f) / (plan.Lasts - plan.LastOut - Shuts - 0.25f)));
            return;
        }
        float z = Stands + Nears * Mathf.SmoothStep(0f, 1f, since / plan.Lasts);
        Vector3 at = Room.TransformPoint(0.28f, FloorAt(z) + Low, z), face = Mouth.transform.TransformPoint(Lips), floor = Room.TransformPoint(0f, FloorAt(1.2f) + 0.35f, 1.2f);
        // First his throat and his face, then also whoever lies there, and in the end him again.
        float down = Mathf.SmoothStep(0f, 1f, (since - plan.FirstOut) / 0.8f) * (1f - 0.6f * Mathf.SmoothStep(0f, 1f, (out_ - 1f) / 0.9f));
        Vector3 target = Vector3.Lerp(face, floor, 0.4f * down);
        Vector3 shakes = new Vector3(Mathf.Sin(since * 47f), Mathf.Sin(since * 39f), 0f) * (0.9f * kick * kick * calm);
        Quaternion turned = Quaternion.LookRotation(target - at) * Quaternion.Euler(shakes);
        if (mine != null)
        {
            // Into the face of whoever plays here. A calm camera only shuts its eyes.
            float goes = Mathf.SmoothStep(0f, 1f, (out_ - Goes) / (Shuts - Goes)) * (Settings.CalmCamera.IsOn ? 0f : 1f);
            Vector3 head = mine.Head.position;
            turned = Quaternion.Slerp(turned, Quaternion.LookRotation(head - at), Mathf.Min(1f, goes * 1.4f));
            at = Vector3.Lerp(at, head + (at - head).normalized * 0.3f, goes);
            NightEyes.Now.Hold(Mathf.Clamp01((out_ - Shuts + 0.22f) / 0.2f));
        }
        else if (plan.IsLate(Me)) NightEyes.Now.Hold(Mathf.Clamp01((since - plan.Lasts + Dies) / (Dies - 0.1f)));
        view.SetPositionAndRotation(at, turned);
        View.fieldOfView = Fov;
    }

    // In his own eyes: from hands and knees up to where his body stands.
    void WakeUp(Transform view, float up)
    {
        RoomSpot lies = PlaceOf(Me);
        Transform eye = Mine.Eye;
        Vector3 low = Room.TransformPoint(lies.At + new Vector3(0f, Lying, 0f) + Quaternion.Euler(0f, lies.Turn, 0f) * Vector3.forward * Ahead);
        Quaternion hangs = Room.rotation * Quaternion.Euler(0f, lies.Turn, 0f) * Quaternion.Euler(42f, 0f, 11f);
        view.SetPositionAndRotation(Vector3.Lerp(low, eye.position, up), Quaternion.Slerp(hangs, eye.rotation, up));
        View.fieldOfView = zoom;
    }

    // Where the night has this body when the film is over.
    RoomSpot PlaceOf(int body) => Woods.Before(WoodsRules.PlaceOf(inside, body), WoodsRules.Count(inside), plan.IsLate(body));
}
