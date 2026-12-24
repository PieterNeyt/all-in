# Friends: recorded steps, arms, bodies and waiting for the four, seen by others. After clip.

## Assets/Scripts/Gait.cs

The clips lie over the feet that Gait plants itself, so shoes stay where they stand, on stairs too. The host and the view from inside keep what they had.

OLD
```
    public float Load;
```
NEW
```
    public float Load;
    // From 0 to 1: how hunted he looks.
    [System.NonSerialized] public float Fright;
    // Seen from inside his own head.
    [System.NonSerialized] public bool IsOwn;
```

OLD
```
        public bool IsUp => Through < 1f;
    }
```
NEW
```
        public bool IsUp => Through < 1f;
        // How far the toes are still up after the heel came down.
        public float Strike;
    }

    Moves.Pose moves;
    // In whole cycles of two steps.
    float wave, waveSpeed;
    bool HasMoves => moves != null && !IsOwn;
    // Both hands stay at what he carries, so the shoulders stay calmer.
    float Calm => IsHolding || CaseHigh > 0f ? 0.4f : 1f;
    // Quick is the speed against the length of the legs.
    static float Runs(float quick) => Mathf.InverseLerp(0.85f, 1.35f, quick);
```

OLD
```
            breathTime = Between(3.3f, 4.7f);
```
NEW
```
            if (Walker.Who != Speaker.Host) moves = new Moves.Pose(Walker.Who, Seed);
            breathTime = Between(3.3f, 4.7f);
```

OLD
```
            stepTime = Mathf.Min(length / pace, 0.62f);
```
NEW
```
            if (HasMoves) length *= Mathf.Lerp(moves.Step(Runs(quick), Fright), 1f, steep) * (1f - 0.18f * Load);
            stepTime = Mathf.Min(length / pace, 0.62f);
```

OLD
```
                clock = Mathf.Min(clock - 1f, 0.5f);
                next = 1 - next;
            }
        }
```
NEW
```
                clock = Mathf.Min(clock - 1f, 0.5f);
                next = 1 - next;
            }
            // The clip follows the feet: it starts when the left one is lifted, and catches up when a step comes early.
            float at = (next == 1 ? 0f : 0.5f) + Mathf.Min(clock, 1f) * 0.5f, late = Mathf.Repeat(at - wave + 0.5f, 1f) - 0.5f;
            if (moving <= delta * 5f) (wave, waveSpeed) = (at, 0.5f / stepTime);
            waveSpeed = Mathf.Lerp(waveSpeed, (1f + Mathf.Clamp(late * 5f, -0.7f, 0.7f)) / (2f * stepTime), 1f - Mathf.Exp(-12f * delta));
            wave += waveSpeed * delta;
        }
```

OLD
```
                foot.Roll = Mathf.Lerp(foot.FromRoll, HeelUp(foot.To, foot.ToTurn), Ease(t * 1.3f)) - toes;
            }
            else foot.Roll = HeelUp(foot.Spot, foot.Turn);
```
NEW
```
                foot.Roll = Mathf.Lerp(foot.FromRoll, HeelUp(foot.To, foot.ToTurn), Ease(t * 1.3f)) - toes;
                // The heel comes down first.
                foot.Strike = HasMoves ? 20f * moving * Mathf.Clamp01(Vector3.Dot(ahead, transform.forward)) * (1f - steep) * (1f - 0.6f * Crouch) * (1f - 0.5f * Runs(quick)) : 0f;
                if (HasMoves) foot.Roll += toes * (1f - steep) - foot.Strike * Ease((t - 0.45f) / 0.4f);
            }
            else
            {
                foot.Strike = Mathf.MoveTowards(foot.Strike, 0f, delta * 190f);
                foot.Roll = HeelUp(foot.Spot, foot.Turn) - foot.Strike;
            }
```

