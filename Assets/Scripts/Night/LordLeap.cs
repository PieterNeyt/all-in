using System;
using System.Collections.Generic;
using UnityEngine;
using static FilmTrack;

// The bomb hangs on the front door and nobody can take it away any more. Everybody runs, he comes, and he is a hand too late.
// Begins with the fuse of GreatDoor and goes on after the bang. Whoever is dead sees it too. All places are those of the door: x along it, z into the hall.
[DefaultExecutionOrder(50)]
public class LordLeap : LordFilm
{
    // When: they turn, he stands above, he sees it, he runs, he leaps, everything stands still, his eyes, the bang, the dust.
    const float Turns = 1.5f, Above = 3.9f, Sees = 5f, Runs = 5.7f, Leaps = 7.2f, Stills = 13.2f, Eyes = 14.3f, Dust = 17.3f, Ends = 21.8f;
    public static readonly Vector3 HatLies = V(-0.55f, 0.045f, 2.05f);
    // Seconds that the fuse burns.
    public const float Bang = 15.4f;
    const float Pace = 5.6f, HipHigh = 1.62f, StairsFrom = 13.3f, StairsTo = 23.5f, StairsHigh = 5.4f, Tip = 0.1f, Flying = 1.5f;
    // The last of the fuse on the bomb, from its end to the middle: see BedroomBombTop.
    static readonly Vector3[] Fuse = { V(0.075f, 0.79f, 0.25f), V(0.05f, 0.82f, 0.245f), V(0.08f, 0.88f, 0.23f), V(0.05f, 0.96f, 0.215f), V(-0.03f, 0.97f, 0.19f), V(-0.06f, 0.9f, 0.2f), V(0f, 0.86f, 0.225f), V(0.05f, 0.94f, 0.21f), V(0.03f, 1f, 0.15f), V(-0.02f, 1.02f, 0.09f) };
    // Around the bomb, where they jump from and to, and from where to where they come out again. By place in the group.
    static readonly Vector3[] Round = { V(-0.92f, 0f, 1.95f), V(0.95f, 0f, 1.9f), V(-1.45f, 0f, 1.35f), V(1.5f, 0f, 1.3f) };
    static readonly Vector3[] From = { V(-1.9f, 0f, 6.9f), V(1.9f, 0f, 4.9f), V(-1.4f, 0f, 9.6f), V(2.6f, 0f, 3.2f) }, To = { V(-5.4f, 0f, 7.6f), V(5.4f, 0f, 5.9f), V(-5f, 0f, 11f), V(6.2f, 0f, 4.1f) };
    static readonly Vector3[] Covers = { V(-4.6f, 0f, 7f), V(4.8f, 0f, 7f), V(-5.6f, 0f, 7.8f), V(5.7f, 0f, 8f) }, Stops = { V(-0.95f, 0f, 4.9f), V(1f, 0f, 5.1f), V(-2f, 0f, 5.3f), V(2.05f, 0f, 5.5f) };

    class Friend
    {
        public TripDouble Body;
        public Face Face;
        public int Place;
    }

    readonly List<Friend> friends = new List<Friend>();
    Transform hat;
    Vector3 hatAt;
    float bangAt;
    bool isDone;
    Light fill;
    Puffs ember;

    protected override EndStage When => EndStage.Chase;
    protected override float Lasts => Ends;
    protected override (float, string)[] Says => Array.Empty<(float, string)>();
    protected override IEnumerable<int> Unseen => Crew.Now.Playing;

