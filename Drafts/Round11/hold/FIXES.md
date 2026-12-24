# Holding things: changes to existing files

Goes after everything in parts.txt.

## Assets/Scripts/Walker.cs

OLD
```
    public void Grab(int i, Vector3 handle)
```
NEW
```
    // The middle of an open palm.
    static readonly Vector3 Palm = new Vector3(0.021f, -0.075f, 0f);

    // The palm or the closed hand at this place and turned like this. Gives where it came: an arm is only so long.
    public Vector3 Has(int i, Vector3 at, Quaternion turn, bool isClosed)
    {
        Transform hand = Arms[i].End;
        Vector3 held = turn * (isClosed ? GripOf(i) : Vector3.Scale(new Vector3(Palm.x * -Side(i), Palm.y, Palm.z), hand.lossyScale)), wrist = at - held;
        Vector3 bend = transform.right * Side(i) * 0.6f - transform.forward * 0.3f - Vector3.up;
        Arms[i].Reach(wrist, bend, transform.forward);
        Gait.Hinge(Arms[i], Vector3.Cross(wrist - Arms[i].Upper.position, bend).normalized);
        hand.rotation = turn;
        return hand.position + held;
    }

    public void Grab(int i, Vector3 handle)
```

## Assets/Scripts/Gait.cs

OLD
```
    static void Hinge(Walker.Limb limb, Vector3 axis)
```
NEW
```
    public static void Hinge(Walker.Limb limb, Vector3 axis)
```

## Assets/Editor/Models/People.cs

OLD
```
            // The hand of the suitcase. Gait shows the one or the other. In the film everybody carries.
            if (Model.ForFilm || who.Role == Role.Nerd && side < 0f) model.Part("Fist", hand, Vector3.zero, Fist(PersonClothes.Hide(who.Skin), side)).gameObject.SetActive(false);
```
NEW
```
            // The hand that has something. Gait shows the one or the other.
            model.Part("Fist", hand, Vector3.zero, Fist(PersonClothes.Hide(who.Skin), side)).gameObject.SetActive(false);
```

## Assets/Scripts/Gait.cs

OLD
```
    // How far something pulls each hand
```
NEW
```
    // The right hand has something, and is shut around it. Whoever puts it there turns the hand, after this has been shown.
    [System.NonSerialized] public bool IsHolding, IsShut;
    // How far something pulls each hand
```

OLD
```
    GameObject fist;
    Quaternion openHand;
```
NEW
```
    GameObject fist, rightFist;
    Quaternion openHand, openRight;
    bool isTurned, wasShut;
```

OLD
```
            breathTime = Between(3.3f, 4.7f);
```
NEW
```
            Transform right = Walker.Arms[1].End, shut = right.Find("Fist");
            (openRight, rightFist) = (right.localRotation, shut != null ? shut.gameObject : null);
            breathTime = Between(3.3f, 4.7f);
```

OLD
```
            if (i > 0) continue;
```
NEW
```
            if (i > 0)
            {
                if (isTurned) limb.End.localRotation = openRight;
                isTurned = IsHolding;
                continue;
            }

```

OLD
```
    void Close()
    {
```
NEW
```
    void Close()
    {
        // Only when it changes: the film shuts this hand itself.
        if (rightFist != null && wasShut != IsShut)
        {
            wasShut = IsShut;
            rightFist.SetActive(IsShut);
            Walker.Arms[1].End.GetComponent<MeshRenderer>().enabled = !IsShut;
        }

```

## Assets/Scripts/Night/Bags.cs

OLD
```
        gait.CaseHigh = Held(body) == Good.Suitcase ? Embrace.HandleHigh : 0f;
```
NEW
```
        Good held = Held(body);
        gait.CaseHigh = held == Good.Suitcase ? Embrace.HandleHigh : 0f;
        (gait.IsHolding, gait.IsShut) = (isLaden || Grips.IsInHand(held), Grips.IsClosed(held));
```

OLD
```
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), turn = heading * Quaternion.Euler(0f, 180f, 0f);
        Vector3 half = thing.Bounds.extents, place = who.Eye.position + heading * Quaternion.Euler(-Mathf.Clamp(who.State.Up, -30f, 25f), 0f, 0f) * new Vector3(0.17f + half.x * 0.5f, -0.26f - half.y * 0.5f, 0.42f + half.z);
        gait.Walker.Hand(1, place + heading * new Vector3(0.03f, -Mathf.Min(0.05f, half.y), -half.z), 0.7f);
        thing.transform.SetPositionAndRotation(place - turn * thing.Bounds.center, turn);
```
NEW
```
        Quaternion view = Quaternion.Euler(-who.State.Up, who.transform.eulerAngles.y, 0f);
        Grips.Hold(gait.Walker, thing.transform, now.What, who.Eye.position, view, now.What == Good.Broom ? Tools.Now.SwingOf(now.Body) : Quaternion.identity);
```

