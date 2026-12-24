using UnityEngine;

// What is in your own hand comes a moment after the view.
public class HandLag
{
    const float Soft = 0.05f, Furthest = 4f;

    float turn, up, turnSpeed, upSpeed;

    public Quaternion Follow(Player who, float delta)
    {
        float toTurn = who.transform.eulerAngles.y, toUp = who.State.Up, furthest = Settings.CalmCamera.IsOn ? 0f : Furthest;
        turn = Mathf.SmoothDampAngle(turn, toTurn, ref turnSpeed, Soft, 2000f, delta);
        up = Mathf.SmoothDamp(up, toUp, ref upSpeed, Soft, 2000f, delta);
        turn = toTurn - Mathf.Clamp(Mathf.DeltaAngle(turn, toTurn), -furthest, furthest);
        up = toUp - Mathf.Clamp(toUp - up, -furthest, furthest);
        return Quaternion.Euler(-up, turn, 0f);
    }
}