    protected override Sound[] Sounds => new[]
    {
        new Sound(0f, "Bomb clank", 0.9f, 0.8f), new Sound(0.1f, "Lever pulled", 0.6f, 1.2f),
        new Sound(Turns + 0.2f, "Run stone 1", 0.7f), new Sound(Turns + 0.5f, "Run stone 2", 0.7f), new Sound(Turns + 0.8f, "Run stone 3", 0.8f), new Sound(Turns + 1.1f, "Run stone 4", 0.9f), new Sound(Turns + 1.4f, "Run stone 5", 0.8f), new Sound(Turns + 1.8f, "Run stone 1", 0.6f),
        new Sound(Above - 0.1f, "Demon step", 1f, 0.7f), new Sound(Above + 0.55f, "Demon step", 1f, 0.7f), new Sound(Sees + 0.1f, "Turn neck 1", 0.9f, 0.8f), new Sound(Sees + 0.25f, "Demon growls", 0.7f, 0.8f),
        new Sound(Runs, "Demon horns", 0.8f, 0.9f, true), new Sound(Runs + 0.15f, "Demon step", 1f), new Sound(Runs + 0.5f, "Demon step", 1f, 1.05f), new Sound(Runs + 0.85f, "Demon step", 1f), new Sound(Runs + 1.2f, "Demon step", 1f, 1.05f),
        new Sound(Leaps, "Scare swells", 0.8f, 0.5f), new Sound(Leaps + 0.05f, "Ritual gasp", 0.8f, 0.6f), new Sound(Leaps + 0.9f, "Heartbeat 1", 1f, 0.7f), new Sound(Leaps + 2.2f, "Heartbeat 2", 1f, 0.7f), new Sound(Leaps + 3.4f, "Heartbeat 1", 1f, 0.7f), new Sound(Leaps + 4.6f, "Heartbeat 2", 1f, 0.7f),
        new Sound(Bang + 0.25f, "Planks crack 1", 1f, 0.7f), new Sound(Bang + 0.5f, "Beam falls", 0.8f, 0.8f), new Sound(Bang + 0.3f, "Ears ring", 0.8f), new Sound(Dust, "Dust trickle", 0.6f), new Sound(Dust + 1f, "Dust cough", 0.7f),
    };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Transform Door => GreatDoor.Now.transform;
    static Vector3 D(Vector3 at) => Door.TransformPoint(at);
    static Vector3 D(float x, float y, float z) => Door.TransformPoint(new Vector3(x, y, z));
    static Vector3 Way(float x, float y, float z) => Door.TransformDirection(new Vector3(x, y, z));
    static float Heading => Door.eulerAngles.y + 180f;

    // ---- When

    protected override bool IsNow => !isDone && (BombRun.Now.IsBurning || IsOn);
    protected override float Clock => GreatDoor.Now.State.Left >= 0f ? Bang - GreatDoor.Now.State.Left : Bang + Time.time - bangAt;
    protected override void Over() { }

    protected override void Update()
    {
        if (BombRun.Now.State.Where is not (BombWhere.Door or BombWhere.Gone)) isDone = false;
        if (GreatDoor.Now.State.Left >= 0f) bangAt = Time.time;
        if (IsOn && (IsOver || SkipVote.Now.IsSkipped))
        {
            isDone = true;
            // The door still has to go.
            if (Session.Decides && GreatDoor.Now.State.Left > 0f) GreatDoor.Now.Light(0f);
        }
        base.Update();
    }

    // ---- Who is in it

