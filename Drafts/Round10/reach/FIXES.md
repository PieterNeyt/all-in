# Reach: changes to existing files

Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/reach/FIXES.md`. Made by Check/blocks.mjs.

## Assets/Scripts/Player.cs

OLD
```
    const float Forgiven = 0.12f, SteepestLook = 85f, Reach = 2.2f, BlockedAfter = 0.3f, Ahead = 0.4f;
```
NEW
```
    const float Forgiven = 0.12f, SteepestLook = 85f, BlockedAfter = 0.3f, Ahead = 0.4f;
```

OLD
```
PushAgain = 0.4f, HandsReach = 2.9f, Thick = 0.3f, StaysWith = 8f;
    static readonly RaycastHit[] around = new RaycastHit[32];
```
NEW
```
PushAgain = 0.4f, HandsReach = 3.5f;
    static readonly Collider[] around = new Collider[256];
    static readonly RaycastHit[] between = new RaycastHit[32];
```

OLD
```
    public string About { get; private set; } = "";
```
NEW
```
    public string About { get; private set; } = "";
    // Where in the world the thing is that the line is about.
    public Vector3? Spot { get; private set; }
```

OLD
```
        bool isTooHigh = false;
        RaycastHit hit = default;
        IUsable usable = aimed = held ?? Aim(out hit, out isTooHigh);
        string prompt = usable == null ? "" : isTooHigh ? Physique.IsStrong ? Prompts.Other("Only the tall one can reach it") : Prompts.No("Too high") : usable.Prompt;
```
NEW
```
        Collider solid = null;
        Vector3 place = Vector3.zero;
        IUsable usable = aimed = held ?? Aim(out solid, out place);
        Spot = usable == null ? null : solid != null ? place : heldAt != null ? heldAt.TransformPoint(grip) : null;
        string prompt = usable == null ? "" : usable.Prompt;
```

OLD
```
        else if (isUsing && usable != null && !isTooHigh) Begin(usable, hit);
```
NEW
```
        else if (isUsing && usable != null) Begin(usable, solid, place);
