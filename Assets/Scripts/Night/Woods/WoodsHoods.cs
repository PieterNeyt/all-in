using System;
using System.Linq;
using UnityEngine;

// Who prays before the gate: hoods with nobody in them, and between those everybody who plays along, overgrown. They stand along both sides of the way to it, with their back to you, until the heart is out. Then all of them turn at once. In the chase they only look, and let you through; when he is past, the ground takes them.
public class WoodsHoods : WoodsPart
{
    // On both sides of the way ahead one sees nothing beyond this, in degrees; more than any screen shows. How far they stay from the middle of the path, from you and from each other.
    const float Sees = 66f, FromPath = 2.4f, FromYou = 3f, Apart = 0.8f;
    // How long they take to turn, and how much sooner the hood goes than what hangs below it.
    const float TurnTime = 0.5f, Ahead = 0.14f;
    // Seconds before they are behind you at the trunk.
    const float ToTrunk = 5f;
    // Within so many metres one sees every fold.
    const float Close = 4.5f;
    // How overgrown the friends are before and after, and how crooked they hold their head.
    const float BarkBefore = 0.3f, Crooked = 13f;

    // By WoodsRobesSetup. Models and Barks by number of the Speaker.
    public Transform[] Robes, Cowls;
    public GameObject[] Models, Barks;

    // First the friends, then the hoods.
    Transform[] bodies, heads;
    Quaternion[] rests;
    Renderer[][] looks;
    WoodsBarkSuit[] suits = new WoodsBarkSuit[0];
    float[] turned, wanted;
    int[] steps;
    bool isTurning;

    void Awake() => gameObject.SetActive(false);

    public override void Leave()
    {
        for (int i = 0; i < suits.Length; i++)
        {
            suits[i].TakeOff();
            Destroy(bodies[i].gameObject);
        }
        (suits, bodies, isTurning) = (new WoodsBarkSuit[0], null, false);
        gameObject.SetActive(false);
    }

    public override void Show(WoodsMoment now)
    {
        // Through a hole you do not see that far aside.
        bool isThere = now.Stage is > WoodsStage.Holes and <= WoodsStage.Chase || now.Stage == WoodsStage.Holes && now.Eye.z > WoodsMap.HolesFrom;
        if (gameObject.activeSelf != isThere) gameObject.SetActive(isThere);
        if (!isThere) return;
        if (bodies == null) Gather();
        if (now.Stage == WoodsStage.Hush) Turn(now);
        else for (int i = 0; i < bodies.Length; i++) Creep(i, now);
        Detail(now.Eye);
        foreach (WoodsBarkSuit suit in suits) suit.Show(now.IsFrom(WoodsStage.Hush) ? 1f : BarkBefore);
    }

    // One mesh LOD simpler than usual, but the nearest friend and the hoods that are close are whole.
    void Detail(Vector3 eye)
    {
        float Far(int i) => (bodies[i].localPosition - eye).sqrMagnitude;
        int nearest = 0;
        for (int i = 1; i < suits.Length; i++) if (Far(i) < Far(nearest)) nearest = i;
        for (int i = 0; i < bodies.Length; i++)
        {
            bool isWhole = Far(i) < Close * Close && (i >= suits.Length || i == nearest);
            foreach (Renderer part in looks[i]) part.meshLodSelectionBias = !isWhole ? 1f : i < suits.Length ? 0f : -1f;
        }
    }

    void Gather()
    {
        int[] friends = Crew.Now.Playing.Where(b => NightRules.Has(Woods.Now.State.In, b)).ToArray();
        Walker[] standing = friends.Select(Stand).ToArray();
        suits = friends.Select((who, i) => new WoodsBarkSuit(Barks[who], standing[i].transform, false)).ToArray();
        bodies = standing.Select(w => w.transform).Concat(Robes).ToArray();
        heads = standing.Select(w => w.Head).Concat(Cowls).ToArray();
        rests = heads.Select((h, i) => i < friends.Length ? h.localRotation : Quaternion.identity).ToArray();
        looks = Array.ConvertAll(bodies, b => b.GetComponentsInChildren<Renderer>(true));
        (turned, wanted, steps) = (new float[bodies.Length], new float[bodies.Length], new int[bodies.Length]);
        for (int i = 0; i < bodies.Length; i++)
        {
            bodies[i].localPosition = AtGate(i);
            steps[i] = -1;
            Put(i, turned[i] = To(WoodsMap.Gate - AtGate(i)), 0f, 0f);
        }
    }

    Walker Stand(int who)
    {
        GameObject one = Instantiate(Models[who], transform);
        var walker = one.AddComponent<Walker>();
        walker.Find((Speaker)who, Walker.Hold.Side);
        Vector3 place = one.transform.position, right = one.transform.right;
        walker.Stand(place, one.transform.rotation, place + right * walker.Apart(0), place + right * walker.Apart(1), Quaternion.identity);
        for (int i = 0; i < 2; i++)
        {
            walker.Open(i);
            walker.Hand(i, walker.Hanging(i));
        }
        return walker;
    }

    static float To(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
    static Vector3 Off(float angle, float far) => Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, far);

    void Put(int i, float turn, float head, float crooked)
    {
        bodies[i].localRotation = Quaternion.Euler(0f, turn, 0f);
        heads[i].localRotation = Quaternion.Euler(0f, head, 0f) * rests[i] * Quaternion.Euler(0f, 0f, i < suits.Length ? crooked * Crooked : 0f);
    }