OLD
```
    // It looks at whoever holds it. The case
```
NEW
```
    // Grips knows how each of them is held. The case
```

## Assets/Scripts/Night/Tools.cs

OLD
```
            if (thing != null && held >= Good.Torch) Hold(held, thing, who, now.Swung);
```
NEW
```

```

OLD
```
    // Bags lets everything look at whoever holds it. A tool points the other way, and turns around where the hand has it.
    static void Hold(Good held, Transform thing, Player who, float swung)
    {
        Bounds size = thing.GetComponent<LootThing>().Bounds;
        float half = size.extents.z, up = Mathf.Clamp(who.State.Up, -60f, 60f);
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), turn = heading * Quaternion.Euler(-up, 0f, 0f);
        Vector3 hand = thing.position + thing.rotation * size.center - heading * Vector3.forward * half;
        if (held == Good.Broom) turn = heading * Quaternion.Euler(BroomRules.Pitch(swung), 0f, 0f) * Quaternion.Euler(0f, BroomRules.Aside(swung), 0f);
        // The paper stands up, so that one can read it.
        if (held == Good.Spell) turn = heading * Quaternion.Euler(-62f, 0f, 0f);
        // The broom is held a hand below its end.
        thing.SetPositionAndRotation(hand + turn * (Vector3.forward * (held == Good.Broom ? half - 0.35f : half) - size.center), turn);
    }
```
NEW
```
    // How the broom stands in the hand, for Bags.
    public Quaternion SwingOf(int body) => Quaternion.Euler(BroomRules.Pitch(shown[body].Swung), 0f, 0f) * Quaternion.Euler(0f, BroomRules.Aside(shown[body].Swung), 0f);
```

## Assets/Scripts/Night/Embrace.cs

OLD
```
    const float Close = 0.1f, Lags
```
NEW
```
    const float Lags
```

OLD
```
low = Low(eye, size.y);
```
NEW
```
low = Grips.Low(what, eye);
```

OLD
```
who.Physique.Radius + Close + size.z / 2f
```
NEW
```
Grips.Far(who.Physique.Radius, thing.Bounds)
```

OLD
```
        Vector3 place = feet + heading * new Vector3(swing * 0.02f * rocks, 0f, far - Mathf.Min(pressed, Gives)) + Vector3.up * (low + Mathf.Abs(swing) * 0.02f * rocks);
        Quaternion turn = heading * Quaternion.Euler(-5f, 0f, swing * 2.5f * rocks) * Quaternion.Euler(0f, 180f, 0f);
        thing.transform.SetPositionAndRotation(place - turn * new Vector3(thing.Bounds.center.x, 0f, thing.Bounds.center.z), turn);
        float grip = Mathf.Min(low + size.y * 0.45f, eye - 0.4f);
        for (int i = 0; i < 2; i++) walker.Hand(i, place + heading * new Vector3((i == 0 ? -1f : 1f) * (size.x / 2f + 0.02f), 0f, -size.z * 0.2f) + Vector3.up * (grip - low), 0.5f);
    }

    // How high its underside hangs. The top comes to just below the eyes: the floor and what is near are gone, the way itself is not. Never through the floor.
    static float Low(float eye, float high) => Mathf.Max(0.1f, Mathf.Min(eye - 0.06f, eye - 0.35f + high / 2f) - high);
```
NEW
```
        Grips.Before(walker, thing.transform, what, thing.Bounds, feet, eye, who.Physique.Radius, heading, swing * rocks, Mathf.Min(pressed, Gives));
    }
```

OLD
```
    public void Hold(Player who, Walker walker, LootThing thing, bool isMine, float delta)
```
NEW
```
    public void Hold(Player who, Walker walker, LootThing thing, Good what, bool isMine, float delta)
```

## Assets/Scripts/Night/Bags.cs

OLD
```
            embraces[now.Body].Hold(who, gait.Walker, thing, now.Body == Me, delta);
```
NEW
```
            embraces[now.Body].Hold(who, gait.Walker, thing, now.What, now.Body == Me, delta);
```
