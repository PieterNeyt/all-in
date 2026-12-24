# stayed: interface (stable, 24-12)
Stubs that compile lie in `Assets/Scripts`. Signatures stay; only what is inside changes. Nothing here decides rules, sees players or sends anything: you call it with the shared state on both machines and both see the same.

## Scene (editor, `StayedSetup`)
- `StayedBody StayedSetup.Guest(int which, Vector3 floor, float turn)` : which 0..14. Floor and turn are those of the chair ("Dining hall chair": origin below the middle of the seat, z to the table).
- `CopyBody StayedSetup.MakeCopy(Gait friend)` : turns a friend that `FriendSetup.AddGait` / `NpcSetup` made from a copy model into a Copy. Models: `StayedSetup.CopyModel(Role)` gives the prefab: own one for Bro and Tourist, the ordinary one for Nerd and Belly (only for 8 m and further).
- `UnfoldedBody StayedSetup.Unfolded(Role)` : Role.Bro or Role.Tourist, switched off.
- `Transform StayedSetup.FaceOf(Role)` : the face of a friend or player as a loose thing, switched off, for `StayedBody.Wear`.

## StayedBody
- `Show(StayedPose pose, float amount, Vector3 lookAt)` : exactly this, at once, no easing. Call it every frame or only on a change. The look is where the head points (world).
  - `Sit`   0 = head down as asleep, hands flat beside the plate. 1 = head up, turned exactly to lookAt.
  - `Stand` 0 = sitting, 1 = standing before the chair (chair has to be 0.5 m further back from about 0.4). The hips come first, the head last. 4 s looks best.
  - `Reach` 0 = as Sit 1, 1 = one hand lies at `HandAt` (world, table or a person), further than an arm should go. The nearest hand does it, the rest does not move.
  To let a head turn unseen: change lookAt only while `Sight` says that nobody sees them.
- `Vector3 HandAt` ; `float Breath` 0..1 (0 = holds its breath: all fifteen at once is a strong sign) ; `float Bare` 0..1 the napkin slides from the face onto the chest.
- `Wear(Transform face)` : somebody else's face over its own. null = its own again.
- Read: `FaceAt`, `MouthAt` (sound of breath), `Fingers` (tips of the reaching hand), `IsBreathingIn`.

## CopyBody (beside Gait, runs after it; walk it as any friend)
- `float Wrong` 0..1. 0 = nothing to see. From 0.15 it does not blink, 0.3 the smile stays, 0.45 it only breathes in, 0.6 the seam sits on the other side of the face, 0.75 and up the shadow is late (to 0.4 s). Each grows from there.
- `bool IsSeen` : set it. The seam changes sides and the full chest starts again only while false.

## UnfoldedBody
- `Open(Walker copy, float amount)` 0..1 over `OpenSeconds` (3.2 s). Amount 0 is exactly the copy as it stands: switch the renderers of the copy off and this on in the same frame.
- `Go(Vector3 place, Vector3 normal, float speed, Vector3 look)` every frame. Place is the point of the surface under its middle, normal of that surface (floor, table, wall: you move the place, it finds floor and table under each hand itself), speed in m/s along the way the place moves, look a point in the world. Speed 0: it stands, and after a while does what the friend always did.
- `bool IsFrozen` : looked at in light. Nothing at all moves, in the middle of a step.
- `Transform Key` : hang the key here (neck). `FaceAt`, `HandAt(i)` 0..1 are the hands (catch radius about 0.35 m).
- Size: 1.9 m long and 1.2 m high folded, 3 m long stretched. On the table keep the place within 0.4 m of the middle.