    // ---- Where they stand

    // Which place in the crowd: the friends are spread through it.
    int PlaceOf(int i) => (i * 11 + 4) % bodies.Length;

    // Two crowds with a lane between them, wide enough for everybody who will have to run through it.
    Vector3 AtGate(int i)
    {
        int place = PlaceOf(i), row = place / 2 / 5, along = place / 2 % 5;
        float side = place % 2 == 0 ? 1f : -1f;
        return WoodsMap.Altar + new Vector3(-1.6f + 1.9f * along + 0.9f * (row % 2) + 0.3f * Mathf.Sin(i * 5.1f), 0f, side * (2.5f + 1.15f * row + 0.2f * Mathf.Sin(i * 3.7f)));
    }

    // Behind whoever stands before the man, between him and the gate, on both sides of the path.
    Vector3 AtTrunk(int i)
    {
        int place = PlaceOf(i), row = place / 7, along = place % 7;
        float side = along % 2 == 0 ? 1f : -1f;
        return OffPath(WoodsMap.Trunk + Off(190f + side * (14.5f + 9f * (along / 2) + 4.5f * (row % 2)) + 1.5f * Mathf.Sin(i * 4.3f), 10.2f + 1.3f * row));
    }

    // Nobody ever has to walk around one: straight aside until the path is free.
    static Vector3 OffPath(Vector3 at)
    {
        Vector3 from = WoodsMap.Path[0];
        float least = float.MaxValue;
        for (int i = 1; i < WoodsMap.Path.Length; i++)
        {
            Vector3 a = WoodsMap.Path[i - 1], way = WoodsMap.Path[i] - a, on = a + way * Mathf.Clamp01(Vector3.Dot(at - a, way) / way.sqrMagnitude);
            if ((at - on).sqrMagnitude >= least) continue;
            (least, from) = ((at - on).sqrMagnitude, on);
        }
        Vector3 aside = at - from;
        if (aside.sqrMagnitude < 0.01f) aside = Vector3.left;
        return aside.magnitude < FromPath ? from + aside.normalized * FromPath : at;
    }

    // Not in a tree, and not in what already stands there.
    bool IsFree(int which, Vector3 at, WoodsMoment now)
    {
        Vector3 you = new Vector3(now.Eye.x, 0f, now.Eye.z);
        if (at.z < WoodsMap.HolesTo + 1f || (at - WoodsMap.Trunk).magnitude < 7f) return false;
        if ((at - you).magnitude < FromYou || (OffPath(at) - at).sqrMagnitude > 0.001f) return false;
        for (int i = 0; i < bodies.Length; i++) if (i != which && (bodies[i].localPosition - at).sqrMagnitude < Apart * Apart) return false;
        return !Physics.CheckSphere(transform.TransformPoint(at + Vector3.up), 0.35f, ~0, QueryTriggerInteraction.Ignore);
    }

    static bool IsSeen(Vector3 at, WoodsMoment now)
    {
        Vector3 way = at + Vector3.up * 1.1f - now.Eye;
        return Vector3.Angle(now.Ahead, way) < Sees + Mathf.Atan(0.9f / Mathf.Max(0.3f, way.magnitude)) * Mathf.Rad2Deg;
    }

    // ---- When they move

    void Creep(int i, WoodsMoment now)
    {
        isTurning = false;
        Vector3 at = bodies[i].localPosition;
        if (now.Stage == WoodsStage.Chase)
        {
            float gone = Mathf.Max(0f, WoodsChase.ManAt(now.Since) - WoodsChase.Progress(at) - 3f);
            bodies[i].localPosition = new Vector3(at.x, -0.35f * gone, at.z);
            turned[i] = To(now.Eye - at);
            Put(i, turned[i], 0f, 1f);
            return;
        }
        if (IsSeen(at, now)) return;
        int step = now.Stage == WoodsStage.Tree && now.Since > ToTrunk + 0.3f * (i % 7) ? 0 : -1;
        if (step >= 0 && step != steps[i])
        {
            Vector3 to = AtTrunk(i);
            if (!IsSeen(to, now) && IsFree(i, to, now)) (bodies[i].localPosition, at, steps[i]) = (to, to, step);
        }
        // They look at the gate, but whoever walks around them never sees more than a back.
        Vector3 you = now.Eye - at, gate = WoodsMap.Gate - at;
        turned[i] = To(steps[i] < 0 && Vector3.Angle(new Vector3(you.x, 0f, you.z), gate) > 105f ? gate : -you);
        Put(i, turned[i], 0f, 0f);
    }

    void Turn(WoodsMoment now)
    {
        if (!isTurning)
        {
            isTurning = true;
            for (int i = 0; i < bodies.Length; i++) (steps[i], wanted[i]) = (-1, turned[i] + Mathf.DeltaAngle(turned[i], To(now.Eye - bodies[i].localPosition)));
        }
        float since = now.Since - WoodsTimes.Turn, body = Mathf.SmoothStep(0f, 1f, (since - Ahead) / TurnTime), head = Mathf.SmoothStep(0f, 1f, since / TurnTime);
        for (int i = 0; i < bodies.Length; i++) Put(i, Mathf.Lerp(turned[i], wanted[i], body), (wanted[i] - turned[i]) * (head - body), head);
        if (since < TurnTime + Ahead) return;
        for (int i = 0; i < bodies.Length; i++) turned[i] = wanted[i];
    }
}
