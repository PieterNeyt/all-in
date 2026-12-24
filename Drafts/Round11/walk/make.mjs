// Writes FIXES.md. Every pair: file, old, new.
import fs from 'fs'
const G='Assets/Scripts/Gait.cs', all=[
[G,`        if (!isPlaced || (place - last).sqrMagnitude > 1f) Begin();
        time += delta;`,`        if (!isPlaced || (place - last).sqrMagnitude > 1f) Begin();
        time += delta;
        wasIn = body;`],
[G,`            share = Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(0.6f, 1.6f, quick)) + 0.15f * steep;`,
`            share = Mathf.Lerp(0.8f, 1.3f, Mathf.InverseLerp(0.6f, 1.6f, quick)) + 0.15f * steep;
            // Only who really runs, ahead, at an even pace, on the flat and with free arms, is ever on no foot.
            if (moves != null) share = Mathf.Lerp(Mathf.Lerp(0.74f, 0.9f, Mathf.InverseLerp(0.3f, 0.9f, quick) + steep), 1.2f, Mathf.InverseLerp(1.1f, 1.6f, quick) * Mathf.InverseLerp(12f, 5f, push.magnitude) * straight * (1f - steep) * (1f - Crouch) * (1f - Load));`],
[G,`            if (clock >= 1f && !feet[next].IsUp)`,`            if (clock >= 1f && !feet[next].IsUp && MayLift(next))`],
[G,`    // The further a foot is behind, the more only its toes stay on the ground.
`,`    // One foot stands until the other is down.
    bool MayLift(int i) => moves == null || !feet[1 - i].IsUp || share > 1f && isWalking;

    // The further a foot is behind, the more only its toes stay on the ground.
`],
[G,`        return 52f * Ease(Mathf.InverseLerp(0.16f, 0.66f, behind / leg));`,`        return 52f * Ease(moves != null ? Mathf.InverseLerp(Mathf.Lerp(0.16f, 0.06f, moving * (1f - steep)), Mathf.Lerp(0.66f, 0.5f, moving * (1f - steep)), behind / leg) : Mathf.InverseLerp(0.16f, 0.66f, behind / leg));`],
[G,`        Lift(i, swingTime);
        if (isWalking) (clock, next) = (0f, 1 - i);`,`        if (MayLift(i))
        {
            Lift(i, swingTime);
            if (isWalking) (clock, next) = (0f, 1 - i);
        }
        // Then the other one hurries down first.
        else feet[1 - i].Time = Mathf.Min(feet[1 - i].Time, 0.11f);`],
[G,`            // In step with the foot that carries, so that a turn or a start is not lost in the clip.
            aside = support * Walker.Apart(1) * 0.5f * (1f - moving) * onGround;
            middle = Vector3.Lerp(place + heading * new Vector3(aside + moves.Hips.x * leg * onGround, 0f, moves.Hips.z * leg * onGround - Crouch * 0.2f * leg), middle, Load);
            bounce += moves.Hips.y * runs * 0.5f * moving * leg * onGround * (1f - Crouch) * (1f - Load);`,
`            // In step with the foot that carries: that is where the weight is.
            aside = support * Walker.Apart(1) * Mathf.Lerp(0.5f, Mathf.Lerp(0.55f, 0.25f, runs) - 0.15f * Load, moving) * onGround;
            middle = place + heading * new Vector3(aside + moves.Hips.x * Mathf.Lerp(1f, 0.4f, moving) * leg * onGround, 0f, moves.Hips.z * leg * onGround - Crouch * 0.2f * leg);
            // The leg that carries is nearly straight in the middle of its step, also under something big.
            bounce += leg * (moves.Hips.y * runs * 0.5f * moving * onGround * (1f - Crouch) * (1f - Load) + Mathf.Lerp(0.012f, 0.022f, runs) * moving * (1f - Crouch) * (1f - steep) + 0.045f * Load);
            // Whoever spins, starts or stops gives in with his knees, so that the foot that stands can stay there.
            gives = Mathf.SmoothDamp(gives, Mathf.Max(Mathf.Clamp01(Mathf.Abs(turning) / 160f) * (1f - Mathf.Clamp01(going.magnitude / 1.5f)) * 1.8f, Mathf.Clamp01(push.magnitude / 9f)), ref givesSpeed, gives > 0.5f ? 0.1f : 0.05f, 100f, delta);
            bounce -= gives * 0.05f * leg * onGround * (1f - Crouch);
            rocks = Mathf.SmoothDamp(rocks, support * moving * onGround, ref rocksSpeed, 0.07f, 100f, delta);
            Walker.Rocks = rocks;`],
[G,`            // Before the feet turn, the shoulders go along with the head. Something big in both arms keeps the body as it was.
            turn = Quaternion.Slerp(Quaternion.Euler(moves.Pitch * Mathf.Lerp(1f, Calm, 0.5f) + hurries + air * 9f + Crouch * 10f + Load * 13f + breathing * 0.7f, (moves.Yaw * 0.7f + glances * head.x * 0.25f) * Calm + head.x * 0.16f * (1f - moving) * Calm, moves.Roll * Mathf.Lerp(1f, Calm, 0.5f) + support * 1.2f * onGround), turn, Load);`,
`            // Before the feet turn, the shoulders go along with the head. Something big in both arms is held up nearly straight.
            float twist = moves.Yaw * 0.7f;
            twist /= 1f + Mathf.Abs(twist) / Mathf.Lerp(60f, 20f, moving);
            turn = Quaternion.Euler(moves.Pitch * Mathf.Lerp(1f, Calm, 0.5f) + hurries + air * 9f + Crouch * 10f + Load * 3f + breathing * 0.7f, (twist + glances * head.x * 0.25f) * Calm + head.x * 0.16f * (1f - moving) * Calm, moves.Roll * Mathf.Lerp(1f, Calm, 0.5f) + support * Mathf.Lerp(1.2f, Mathf.Lerp(3.5f, 2f, runs), moving) * onGround);`],
[G,`    float hurries, hurriesSpeed, along, glances, glanceSide;`,`    float hurries, hurriesSpeed, along, glances, glanceSide, rocks, rocksSpeed, gives, givesSpeed;
    // The head follows the body a moment later.
    Quaternion neck = Quaternion.identity, wasIn = Quaternion.identity;`],
[G,`        Walker.Head.rotation = Quaternion.Slerp(Walker.Body.rotation, heading, 0.8f) *`,`        neck = Quaternion.Slerp(neck, body, 1f - Mathf.Exp(-9f * delta));
        Walker.Head.rotation = Quaternion.Slerp(HasMoves ? heading * neck : Walker.Body.rotation, heading, HasMoves ? 0.7f : 0.8f) *`],
['Assets/Scripts/Walker.cs',`    public float Apart(int i) =>`,`    // From -1 to 1: how far the weight is over the right foot, a moment later. Set by Gait, for what he holds.
    [System.NonSerialized] public float Rocks;

    public float Apart(int i) =>`],
['Assets/Scripts/Night/Embrace.cs',`feet, eye, who.Physique.Radius, heading, swing * rocks, isMine`,`feet, eye, who.Physique.Radius, heading, isMine ? swing * rocks : walker.Rocks, isMine`],
['Assets/Editor/Trailer/TrailerActor.cs',`        float rocks = Mathf.Sin(Gone * Mathf.PI / 0.8f) * Mathf.Clamp01(Speed.magnitude);
        Quaternion turn = Root.rotation * Quaternion.Euler(0f, 0f, rocks * 1.5f)`,`        float rocks = Walker.Rocks;
        Quaternion turn = Root.rotation * Quaternion.Euler(0f, 0f, rocks * 2.5f)`],
['Assets/Editor/Trailer/TrailerActor.cs',`new Vector3(rocks * 0.01f, Mathf.Abs(rocks) * 0.015f, 0f)`,`new Vector3(rocks * 0.03f, Mathf.Abs(rocks) * 0.015f, 0f)`],
[G,`Mathf.Cos((clock - share - 0.04f) * 2f * Mathf.PI)), 0.035f`,`Mathf.Cos((clock - share - 0.04f + (HasMoves ? 0.05f * share / swingTime : 0f)) * 2f * Mathf.PI)), 0.035f`],
[G,`    static Vector3 Ankle(Foot foot, Quaternion turn) => foot.Spot + turn * new Vector3(0f, Sole, -Ball) + Vector3.up * Mathf.Max(0f, -Mathf.Sin(foot.Roll * Mathf.Deg2Rad)) * (Ball + 0.06f);`,`    Vector3 Ankle(Foot foot, Quaternion turn)
    {
        float up = Mathf.Sin(foot.Roll * Mathf.Deg2Rad);
        // In the end it stands on the tip of the shoe.
        return foot.Spot + turn * new Vector3(0f, Sole, -Ball) + Vector3.up * (up < 0f ? -up * (Ball + 0.06f) : HasMoves ? up * Tip : 0f);
    }`],
[G,`Sole = 0.085f, Ball = 0.1f, Ahead = 0.07f;`,`Sole = 0.085f, Ball = 0.1f, Ahead = 0.07f, Tip = 0.045f;`],
[G,`                // Low down the hands are before the knees and not on the floor.`,`                // Not everybody in the clips swings his arms with his steps.
                hand.z += swing[i] * 0.6f * (1f - Fright);
                // Low down the hands are before the knees and not on the floor.`],
[G,`        Lift(worst, Mathf.Lerp(0.36f, 0.2f, Mathf.InverseLerp(60f, 300f, Mathf.Abs(turning))));`,`        Lift(worst, Mathf.Lerp(0.36f, HasMoves ? 0.15f : 0.2f, Mathf.InverseLerp(60f, 300f, Mathf.Abs(turning))));`],
[G,`            if (HasMoves) length *=`,`            if (moves != null) length *=`],
].filter(x=>!x[1].includes('time += delta;')).map(x=>[x[0],x[1],x[2].replace(', wasIn = Quaternion.identity','')])
let out='# walk: natural steps\n',was=''
for(const [f,o,n] of all){ if(f!==was) out+=`\n## ${was=f}\n`; out+='\nOLD\n```\n'+o+'\n```\nNEW\n```\n'+n+'\n```\n'}
fs.writeFileSync('FIXES.md',out)