    protected override void Set()
    {
        friends.Clear();
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsDead(body)) continue;
            var one = new Friend { Body = new TripDouble((Speaker)body), Place = friends.Count };
            one.Body.Root.transform.SetParent(Stage, false);
            one.Face = one.Body.Root.AddComponent<Face>();
            one.Face.Find();
            friends.Add(one);
            // Afterwards they stand where the film leaves them.
            if (body == Crew.Now.Me) Spot = House.Now.SpotOf(D(Stops[one.Place]), Heading);
        }
        hat = Instantiate(Him.Bones.Hat.gameObject, Stage).transform;
        hat.localScale = Him.Bones.Hat.lossyScale;
        House.Mark(Stage, -1);
        fill = new GameObject("Fill").AddComponent<Light>();
        fill.transform.SetParent(Stage, false);
        (fill.type, fill.color, fill.shadows) = (LightType.Point, new Color(0.62f, 0.76f, 1f), LightShadows.None);
        House.MarkLamp(fill, NightRing.Hall);
        ember = new Puffs(3, new Color(9f, 4.2f, 1.1f), 0.2f);
    }

    protected override void Clear()
    {
        Mixer.Here.Things = 1f;
        (Him.Tempo, Him.Pinned) = (1f, 0.35f);
        Him.Bones.Hat.gameObject.SetActive(true);
        ember.Gone();
    }

    protected override void Rooms(float t) => House.Now.Fly(NightRing.Hall);

    protected override void Play(float t, float delta)
    {
        Burn(t);
        Lies(t);
        foreach (Friend one in friends) Moves(one, t);
        HatAt(t);
        Shines(t);
        // Nothing is heard any more, and then everything.
        Mixer.Here.Things = t < Stills - 0.25f || t > Bang - 0.05f ? 1f : 1f - Rise(t, Stills - 0.25f, 0.3f);
        if (t > Bang + 3f && !isWon) Mixer.Here.Sting("Music won");
        isWon = t > Bang + 3f;
    }

    bool isWon;

    // ---- The fuse

    static Vector3 FuseAt(float part)
    {
        float all = 0f;
        for (int i = 1; i < Fuse.Length; i++) all += (Fuse[i] - Fuse[i - 1]).magnitude;
        float left = all * Mathf.Clamp01(part);
        for (int i = 1; i < Fuse.Length; i++)
        {
            float long_ = (Fuse[i] - Fuse[i - 1]).magnitude;
            if (left <= long_) return BombRun.AtDoor + Vector3.Lerp(Fuse[i - 1], Fuse[i], left / long_);
            left -= long_;
        }
        return BombRun.AtDoor + Fuse[Fuse.Length - 1];
    }

    // To the front of its loop: there he gets nearest.
    static Vector3 Glows(float t) => FuseAt(t < Leaps ? 0.4f * t / Leaps : Mathf.Lerp(0.4f, 0.62f, (t - Leaps) / (Stills - Leaps)));

    void Burn(float t)
    {
        Vector3 at = D(Glows(t));
        GreatDoor.Now.FuseSparks.transform.SetPositionAndRotation(at, Quaternion.LookRotation(Way(0.2f, 0.6f, 1f)));
        if (t < Bang) ember.Draw(View, -1, i => (at, i == 0 ? 0.045f : 0.09f + 0.07f * i * Mathf.PerlinNoise(t * 11f, i), i == 0 ? 1f : 0.35f));
    }

    // ---- The lord

    static LordStance Rests => LordPoses.Of(LordPose.Stand, 0f, 0f, 0f, 0f, 0f);
    static float Steps(float z) => StairsHigh * Mathf.Clamp01((z - StairsFrom) / (StairsTo - StairsFrom));
    static Vector3 Finger => Him.Bones.Fingers[15].TransformPoint(0f, -0.15f, 0f);

    void Lies(float t)
    {
        bool isSeen = t >= Above && t < Bang + Flying;
        Him.Tempo = t < Leaps ? 1f : t < Stills ? 0.16f : t < Bang ? 0f : 1f;
        Him.Prey = D(Glows(t));
        Him.Pinned = Mathf.Lerp(0.35f, 0.12f, Rise(t, Sees, 0.2f));
        if (!isSeen) Him.Hide();
        else if (t < Runs) Watches(t);
        else if (t < Leaps) Him.Show(LordPose.Run, D(0f, Steps(Down(t)), Down(t)), Heading, Pace);
        else if (t < Bang) Reaches(t);
        else Goes(t - Bang);
    }

    // Slowly, as if everything here is his. Then he sees what hangs there.
    void Watches(float t)
    {
        float z = Mathf.Max(24.1f, 24.1f + 1.3f * (Sees - 0.25f - t));
        if (t < Sees)
        {
            Him.Show(LordPose.Walk, D(0f, StairsHigh, z), Heading, t < Sees - 0.25f ? 1.3f : 0f);
            return;
        }
        float sees = Rise(t, Sees, 0.18f), gathers = Rise(t, Runs - 0.35f, 0.35f);
        LordStance s = Rests;
        (s.Sink, s.Lean, s.Belly, s.Chest) = (0.24f * gathers, 5f + 16f * gathers, 4f, 10f - 8f * sees);
        (s.Looks, s.Jaw, s.Beg, s.Lids, s.Nod) = (1f, 0.12f + 0.55f * sees, 0.75f * sees, 0f, 2f);
        Him.Show(s, D(0f, StairsHigh, z), Heading, 0f);
    }

    // The upper half of the stairs is left out.
    static float Down(float t) => LeapsAt + Pace * (Leaps - t);
    const float LeapsAt = 8.4f;

    // Along the floor of the hall, without any haste. At the end his finger is a hand from the fuse.
    void Reaches(float t)
    {
        float p = Mathf.Clamp01((t - Leaps) / (Stills - Leaps)), gone = 0.2f * (1f - Mathf.Exp(-p * 14f)) + 0.8f * p, flat = Rise(t, Leaps - 0.4f, 2.1f), sway = Mathf.Sin(p * 5f);
        LordStance s = Rests;
        (s.Lean, s.Belly, s.Chest, s.Roll, s.Twist) = (Mathf.Lerp(38f, 78f, flat), 2f, -10f * flat, 5f * sway, Mathf.Lerp(20f, 9f, p));
        (s.Looks, s.Nod, s.Spread, s.Split) = (1f, 0f, 1f, 0.1f * (1f - Rise(t, Eyes, 0.3f)));
        float knows = Rise(t, Eyes + 0.12f, 0.2f);
        (s.Jaw, s.Beg, s.Lids) = (Mathf.Lerp(0.35f, 0.85f, p) - 0.35f * knows, Mathf.Lerp(0.2f, 1f, knows), 0f);
        s = s.Right(Vector3.Lerp(V(0.1f, -0.2f, 0.8f), V(-0.16f, 0.02f, 1.47f), flat), V(0f, 0.02f, 1f), V(-0.1f, -1f, 0f), Mathf.Lerp(0.3f, 0.03f, flat));
        s = s.Left(Vector3.Lerp(V(0.3f, -0.6f, -0.3f), V(0.12f, 0.05f, 1.2f), Rise(t, Leaps, 2.8f)), V(0.05f, 0.05f, 1f), V(-0.2f, -1f, 0f), Mathf.Lerp(0.4f, 0.12f, flat));
        // The leg he pushed off with is still long, the other one comes along.
        (s.Air, s.FootL, s.FootR) = (Rise(t, Leaps, 0.7f), Vector3.Lerp(V(0.1f, -0.9f, -1.05f), V(0.1f, 0.1f, -1.44f), flat), Vector3.Lerp(V(0.12f, -0.9f, 0.4f), V(0.2f, -0.35f, -1.05f), flat));
        float high = Mathf.Lerp(HipHigh, 1.42f, p) + 0.55f * Mathf.Sin(p * Mathf.PI);
        Him.Show(s, D(0f, high - HipHigh, Mathf.Lerp(LeapsAt, 3.35f, gone)), Heading, 0f);
        // Exactly there, whatever the arm is like.
        Vector3 to = D(Glows(t)) + Way(0f, 0.25f, 1f).normalized * Tip;
        Him.transform.position += (to - Finger) * Mathf.SmoothStep(0f, 1f, (p - 0.55f) / 0.45f);
    }

    // Over the bomb and out through the hole, with the door.
    void Goes(float since)
    {
        LordStance s = Rests;
        float flung = Mathf.Clamp01(since * 7f);
        (s.Lean, s.Belly, s.Chest, s.Twist) = (Mathf.Lerp(78f, 20f, flung), -24f * flung, -30f * flung, 30f * flung);
        (s.Looks, s.Jaw, s.Split, s.Ribs, s.Spread, s.Nod) = (0f, 1f, 0.7f * flung, 0.6f * flung, 1f, -30f * flung);
        s = s.Right(Vector3.Lerp(V(0f, 0f, 1.45f), V(0.95f, 0.75f, 0.35f), flung), V(0.5f, 0.6f, 0.3f), V(0f, 0f, 1f), 0.15f).Left(Vector3.Lerp(V(0.1f, 0f, 1.2f), V(1f, 0.2f, 0.5f), flung), V(0.8f, 0.1f, 0.3f), V(0f, -0.5f, 1f), 0.2f);
        (s.Air, s.FootL, s.FootR) = (1f, V(0.35f, -0.9f, 0.55f), V(0.3f, -0.7f, 0.9f));
        Vector3 at = V(0.1f, 1.6f + 2.9f * since - 3.4f * since * since, 3.1f - 7.5f * since);
        Him.Show(s, D(at.x, at.y - HipHigh, at.z), Heading, 0f);
        Him.transform.RotateAround(Him.Bones.Hips.position, Way(1f, 0f, 0f), 150f * since);
    }

    // It is all that is left of him.
    void HatAt(float t)
    {
        bool isLoose = t >= Bang;
        Him.Bones.Hat.gameObject.SetActive(!isLoose);
        hat.gameObject.SetActive(isLoose);
        if (!isLoose)
        {
            hatAt = Him.Bones.Hat.position;
            return;
        }
        // Up with the smoke, and a moment later down again on the threshold.
        const float falls = 1.25f;
        float since = t - Bang - 0.9f, lands = Mathf.Clamp01(since / falls), rolls = Rise(t, Bang + 0.9f + falls, 1.1f);
        Vector3 lies = HatLies + V(0.5f, 0f, -0.1f) * (1f - rolls);
        hat.gameObject.SetActive(since > 0f);
        hat.position = D(lies + Vector3.up * (2.9f * (1f - lands * lands)));
        hat.rotation = Quaternion.LookRotation(Way(0.3f, 0f, 1f)) * Quaternion.Euler(0f, 0f, 420f * (1f - lands) + 26f * Mathf.Sin(rolls * 9f) * (1f - rolls) * lands);
    }

    // ---- Those who live

    void Moves(Friend one, float t)
    {
        TripDouble body = one.Body;
        bool isSeen = t < Above || t >= Leaps && t < Stills || t >= Dust + 0.6f;
        if (body.Root.activeSelf != isSeen) body.Root.SetActive(isSeen);
        if (!isSeen) return;
        if (t < Above) Flees(one, t);
        else if (t < Stills) Jumps(one, t);
        else Comes(one, t);
    }

    // Hands off it, around, and away.
    void Flees(Friend one, float t)
    {
        Walker walker = one.Body.Walker;
        int i = one.Place;
        float goes = Turns + 0.12f * i, turned = Rise(t, goes - 0.25f, 0.45f), run = Mathf.Max(0f, t - goes), gone = 3.9f * Mathf.Max(0f, run - 0.25f * (1f - Mathf.Exp(-run * 4f)));
        Vector3 from = Round[i], way = V((i % 2 == 0 ? -1f : 1f) * (0.12f + 0.05f * i), 0f, 1f).normalized, at = from + way * gone;
        Vector3 bomb = BombRun.AtDoor + Vector3.up * 0.75f, faces = Vector3.Slerp((V(0f, 0f, 0.95f) - from).normalized, way, turned);
        Runner(one, at, Quaternion.LookRotation(Way(faces.x, faces.y, faces.z)), gone, Rise(t, goes, 0.35f));
        float holds = 1f - Rise(t, 0.35f + 0.1f * i, 0.4f);
        if (holds > 0f) for (int k = 0; k < 2; k++) walker.Hand(k, Vector3.Lerp(walker.Hanging(k), D(bomb + V((k == 0 ? 0.2f : -0.2f) + from.x * 0.45f, 0.05f, 0.3f)), holds), 0.3f);
        // Once more over a shoulder.
        float back = Rise(t, goes + 0.5f, 0.3f) * (1f - Rise(t, goes + 1.1f, 0.3f));
        one.Body.LookAt(turned < 0.5f ? D(Glows(t)) : D(at + way * 5f + V(i % 2 == 0 ? 9f * back : -9f * back, 1.3f, 0f)), 0.9f);
        one.Face.Show(turned * (0.35f + 0.2f * Mathf.Sin(t * 9f + i)), 0f, turned, Vector2.zero, 0f);
    }

    // As fast as they can: both feet off the floor between two steps.
    static void Runner(Friend one, Vector3 at, Quaternion heading, float gone, float moving)
    {
        Walker walker = one.Body.Walker;
        float leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude, stride = leg * 2.5f, wave = gone / stride * 2f * Mathf.PI;
        Vector3 place = D(at), ahead = heading * Vector3.forward, right = heading * Vector3.right;
        var feet = new Vector3[2];
        for (int k = 0; k < 2; k++)
        {
            float phase = wave + k * Mathf.PI, lift = Mathf.Max(0f, Mathf.Cos(phase));
            feet[k] = place + right * (walker.Apart(k) * Mathf.Lerp(1f, 0.6f, moving)) + ahead * (Mathf.Sin(phase) * leg * 0.62f * moving) + Vector3.up * ((0.42f * lift * lift + 0.1f * Mathf.Max(0f, -Mathf.Sin(phase))) * leg * moving);
        }
        walker.Stand(place, heading, feet[0], feet[1], Quaternion.Euler(15f * moving, 9f * Mathf.Sin(wave) * moving, 0f), 0.05f * moving * Mathf.Abs(Mathf.Sin(wave)));
        for (int k = 0; k < 2; k++)
        {
            float swings = -Mathf.Sin(wave + k * Mathf.PI) * moving;
            walker.Legs[k].End.rotation *= Quaternion.Euler(38f * moving * Mathf.Max(0f, -Mathf.Sin(wave + k * Mathf.PI)), 0f, 0f);
            walker.Open(k);
            Vector3 bent = walker.Arms[k].Upper.position + ahead * (walker.ArmLength * (0.22f + 0.42f * swings)) - Vector3.up * (walker.ArmLength * (0.5f - 0.24f * swings)) + right * ((k == 0 ? -1f : 1f) * 0.05f);
            walker.Hand(k, Vector3.Lerp(walker.Hanging(k), bent, moving), 0.2f);
        }
    }

    // Slow too: off one leg, long in the air, arms out for the floor.
    void Jumps(Friend one, float t)
    {
        Walker walker = one.Body.Walker;
        int i = one.Place;
        float p = Mathf.Clamp01((t - Leaps - 0.25f * i) / 5.2f), flat = Rise(p, 0f, 0.6f);
        Vector3 way = (To[i] - From[i]).normalized, at = Vector3.Lerp(From[i], To[i], p);
        float leg = walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude, high = Mathf.Lerp(leg * 0.95f, 0.45f, p * p) + 0.42f * Mathf.Sin(Mathf.Pow(p, 0.8f) * Mathf.PI);
        Quaternion heading = Quaternion.LookRotation(Way(way.x, way.y, way.z));
        Vector3 ahead = heading * Vector3.forward, right = heading * Vector3.right;
        walker.transform.SetPositionAndRotation(D(at), heading);
        walker.Body.localPosition = Vector3.up * high;
        walker.Body.localRotation = Quaternion.Euler(Mathf.Lerp(24f, 74f, flat), Mathf.Lerp(0f, i % 2 == 0 ? -16f : 16f, flat), 0f);
        for (int k = 0; k < 2; k++)
        {
            bool isBehind = k == i % 2;
            Walker.Limb limb = walker.Legs[k];
            Vector3 foot = limb.Upper.position + (isBehind ? Vector3.Lerp(-ahead * 0.5f - Vector3.up * 0.82f, -ahead * 0.98f + Vector3.up * 0.05f, flat) : Vector3.Lerp(ahead * 0.45f - Vector3.up * 0.6f, -ahead * 0.62f - Vector3.up * 0.28f, flat)) * leg;
            limb.Reach(foot, Vector3.Lerp(ahead, ahead * 0.4f - Vector3.up, flat), Vector3.Lerp(ahead, -Vector3.up, flat));
            limb.End.localRotation = Quaternion.Euler(Mathf.Lerp(10f, 48f, flat), 0f, 0f);
            walker.Open(k);
            Vector3 hand = walker.Arms[k].Upper.position + (ahead * Mathf.Lerp(0.3f, 0.86f, flat) + Vector3.up * Mathf.Lerp(-0.4f, isBehind ? 0.1f : 0.3f, flat) + right * ((k == 0 ? -1f : 1f) * 0.32f)) * walker.ArmLength;
            walker.Hand(k, hand, 0.3f);
        }
        // Eyes on him as he goes by.
        one.Body.LookAt(Vector3.Lerp(D(at + way * 4f + Vector3.up), Him.Face, Rise(p, 0.12f, 0.35f)), 0.85f);
        one.Face.Show(0.75f * Rise(p, 0.02f, 0.2f), 0f, 1f, Vector2.zero, 0f);
    }

    // Out from behind what stood there, up to what was his hat, into the light.
    static void Comes(Friend one, float t)
    {
        int i = one.Place;
        Vector3 from = Covers[i], to = Stops[i], way = (to - from).normalized;
        float begins = Dust + 0.7f + 0.25f * (i / 2) + 0.12f * (i % 2), lasts = Ends - 0.5f - begins, far = (to - from).magnitude, part = Mathf.Clamp01((t - begins) / lasts), gone = far * (1f - (1f - part) * (1f - part)), stops = Rise(part, 0.75f, 0.25f);
        Vector3 faces = Vector3.Slerp(way, Vector3.back, Rise(part, 0.35f, 0.5f));
        Runner(one, from + way * gone, Quaternion.LookRotation(Way(faces.x, faces.y, faces.z)), gone * 1.25f, 0.42f * (1f - stops) * Rise(t, begins, 0.2f));
        // One hand before his eyes against the light, and then down.
        Walker walker = one.Body.Walker;
        float shades = Rise(t, begins + 0.5f, 0.6f) * (1f - Rise(t, Ends - 1.1f + 0.2f * i, 0.7f));
        one.Body.LookAt(D(0f, 1.5f, 0f), 0.9f);
        if (shades > 0f) walker.Hand(i % 2, Vector3.Lerp(walker.Hanging(i % 2), one.Body.Head.TransformPoint(i % 2 == 0 ? -0.05f : 0.05f, 0.28f, 0.2f), shades), 0.6f);
        one.Face.Show(0.3f, 0f, 0.6f, Vector2.zero, 0f);
    }

    // ---- What shines

    void Shines(float t)
    {
        Lord he = Him;
        Vector3 lens = View.transform.position, chest = he.Bones.Chest.position, way = Vector3.ProjectOnPlane(lens - chest, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, way);
        float shiver = 0.85f + 0.15f * Mathf.PerlinNoise(t * 9f, 0.5f);
        // The fuse is the only warm thing in the hall.
        (Key.color, Key.range, Key.intensity) = (new Color(1f, 0.62f, 0.3f), 9f, 3.2f * shiver);
        Key.transform.position = D(Glows(t)) + Way(0.1f, 0.35f, 0.45f);
        if (t < Runs)
        {
            // He is black against the cold light behind him, until he looks.
            float looks = Rise(t, Sees - 0.05f, 0.1f);
            (he.Rim.transform.position, he.Rim.intensity) = (chest - way * 1.5f + aside * 0.5f + Vector3.up * 1.2f, Mathf.Lerp(16f, 30f, looks));
            (he.Sheen.transform.position, he.Sheen.intensity) = (chest + way * 1.6f + aside * 1.1f + Vector3.up * 0.5f, Mathf.Lerp(3f, 20f, looks));
        }
        else
        {
            // Down the stairs one has to see at once that he runs.
            float runs = 1f - Rise(t, Leaps + 0.6f, 1f);
            (he.Rim.transform.position, he.Rim.intensity) = (chest - way * 1.4f + Vector3.up * 1.3f + Way(0f, 0f, 0.6f), 11f + 60f * runs);
            (he.Sheen.transform.position, he.Sheen.intensity) = (chest + way * 1.6f + Vector3.up * 0.6f + Way(0f, 0f, -0.8f), 4.5f + 26f * runs);
        }
        if (t >= Stills && t < Bang) (he.Sheen.transform.position, he.Sheen.intensity) = (he.Face + Way(0.5f, 0.1f, -0.7f), 2.6f);
        if (t >= Bang) Key.intensity = 0f;
        // The moon, from where one looks: enough to see who runs there.
        (fill.range, fill.intensity) = (17f, t < Turns ? 0.8f : t < Above ? 6f : t < Sees ? 9f : t < Runs ? 1f : t < Stills ? 16f : t < Bang ? 0f : 3.5f);
        fill.transform.position = lens + View.transform.right * 0.7f + Vector3.up * 0.9f;
        House.MarkLamp(Key, NightRing.Hall);
    }

    // ---- From where it is seen

    static readonly Vector4[] Glides = { new Vector4(-3.9f, 0.95f, 5.6f, Leaps), new Vector4(-3.4f, 0.5f, 6.4f, Leaps + 1.5f), new Vector4(-1.75f, 1.05f, 5.05f, Leaps + 2.9f), new Vector4(-1.7f, 1.2f, 4f, Leaps + 4f), new Vector4(-1.9f, 1.2f, 2.3f, Leaps + 5f), new Vector4(-1.05f, 1.62f, 1.12f, Stills) };

    protected override void Shot(float t, out Vector3 at, out Quaternion turn, out float wide)
    {
        Vector3 looks;
        float shake = 0f, tilt = 0f;
        if (t < Turns)
        {
            // Between them, at what they lit.
            float near = Rise(t, 0f, Turns + 0.6f);
            (at, looks, wide) = (D(Vector3.Lerp(V(0.35f, 1.3f, 3f), V(0.12f, 1.12f, 2.35f), near)), D(Glows(t)) + Vector3.up * 0.03f, 38f);
        }
        else if (t < Above)
        {
            float back = Rise(t, Turns, Above - Turns);
            (at, looks, wide) = (D(Vector3.Lerp(V(0.25f, 0.62f, 5.2f), V(0.15f, 0.55f, 7.4f), back)), D(0f, 1.15f, 1.2f), 52f);
            shake = IsCalm ? 0f : 0.35f * Mathf.Sin(t * 21f);
        }
        else if (t < Sees)
        {
            float near = Rise(t, Above, Sees - Above);
            (at, looks, wide) = (D(-1.1f, 4.3f + 0.2f * near, 17.4f + 0.4f * near), D(0f, 7.15f, 24.1f), 40f);
        }
        else if (t < Runs) (at, looks, wide) = (Him.Face + Way(-0.35f, -0.22f, -1.35f + 0.25f * Rise(t, Sees, Runs - Sees)), Him.Face - Vector3.up * 0.04f, 40f);
        else if (t < Leaps)
        {
            float t1 = (t - Runs) / (Leaps - Runs);
            (at, looks, wide) = (D(Vector3.Lerp(V(-2.1f, 0.7f, 9.2f), V(-3.9f, 0.95f, 5.6f), Mathf.SmoothStep(0f, 1f, t1))), Him.Bones.Chest.position, 56f);
            shake = IsCalm ? 0f : 0.5f * Mathf.Sin(t * 33f);
        }
        else if (t < Stills)
        {
            float p = (t - Leaps) / (Stills - Leaps);
            (at, wide) = (D(Through(Glides, t)), Mathf.Lerp(56f, 60f, p));
            // Close past whoever hangs on his belt.
            float belt = Rise(t, Leaps + 1.6f, 1.2f) * (1f - Rise(t, Leaps + 3.7f, 1.1f));
            looks = Vector3.Lerp(Vector3.Lerp(Him.Bones.Chest.position, Him.Bones.Hips.position - Vector3.up * 0.1f, 0.75f * belt), Vector3.Lerp(Him.Face, Finger, 0.4f), Rise(p, 0.5f, 0.5f));
            tilt = IsCalm ? 0f : -7f * Mathf.Sin(p * Mathf.PI);
        }
        else if (t < Eyes)
        {
            Vector3 middle = (Finger + D(Glows(t))) / 2f;
            (at, looks, wide) = (middle + Way(0.4f - 0.04f * (t - Stills), 0.17f, 0.2f), middle, 34f);
        }
        else if (t < Bang) (at, looks, wide) = (Him.Face + Way(-0.16f, -0.05f, -0.98f + 0.1f * (t - Eyes)), Him.Face + Vector3.up * 0.05f, 36f);
        else if (t < Dust)
        {
            float since = t - Bang;
            (at, looks, wide) = (D(1.6f, 0.75f, 6.6f + 0.9f * (1f - Mathf.Exp(-5f * since))), D(0f, 1.75f, 0f), 60f);
            shake = IsCalm ? 0f : 3.4f * Mathf.Exp(-3f * since) * Mathf.Sin(since * 57f);
        }
        else
        {
            // What is left of him, and then those who are left.
            float back = Rise(t, Dust + 1f, Ends - Dust - 1.4f);
            (at, looks, wide) = (D(Vector3.Lerp(V(0.05f, 0.75f, 3.4f), V(0.1f, 1.5f, 9.4f), back)), D(Vector3.Lerp(V(-0.4f, 0.2f, 1.75f), V(0f, 1.45f, 0f), back)), 50f);
        }
        turn = Quaternion.LookRotation(looks - at) * Quaternion.Euler(shake, shake * 0.6f, shake * 0.4f + tilt);
    }
}
