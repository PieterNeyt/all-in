using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The platform before the front door. Whoever comes to the lobby walks up to a free place and stands there; you are always at the first one.
// It only shows what the network says (NetPlayer), and decides nothing. Before the Gait of the bodies.
[DefaultExecutionOrder(-10)]
public class LobbyStage : MonoBehaviour
{
    public const float Zoom = 33f;
    // Towards the eye.
    const float Front = 180f;
    const float Pace = 1.35f, Quick = 230f, Widest = 52f, Rises = 2.6f, Low = 0.55f, Flares = 2.2f, Swing = 88f, Talks = 0.15f;

    // Where the eye stands and looks.
    public Transform View;
    // By the number of their Speaker.
    public Gait[] Bodies;
    // How far above the feet the name of each hangs.
    public float[] Highs;
    // Yours first. The others come from the side of their place, along the door.
    public Transform[] Places;
    public Light[] Candles;
    // Only on while somebody looks.
    public GameObject Lamps;
    // Left, right.
    public Transform[] Doors;
    public Light Within;

    class Place
    {
        public NetPlayer Who;
        public int Body = -1;
        public Vector3 At;
        public float Turn, Flare, Rise, UntilLook, UntilPose;
        public int Looks;
        public readonly Queue<Vector3> Way = new Queue<Vector3>();
    }

    readonly Place[] all = { new Place(), new Place(), new Place(), new Place() };
    float[] full;
    float inside;
    bool isGoing;

    public bool IsOpen { get; private set; }

    void Awake()
    {
        full = System.Array.ConvertAll(Candles, c => c.intensity);
        inside = Within.intensity;
        Within.intensity = 0f;
        Show(false);
    }

    public void Show(bool isOpen)
    {
        IsOpen = isOpen;
        Lamps.SetActive(isOpen);
        foreach (Gait body in Bodies) body.gameObject.SetActive(false);
        foreach (Place place in all) (place.Who, place.Body) = (null, -1);
        // Whoever was here first stands there already.
        if (isOpen) Seat(false);
    }

    // The one at this place, and where his name hangs. Null when nobody is there.
    public NetPlayer At(int which, out Vector3 name)
    {
        Place place = all[which];
        name = place.At + Vector3.up * (place.Body < 0 ? 0f : Highs[place.Body]);
        return place.Body < 0 ? null : place.Who;
    }

