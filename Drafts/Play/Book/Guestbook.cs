using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public enum BookWish : byte { Take, Give, Open, Shut, Turn }

public struct BookAsk
{
    public BookWish What;
    public int Sheet;
}

// The guest book of the castle: a real book that one of the two carries. B opens it in your hands while the game goes on, and whoever stands next to you can read along.
// Sits on the book itself. After Gait and Voice, so that the hands stay on the covers.
[DefaultExecutionOrder(28)]
public class Guestbook : Post<BookState, BookAsk>, IUsable
{
    // Not made yet: a cover, a page that turns, and a pen that scratches while nobody looks.
    const string OpenSound = "Rug lifted", PageSound = "Step carpet", ScratchSound = "Dust trickle";
    const float Near = 2.6f, Held = 0.45f, OpenTime = 0.45f, LeafTime = 0.4f, LooksDown = -38f, TooFast = 3.3f;
    static float Ahead = 0.36f, Below = 0.3f;

    public Transform Left, Spine, Leaf, LeftPage, RightPage;
    public Collider Solid;
    // The desk, while nobody has it.
    public Transform Desk;
    public Fixed Castle;
    public Material Clay;

    BookRules rules;
    BookWatch watch;
    Room[] rooms;
    MeshFilter leftInk, rightInk;
    float open, taken = 1f, leaf = 1f, bent, lookBack, sincePressed = float.PositiveInfinity;
    int leafWay, shownSheet = -1, shownHolder = BookState.Desk, here = -1;
    bool isShownOpen, isLeftOld = true, isRightOld = true, isPressed, isBelow, hasExplained;
    Vector3 from;
    Quaternion fromTurn;

    protected override string Line => "book";

    OwnBody BodyOf(int i) => Stage.Chain.Bodies[i];
    bool IsMine => State.Holder == Me;
    Vector3 Page => RightPage.position;

    void Awake()
    {
        rooms = Rooms.Of(Castle);
        (leftInk, rightInk) = (NewInk(LeftPage), NewInk(RightPage));
    }