OLD
```
        Vector3 middle = place + heading * new Vector3(aside + Drift(0.23f, 4f) * 0.006f, 0f, Drift(0.27f, 5f) * 0.008f - Crouch * 0.2f * leg);
```
NEW
```
        Vector3 middle = place + heading * new Vector3(aside + Drift(0.23f, 4f) * 0.006f, 0f, Drift(0.27f, 5f) * 0.008f - Crouch * 0.2f * leg);
        if (HasMoves)
        {
            float runs = Runs(quick), onGround = 1f - air;
            along = Mathf.MoveTowards(along, isWalking ? 1f : 0f, delta * 3f);
            moves.Show(delta, wave, waveSpeed, Ease(along), runs, Crouch, Fright);
            // In step with the foot that carries, so that a turn or a start is not lost in the clip.
            aside = support * Walker.Apart(1) * 0.5f * (1f - moving) * onGround;
            middle = Vector3.Lerp(place + heading * new Vector3(aside + moves.Hips.x * leg * onGround, 0f, moves.Hips.z * leg * onGround - Crouch * 0.2f * leg), middle, Load);
            bounce += moves.Hips.y * runs * 0.5f * moving * leg * onGround * (1f - Crouch) * (1f - Load);
            float hurry = Mathf.Clamp(Vector3.Dot(push, forward) * 1.1f, -6f, 8f) + Mathf.Max(0f, quick - 1f) * 7f * moving * Mathf.Clamp(Vector3.Dot(going, forward) / Mathf.Max(pace, 0.1f), -0.5f, 1f);
            hurries = Mathf.SmoothDamp(hurries, hurry, ref hurriesSpeed, 0.14f, 1000f, delta);
            // Before the feet turn, the shoulders go along with the head. Something big in both arms keeps the body as it was.
            turn = Quaternion.Slerp(Quaternion.Euler(moves.Pitch * Mathf.Lerp(1f, Calm, 0.5f) + hurries + air * 9f + Crouch * 10f + Load * 13f + breathing * 0.7f, (moves.Yaw * 0.7f + glances * head.x * 0.25f) * Calm + head.x * 0.16f * (1f - moving) * Calm, moves.Roll * Mathf.Lerp(1f, Calm, 0.5f) + support * 1.2f * onGround), turn, Load);
        }
        body = turn;
```

OLD
```
    void Reach(float pace, float delta)
    {
```
NEW
```
    float hurries, hurriesSpeed, along, glances, glanceSide;
    Quaternion body = Quaternion.identity;

    void Reach(float pace, float delta)
    {
```

OLD
```
            Vector3 bend = -forward + outside * (0.25f + air);
```
NEW
```
            Vector3 bend = -forward + outside * (0.25f + air);
            if (HasMoves && air < 1f)
            {
                Quaternion torso = Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * body;
                Vector3 hand = moves.Hand(i) * arm, elbow = moves.Elbow(i) * arm;
                // Low down the hands are before the knees and not on the floor.
                hand += new Vector3(0f, 0.36f, 0.26f) * (Crouch * arm);
                // The body is wider than that of the actor.
                hand.x = Side(i) * (Mathf.Max(hand.x * Side(i), 0.02f * arm) + Mathf.Abs(shoulder.x) * 0.3f);
                place = Vector3.Lerp(limb.Upper.position + torso * hand, place, air);
                bend = Vector3.Lerp(torso * (elbow + new Vector3(Side(i) * 0.03f, 0f, -0.05f) * arm), bend, air);
            }
```

OLD
```
            if (isWalking && Mathf.Abs(across) > 95f) wanted = Vector2.zero;
        }
        else lookTurn = 0f;
```
NEW
```
            if (isWalking && Mathf.Abs(across) > 95f) wanted = Vector2.zero;
        }
        else lookTurn = 0f;
        // Now and then over the shoulder, with the shoulders of the clip.
        if (HasMoves && Fright > 0f && !IsSeated) glances = Fright * Mathf.InverseLerp(0.05f, 0.35f, Drift(0.45f, 30f + 7f * (int)Walker.Who));
        else glances = 0f;
        // To the side where the clip looks when it begins, and there for as long as it takes.
        if (glances <= 0f) glanceSide = 0f;
        else if (glanceSide == 0f) glanceSide = moves.Glance < 0f ? -1f : 1f;
        wanted.x = Mathf.Lerp(wanted.x, glanceSide * 110f, glances);
```

OLD
```
new Vector2(Mathf.Clamp(wanted.x * 0.88f, -HeadLimit, HeadLimit)
```
NEW
```
new Vector2(Mathf.Clamp(wanted.x * 0.88f, -HeadLimit - glances * 25f, HeadLimit + glances * 25f)
```

OLD
```
(Walker.Apart(i) * (1f + Crouch * 0.35f), 0f, Ahead)
```
NEW
```
(Walker.Apart(i) * (1f + Crouch * 0.35f + (HasMoves ? 0.25f * Load : 0f)), 0f, Ahead)
```

## Assets/Scripts/OwnBody.cs

OLD
```
        Gait.HasLook = !isIn;
```
NEW
```
        (Gait.HasLook, Gait.IsOwn) = (!isIn, isIn);
```

## Assets/Scripts/Night/Bags.cs

OLD
```
        gait.Load = Mathf.MoveTowards(gait.Load, isLaden || body != Me && who.Works ? 1f : 0f, delta * 2f);
```
NEW
```
        gait.Load = Mathf.MoveTowards(gait.Load, isLaden || body != Me && who.Works ? 1f : 0f, delta * 2f);
        // Hunted, with him in the same room, or late in the night.
        HunterState him = Hunter.Now.State;
        bool isHunted = him.Mood == HunterMood.Hunts && (him.Prey == body || him.At.Room == Crew.Now.At(body).Room);
        gait.Fright = Mathf.MoveTowards(gait.Fright, isHunted ? 1f : 0.6f * Mathf.InverseLerp(0.6f, 1f, Night.Now.Danger), delta);
```