    void Update()
    {
        if (!IsOpen) return;
        if (!isGoing) Seat(true);
        int coming = System.Array.FindLastIndex(all, IsComing);
        for (int i = 0; i < all.Length; i++)
        {
            Place place = all[i];
            place.Flare = Mathf.MoveTowards(place.Flare, 0f, Time.deltaTime * Flares);
            Candles[i].intensity = full[i] * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 3.5f, i * 7f) + 2.5f * place.Flare * place.Flare);
            if (place.Body < 0) continue;
            Move(place);
            Gait body = Bodies[place.Body];
            body.transform.SetPositionAndRotation(place.At, Quaternion.Euler(0f, place.Turn, 0f));
            place.Rise = Mathf.MoveTowards(place.Rise, 0f, Time.deltaTime * Rises);
            body.Crouch = Mathf.SmoothStep(0f, Low, place.Rise);
            Live(i, body, coming);
        }
    }

    static readonly System.Predicate<Place> IsComing = place => place.Way.Count > 0;

    void Seat(bool isWalking)
    {
        foreach (Place place in all)
            if (place.Who is object && !NetPlayer.Everybody.Contains(place.Who)) place.Who = null;
        foreach (NetPlayer player in NetPlayer.Everybody)
            if (PlaceOf(player) < 0) Enter(player, isWalking && player != NetPlayer.Mine);
        for (int body = 0; body < Bodies.Length; body++)
            if (Bodies[body].gameObject.activeSelf && !IsTaken(body)) Bodies[body].gameObject.SetActive(false);
        foreach (Place place in all)
        {
            int body = place.Who == null ? -1 : (int)place.Who.Who;
            if (body == place.Body) continue;
            // Somebody else in the same place: the candle flares up, and he straightens his back.
            if (place.Body >= 0 && body >= 0) (place.Flare, place.Rise, place.Looks, place.UntilLook, place.UntilPose) = (1f, 1f, -1, 1.5f, 1.2f);
            place.Body = body;
            if (body < 0) continue;
            Bodies[body].Arms = Gait.Posture.Hang;
            Bodies[body].gameObject.SetActive(true);
        }
    }

    int PlaceOf(NetPlayer player)
    {
        for (int i = 0; i < all.Length; i++) if (all[i].Who == player) return i;
        return -1;
    }

    bool IsTaken(int body)
    {
        foreach (Place place in all) if (place.Who != null && (int)place.Who.Who == body) return true;
        return false;
    }

    void Enter(NetPlayer player, bool isWalking)
    {
        int which = player == NetPlayer.Mine ? 0 : 1;
        while (all[which].Who != null) which++;
        Place place = all[which];
        Vector3 there = Places[which].position;
        place.Who = player;
        (place.At, place.Turn, place.Looks, place.UntilLook, place.UntilPose) = (there, Front, -1, Random.Range(1f, 3f), Random.Range(4f, 9f));
        place.Way.Clear();
        if (!isWalking) return;
        // From outside the picture, behind whoever stands there.
        float side = Mathf.Sign(there.x), lane = there.z + 0.75f;
        place.At = new Vector3(side * 4.1f, there.y, lane);
        place.Turn = -90f * side;
        place.Way.Enqueue(new Vector3(there.x + side * 0.35f, there.y, lane));
        place.Way.Enqueue(there);
    }

    void Move(Place place)
    {
        float wanted = isGoing ? 0f : Front;
        if (place.Way.Count > 0)
        {
            Vector3 to = place.Way.Peek() - place.At;
            float step = Pace * Time.deltaTime;
            if (to.magnitude <= step)
            {
                place.At = place.Way.Dequeue();
                if (place.Way.Count == 0) place.Flare = 0.6f;
            }
            else place.At += to.normalized * step;
            wanted = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }
        place.Turn = Mathf.MoveTowardsAngle(place.Turn, wanted, Quick * Time.deltaTime);
    }

    // They look at who comes in, then at who talks, and otherwise a while at you, at each other, or into the dark.
    void Live(int me, Gait body, int coming)
    {
        Place place = all[me];
        bool isWalking = place.Way.Count > 0;
        body.HasLook = !isWalking;
        if (isWalking) return;
        place.UntilLook -= Time.deltaTime;
        if (place.UntilLook <= 0f)
        {
            place.UntilLook = Random.Range(2.5f, 6.5f);
            place.Looks = Random.value < 0.45f ? -1 : Random.Range(0, all.Length);
        }
        place.UntilPose -= Time.deltaTime;
        if (place.UntilPose <= 0f)
        {
            place.UntilPose = Random.Range(5f, 12f);
            body.Arms = body.Arms != Gait.Posture.Hang ? Gait.Posture.Hang : (Speaker)place.Body switch { Speaker.Driver => Gait.Posture.Hips, Speaker.Bro => Gait.Posture.Flex, _ => Gait.Posture.Hold };
        }
        int looks = coming >= 0 ? coming : Talker(me);
        if (looks < 0) looks = place.Looks;
        Vector3 eyes = body.Walker.Head.position, at;
        if (looks < 0 || looks == me) at = View.position;
        // At an empty place he looks past it, to where they come from.
        else at = all[looks].Body < 0 ? Places[looks].position + new Vector3(0f, 1.2f, -2.5f) : Bodies[all[looks].Body].Walker.Head.position + Vector3.up * 0.2f;
        body.LookAt = eyes + Ahead(at - eyes);
    }

    // Everybody stands in a row: only the head turns, never the whole body.
    static Vector3 Ahead(Vector3 way)
    {
        float across = Mathf.DeltaAngle(Front, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), flat = new Vector2(way.x, way.z).magnitude;
        return Quaternion.Euler(0f, Front + Mathf.Clamp(across, -Widest, Widest), 0f) * new Vector3(0f, way.y, flat);
    }

    int Talker(int me)
    {
        for (int i = 0; i < all.Length; i++) if (i != me && all[i].Body >= 0 && Talk.Loudness((Speaker)all[i].Body) > Talks) return i;
        return -1;
    }

    // The doors swing in, they turn round and go, and the eye goes after them.
    public IEnumerator GoIn(Transform eye, float time, bool isCalm)
    {
        isGoing = true;
        for (int i = 0; i < all.Length; i++)
        {
            Place place = all[i];
            if (place.Body < 0) continue;
            Bodies[place.Body].Arms = Gait.Posture.Hang;
            place.Way.Clear();
            Vector3 to = Doors[0].position;
            place.Way.Enqueue(new Vector3(place.At.x * 0.45f, place.At.y, to.z - 0.2f));
            place.Way.Enqueue(new Vector3(place.At.x * 0.4f, place.At.y, to.z + 9f));
        }
        StartCoroutine(Open(eye, isCalm));
        yield return new WaitForSeconds(time);
    }

    // Slower and slower, until Passage has the picture: however long the night takes to load, nothing stands still.
    IEnumerator Open(Transform eye, bool isCalm)
    {
        const float far = 5.5f;
        Vector3 from = eye.position, ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            float open = Mathf.SmoothStep(0f, 1f, t / 1.9f);
            for (int i = 0; i < 2; i++) Doors[i].localRotation = Quaternion.Euler(0f, (i == 0 ? -1f : 1f) * Swing * open, 0f);
            Within.intensity = inside * open;
            if (!isCalm) eye.position = from + ahead * (far * t * t / (t * t + 14f)) + Vector3.up * (0.02f * Mathf.Sin(t * 2.6f));
            yield return null;
        }
    }
}