```

OLD
```
    // What the middle of the view is on. Is there nothing to do, then the nearest thing around it that is in sight.
    IUsable Aim(out RaycastHit best, out bool isTooHigh)
    {
        isTooHigh = false;
        if (Physics.Raycast(Eye.position, Eye.forward, out best, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            IUsable exact = best.collider.GetComponentInParent<IUsable>();
            isTooHigh = exact != null && IsTooHigh(best.collider);
            if (exact != null && (isTooHigh || exact.Prompt != "")) return exact;
        }
        IUsable found = null;
        float least = float.PositiveInfinity;
        int count = Physics.SphereCastNonAlloc(Eye.position, Thick, Eye.forward, around, Reach - Thick, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            RaycastHit near = around[i];
            // What it begins in has no place.
            if (near.distance <= 0f || near.transform == transform) continue;
            IUsable usable = near.collider.GetComponentInParent<IUsable>();
            if (usable == null || IsTooHigh(near.collider)) continue;
            string prompt = usable.Prompt;
            if (prompt == "") continue;
            Vector3 way = near.point - Eye.position;
            if (Physics.Raycast(Eye.position, way, out RaycastHit first, way.magnitude - 0.02f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && first.collider.GetComponentInParent<IUsable>() != usable) continue;
            // What can be done goes before what cannot, and the last one keeps a little ahead so that it does not flicker.
            float off = Vector3.Angle(Eye.forward, way) + (Prompts.IsRefusal(prompt) ? 45f : 0f) - (usable == aimed ? StaysWith : 0f);
            if (off < least) (least, found, best) = (off, usable, near);
        }
        return found;
    }

    bool IsTooHigh(Collider thing) => thing.bounds.min.y - transform.position.y > Physique.High;

    void Begin(IUsable usable, RaycastHit hit)
```
NEW
```
    // The thing in reach that is nearest to the middle of the view and in sight. How tall this body is makes no difference.
    IUsable Aim(out Collider best, out Vector3 place)
    {
        (best, place) = (null, Vector3.zero);
        IUsable found = null;
        float least = TouchRules.Wide, half = (TouchRules.Above + TouchRules.Below) / 2f;
        Vector3 feet = transform.position;
        int count = Physics.OverlapBoxNonAlloc(feet + Vector3.up * (TouchRules.Above - half), new Vector3(TouchRules.Far, half, TouchRules.Far), around, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider solid = around[i];
            IUsable usable = solid.transform == transform ? null : solid.GetComponentInParent<IUsable>();
            string prompt = usable == null ? "" : usable.Prompt;
            if (prompt == "") continue;
            float later = (Prompts.IsRefusal(prompt) ? TouchRules.Refused : 0f) - (usable == aimed ? TouchRules.Stays : 0f);
            Vector3 near = InView(solid);
            // Is the best of it hidden, then its middle or its nearest side.
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = k == 0 ? near : k == 1 ? solid.bounds.center : Nearest(solid, Eye.position);
                float off = TouchRules.Off(Eye.InverseTransformPoint(at)) + later;
                if (off >= least || !TouchRules.IsInReach(feet, at) || !IsInSight(solid, usable, at)) continue;
                (least, found, best, place) = (off, usable, solid, near);
                break;
            }
        }
        return found;
    }

    // Where a thing comes closest to the middle of the view, as far as the hands go.
    Vector3 InView(Collider solid)
    {
        Vector3 eye = Eye.position, ahead = Eye.forward, near = solid.bounds.center;
        float most = TouchRules.Along(ahead);
        for (int i = 0; i < 4; i++) near = Nearest(solid, eye + ahead * Mathf.Clamp(Vector3.Dot(near - eye, ahead), 0f, most));
        return near;
    }

    static Vector3 Nearest(Collider solid, Vector3 place) => solid is CharacterController ? solid.bounds.ClosestPoint(place) : solid.ClosestPoint(place);

    // Never through a wall or a door. People, and what the thing lies in, are not in the way.
    bool IsInSight(Collider solid, IUsable usable, Vector3 place)
    {
        Vector3 way = place - Eye.position;
        int count = Physics.RaycastNonAlloc(Eye.position, way, between, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider first = between[i].collider;
            if (first is CharacterController) continue;
            IUsable other = first.GetComponentInParent<IUsable>();
            if (other == usable) continue;
            if (other is Door || other is ShutDoor || (Nearest(solid, between[i].point) - between[i].point).magnitude > TouchRules.Lies) return false;
        }
        return true;
    }

    void Begin(IUsable usable, Collider solid, Vector3 place)
```

OLD
```
(usable, hit.collider.transform, hit.collider.transform.InverseTransformPoint(hit.point), 0f, 0f);
```
NEW
```
(usable, solid.transform, solid.transform.InverseTransformPoint(place), 0f, 0f);
```

## Assets/Scripts/Physique.cs

OLD
```
    // From the floor. Low is how much room you need above the floor when you crouch, High is the highest thing you can touch.
    public float Eye, Tall, Low, High;
```
NEW
```
    // From the floor. Low is how much room you need above the floor when you crouch. What you can touch is the same for both, see TouchRules.
    public float Eye, Tall, Low;
```

OLD
```
    Physique(float eye, float tall, float low, float high, float radius,
```
NEW
```
    Physique(float eye, float tall, float low, float radius,
```

OLD
```
(Eye, Tall, Low, High, Radius, Waist, Mass, IsStrong) = (eye, tall, low, high, radius, waist, mass, isStrong);
```
NEW
```
(Eye, Tall, Low, Radius, Waist, Mass, IsStrong) = (eye, tall, low, radius, waist, mass, isStrong);
```

OLD
```
new Physique(1.76f, 1.95f, 1.15f, 2.6f, 0.22f,
```
NEW
```
new Physique(1.76f, 1.95f, 1.15f, 0.22f,
```

OLD
```
new Physique(1.4f, 1.6f, 0.8f, 2.05f, 0.34f,
```
NEW
```
new Physique(1.4f, 1.6f, 0.8f, 0.34f,
```

OLD
```
        Tune.Slider($"Player/{name}/Reaches up to", () => body.High, v => body.High = v, 1f, 4f);
    }
```
NEW
```
    }
```

## Assets/Scripts/KeyLine.cs

OLD
```
    public float High => (size + 15f) * strip.transform.localScale.y;
```
NEW
```
    public float High => (size + 15f) * strip.transform.localScale.y;
    public float Wide => wide * strip.transform.localScale.x;
```

## Assets/Scripts/HudRules.cs

OLD
```
    // The hour of the scene, from 0 at noon.
```
NEW
```
    const float BelowThing = 46f, BelowDot = 44f;

    // Where the line about a thing goes, from the middle of the screen: just below it, always below the dot, above the highest subtitle and beside the slots.
    public static Vector2 PromptAt(Vector2 thing, float wide, float high, float aspect, int subtitleFont)
    {
        float side = Math.Max(0f, High * aspect / 2f - Wide - 2f * Margin - wide / 2f), lowest = -High / 2f + SubtitleLines * subtitleFont * 1.2f + 56f + Gap + high / 2f;
        return new Vector2(Math.Clamp(thing.x, -side, side), Math.Clamp(thing.y - BelowThing, lowest, -BelowDot));
    }

    // The hour of the scene, from 0 at noon.
```

## Assets/Scripts/Hud.cs

OLD
```
Raised = 5f, PromptAt = -72f, LessonLasts
```
NEW
```
Raised = 5f, PromptGlides = 14f, LessonLasts
```

OLD
```
    float high, untilLesson = 12f;
```
NEW
```
    float high, untilLesson = 12f;
    Vector2 promptAt;
    bool hasPrompt;
```

OLD
```
new KeyLine("Prompt", page.transform, new Vector2(0f, PromptAt), 20);
```
NEW
```
new KeyLine("Prompt", page.transform, Vector2.zero, 20);
```

OLD
```
        prompt.Show(me.Line != "" ? me.Line : me.Told, me.About);
```
NEW
```
        ShowPrompt(me);
```

OLD
```
    void ShowHands()
```
NEW
```
    // Near the thing itself. It glides along, so that it can be read while somebody moves.
    void ShowPrompt(Player me)
    {
        string line = me.Line != "" ? me.Line : me.Told;
        prompt.Show(line, me.About);
        float aspect = Screen.width / (float)Screen.height;
        Vector2 thing = Vector2.zero;
        if (me.Line != "" && me.Spot != null)
        {
            Vector3 seen = stage.View.WorldToViewportPoint(me.Spot.Value);
            if (seen.z > 0f) thing = new Vector2((seen.x - 0.5f) * aspect, seen.y - 0.5f) * HudRules.High;
        }
        Vector2 goes = HudRules.PromptAt(thing, prompt.Wide, prompt.High, aspect, Settings.SubtitleFont);
        promptAt = hasPrompt ? Vector2.Lerp(promptAt, goes, 1f - Mathf.Exp(-PromptGlides * Time.unscaledDeltaTime)) : goes;
        hasPrompt = line != "";
        prompt.Place = promptAt;
    }

    void ShowHands()
```

## Assets/Scripts/Chain.cs

OLD
```
            if (Mathf.Abs(there.y - here.y) > Storey) (mine, theirs) = (way, -way);
```
NEW
```
            if (Mathf.Abs(there.y - here.y) > Storey)
            {
                (mine, theirs) = (way, -way);
                // Somebody who stands below the stairs may not hold the other one on them for ever.
                loose += GivesWay * delta;
            }
```

## Assets/Editor/CastleSetup.cs

OLD
```
        var moving = new GameObject("Castle").AddComponent<Moving>();
```
NEW
```
        LibrarySetup.Add(rooms[3]);
        var moving = new GameObject("Castle").AddComponent<Moving>();
```