    MeshFilter NewInk(Transform page)
    {
        var ink = new GameObject("Ink").AddComponent<MeshFilter>();
        ink.transform.SetParent(page, false);
        var look = ink.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clay, UnityEngine.Rendering.ShadowCastingMode.Off);
        return ink;
    }

    void Start()
    {
        if (Decides)
        {
            rules = new BookRules(State, System.Environment.TickCount);
            watch = new BookWatch(rules, rooms);
        }
        Tune.Slider("Book/Away from the eyes (m)", () => Ahead, v => Ahead = v, 0.2f, 0.7f);
        Tune.Slider("Book/Below the eyes (m)", () => Below, v => Below = v, 0f, 0.6f);
        Tune.Slider("Book/Somebody writes, soonest (s)", () => BookRules.Soonest, v => BookRules.Soonest = v, 1f, 600f);
        Tune.Slider("Book/Somebody writes, latest (s)", () => BookRules.Latest, v => BookRules.Latest = v, 1f, 900f);
        Tune.Button("Book/Give it to me", () => { if (Decides && rules.Take(Me, true, true)) Changed(); }, this);
        Tune.Button("Book/Somebody writes now", () => { if (Decides && rules.Creep(10000f, IsWatched())) Changed(); }, this);
    }

    public string Prompt => "Take the guest book";

    public void Use(Player player) => Ask(new BookAsk { What = BookWish.Take });

    protected override void Judge(BookAsk ask, int body)
    {
        Player who = Stage.Bodies[body];
        bool isNear = (who.transform.position - (State.Holder == BookState.Desk ? Desk.position : Stage.Bodies[1 - body].transform.position)).magnitude < Near + 0.6f;
        bool isRight = ask.What switch
        {
            BookWish.Take => rules.Take(body, isNear, IsAlone),
            BookWish.Give => rules.Give(body, isNear, IsAlone),
            BookWish.Open => rules.Open(body, true, BookThings.NameOf(who.Who)),
            BookWish.Shut => rules.Open(body, false, ""),
            _ => rules.Turn(body, ask.Sheet, BookPages.Sheets(State).Count),
        };
        if (isRight) Changed();
    }

    protected override void Heard(BookState before)
    {
        isLeftOld |= before == null || !before.Rooms.SequenceEqual(State.Rooms);
        isRightOld |= before == null || before.Lines.Count != State.Lines.Count;
        if (before != null && before.Scratches != State.Scratches) Scratch();
    }

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide(Time.deltaTime);
        Press();
    }

    void Decide(float delta)
    {
        // Nobody reads while running.
        if (State.IsOpen && Stage.Bodies[State.Holder].Speed.magnitude > TooFast && rules.Open(State.Holder, false, "")) Changed();
        (int lines, int drawn) = (State.Lines.Count, State.Rooms.Count);
        if (watch.Look(delta)) Changed();
        isLeftOld |= watch.HasDrawn;
        if (rules.Creep(delta, IsWatched()))
        {
            Changed();
            Scratch();
        }
        isRightOld |= lines != State.Lines.Count;
    }

    // Softly, from where the book is. It is shut, or somebody has just looked away.
    void Scratch() => Mixer.Here.Play(ScratchSound, transform.position, 0.35f);

    // By anybody who can see the paper, not only by whoever holds it.
    bool IsWatched()
    {
        if (!State.IsOpen && open <= 0f) return false;
        foreach (Player player in Stage.Bodies)
        {
            Vector3 way = Page - player.Eye.position;
            if (way.magnitude < 7f && Vector3.Angle(player.Eye.forward, way) < 60f && Vector3.Dot(way, transform.forward) > 0f) return true;
        }
        return false;
    }

    void Press()
    {
        Player me = Stage.Me;
        Keyboard keys = Keyboard.current;
        if (!me.HasControl)
        {
            isPressed = false;
            return;
        }
        if (keys.bKey.wasPressedThisFrame) (isPressed, sincePressed) = (true, 0f);
        sincePressed += Time.deltaTime;
        if (isPressed && !IsMine)
        {
            isPressed = false;
            if (State.Holder == BookState.Desk) Tell("The guest book is still on the desk.", 2.5f);
            else if (IsAlone) Ask(new BookAsk { What = BookWish.Take });
            else Tell("Your friend has the guest book.", 2.5f);
        }
        if (!IsMine) return;
        Vector3 to = Stage.Other.Eye.position - me.Eye.position;
        bool isFriendNear = to.magnitude < Near && Vector3.Angle(me.Eye.forward, to) < 40f;
        if (isPressed && sincePressed > Held)
        {
            isPressed = false;
            if (isFriendNear) Ask(new BookAsk { What = BookWish.Give });
            else Tell("Nobody close enough to give the book to.", 2f);
        }
        if (isPressed && keys.bKey.wasReleasedThisFrame)
        {
            isPressed = false;
            Ask(new BookAsk { What = State.IsOpen ? BookWish.Shut : BookWish.Open });
        }
        if (!State.IsOpen) return;
        float wheel = Mouse.current.scroll.ReadValue().y;
        int way = wheel < 0f || keys.pageDownKey.wasPressedThisFrame ? 1 : wheel > 0f || keys.pageUpKey.wasPressedThisFrame ? -1 : 0;
        if (way != 0 && leaf >= 1f) Ask(new BookAsk { What = BookWish.Turn, Sheet = State.Sheet + way });
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        Follow(delta);
        Hinge(delta);
        if (State.Holder != BookState.Desk && open > 0f)
        {
            Walker walker = BodyOf(State.Holder).Gait.Walker;
            // Both hands at the lower corners, thumbs on the paper.
            for (int i = 0; i < 2; i++) walker.Hand(i, transform.TransformPoint((i == 0 ? -1f : 1f) * 0.2f, -0.13f, 0.02f), 0.7f);
        }
        if (open > 0f) Fill();
    }

    void Follow(float delta)
    {
        if (State.Holder != shownHolder)
        {
            (from, fromTurn, taken) = (transform.position, transform.rotation, 0f);
            if (shownHolder != BookState.Desk) BodyOf(shownHolder).Gait.Arms = Gait.Posture.Hang;
            shownHolder = State.Holder;
            isLeftOld = true;
            if (IsMine && !hasExplained)
            {
                hasExplained = true;
                Tell("B  read      Hold B  give it to your friend", 7f);
            }
        }
        if (State.IsOpen != isShownOpen)
        {
            isShownOpen = State.IsOpen;
            Mixer.Here.Play(OpenSound, transform.position, 0.5f).pitch = isShownOpen ? 1.25f : 1.05f;
            (bent, lookBack) = (0f, IsMine ? Stage.Me.State.Up : 0f);
            if (isShownOpen && IsMine && State.Sheet == 0) Tell("Mouse wheel  turn the page", 4f);
        }
        Solid.enabled = State.Holder == BookState.Desk;
        taken = Mathf.MoveTowards(taken, 1f, delta / 0.35f);
        open = Mathf.MoveTowards(open, State.IsOpen ? 1f : 0f, delta / OpenTime);

        (Vector3 place, Quaternion turn) = (Desk.position, Desk.rotation);
        if (State.Holder != BookState.Desk)
        {
            OwnBody body = BodyOf(State.Holder);
            Player reader = Stage.Bodies[State.Holder];
            body.Gait.Arms = State.IsOpen ? Gait.Posture.Hold : Gait.Posture.Hang;
            // Shut it hangs on the belt, on the left.
            Transform hips = body.Gait.Walker.Body;
            (place, turn) = (hips.TransformPoint(-reader.Physique.Waist - 0.07f, -0.02f, 0.02f), hips.rotation * Quaternion.Euler(8f, -90f, 0f));
            float t = Mathf.SmoothStep(0f, 1f, open);
            if (t > 0f)
            {
                Vector3 eye = reader.Eye.position, ahead = reader.transform.forward;
                float room = Physics.Raycast(eye, ahead, out RaycastHit wall, Ahead + 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(wall.collider is CharacterController) ? Mathf.Max(0.2f, wall.distance - 0.15f) : Ahead;
                Vector3 read = eye + ahead * room + Vector3.down * Below;
                (place, turn) = (Vector3.Lerp(place, read, t), Quaternion.Slerp(turn, Quaternion.LookRotation(read - eye), t));
                if (IsMine) Nod(delta);
            }
            else if (IsMine && bent != 0f) bent = 0f;
        }
        float moved = Mathf.SmoothStep(0f, 1f, taken);
        transform.SetPositionAndRotation(Vector3.Lerp(from, place, moved), Quaternion.Slerp(fromTurn, turn, moved));
    }

    // The head goes down to the page by itself, and up again. The mouse can always do something else.
    void Nod(float delta)
    {
        if (bent >= OpenTime || !Stage.Me.HasControl) return;
        bent += delta;
        float up = Stage.Me.State.Up;
        // Whoever looked somewhere else in the meantime keeps looking there.
        if (!State.IsOpen && Mathf.Abs(up - LooksDown) > 14f && bent <= delta) bent = OpenTime;
        else Stage.Me.Look(new Vector2(0f, Mathf.MoveTowards(up, State.IsOpen ? Mathf.Min(up, LooksDown) : Mathf.Max(up, Mathf.Min(0f, lookBack + 38f)), 110f * delta) - up));
    }

    void Hinge(float delta)
    {
        float way = Mathf.SmoothStep(0f, 1f, open);
        Left.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-180f, -9f, way), 0f);
        Spine.localRotation = Quaternion.Euler(0f, Mathf.Lerp(-90f, -4.5f, way), 0f);
        // Before the book is open there is nothing to see of the paper.
        leftInk.gameObject.SetActive(open > 0.05f);
        rightInk.gameObject.SetActive(open > 0.05f);
        if (State.Sheet != shownSheet)
        {
            (leafWay, leaf) = (State.Sheet > shownSheet ? 1 : -1, shownSheet < 0 || open < 1f ? 1f : 0f);
            shownSheet = State.Sheet;
            isRightOld = true;
            if (leaf < 1f) Mixer.Here.Play(PageSound, transform.position, 0.5f).pitch = 1.7f;
        }
        leaf = Mathf.MoveTowards(leaf, 1f, delta / LeafTime);
        Leaf.gameObject.SetActive(leaf < 1f && open > 0.5f);
        // Turned over the spine, from right to left or back.
        float over = Mathf.SmoothStep(0f, 1f, leafWay > 0 ? leaf : 1f - leaf);
        Leaf.localRotation = Quaternion.Euler(0f, Mathf.Lerp(1f, 170f, over), 0f);
    }

    // One page a frame, and only while it is open.
    void Fill()
    {
        int room = Rooms.At(rooms, Stage.Bodies[Mathf.Max(0, State.Holder)].transform.position);
        bool isLow = transform.position.y < -2f;
        if (room >= 0 && room != here || isLow != isBelow) (here, isBelow, isLeftOld) = (room >= 0 ? room : here, isLow, true);
        if (isLeftOld)
        {
            isLeftOld = false;
            leftInk.sharedMesh = BookPages.Left(Sketches()).ToMesh(leftInk.sharedMesh);
        }
        // Halfway the turning page hides what is written.
        else if (isRightOld && (leaf >= 0.5f))
        {
            isRightOld = false;
            rightInk.sharedMesh = BookPages.Right(State).ToMesh(rightInk.sharedMesh);
        }
    }

    List<BookSketch> Sketches()
    {
        var sketches = new List<BookSketch>();
        foreach (BookRoom drawn in State.Rooms)
        {
            if (drawn.Place.y < -2f != isBelow) continue;
            Room room = rooms[drawn.Room];
            Quaternion turn = Quaternion.Euler(0f, drawn.Turn, 0f);
            Vector2 On(Vector3 inside)
            {
                Vector3 p = drawn.Place + turn * inside;
                return new Vector2(p.x, p.z);
            }
            var sketch = new BookSketch { Name = room.Name, IsOld = drawn.IsOld, IsHere = drawn.Room == here && !drawn.IsOld, Middle = On(room.Bounds.center) };
            foreach ((Vector3 a, Vector3 b) in Walls(room)) sketch.Walls.Add((On(a), On(b)));
            if (!drawn.IsOld)
                foreach (Fixed.Link link in Castle.Links)
                {
                    if (link.A != room && link.B != room) continue;
                    Room other = link.A == room ? link.B : link.A;
                    int which = System.Array.IndexOf(rooms, other);
                    if (State.Rooms.Exists(r => r.Room == which)) continue;
                    Transform port = room.At(link.A == room ? link.PortA : link.PortB);
                    Vector3 way = turn * room.transform.InverseTransformDirection(port.forward);
                    sketch.Unknown.Add((On(room.transform.InverseTransformPoint(port.position)), new Vector2(way.x, way.z)));
                }
            sketches.Add(sketch);
        }
        return sketches;
    }

    // The middle line of everything that is high, long and thin and stands on the floor. What hangs above a doorway is not a wall.
    static IEnumerable<(Vector3 a, Vector3 b)> Walls(Room room)
    {
        Transform solid = room.transform.Find("Solid") ?? room.transform.Find("Blocks");
        foreach (BoxCollider box in solid.GetComponentsInChildren<BoxCollider>())
        {
            Vector3 middle = room.transform.InverseTransformPoint(box.transform.TransformPoint(box.center)), size = box.size;
            if (size.y < 2f || middle.y - size.y / 2f > 1.2f || Mathf.Min(size.x, size.z) > 0.8f || Mathf.Max(size.x, size.z) < 0.8f) continue;
            Vector3 along = room.transform.InverseTransformDirection(size.x > size.z ? box.transform.right : box.transform.forward) * Mathf.Max(size.x, size.z) / 2f;
            yield return (middle - along, middle + along);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Destroy(leftInk.sharedMesh);
        Destroy(rightInk.sharedMesh);
    }
}
