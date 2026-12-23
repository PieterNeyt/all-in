using System;
using UnityEngine;

// Somebody on a seat: a body that sits still, with a head that turns to where the player looks. The body that walks is not drawn meanwhile.
[DefaultExecutionOrder(40)]
public class Sitting : MonoBehaviour
{
    const float MostAside = 105f, MostUp = 50f, NeckAside = 65f;

    public Player Player;
    public Camera View;
    public OwnBody Walking;
    // Where the eyes are; its z is straight ahead.
    public Transform Eye;
    public GameObject Model;
    public Transform Head;

    [NonSerialized] public bool IsOn;

    Renderer[] own, head;
    Quaternion headRest;
    float aside, up;

    void Awake()
    {
        own = Walking.GetComponentsInChildren<Renderer>(true);
        head = Head.GetComponentsInChildren<Renderer>(true);
        headRest = Quaternion.Inverse(Eye.rotation) * Head.rotation;
        Model.SetActive(false);
    }

    public void Sit(bool isOn)
    {
        (IsOn, aside, up) = (isOn, 0f, 0f);
        Model.SetActive(isOn);
        foreach (Renderer part in own) part.forceRenderingOff = isOn;
    }

    // In degrees, as in Player.Look.
    public void Look(Vector2 turn)
    {
        aside = Mathf.Clamp(aside + turn.x, -MostAside, MostAside);
        up = Mathf.Clamp(up + turn.y, -MostUp, MostUp);
    }

    // After everything that moves the seat or the player.
    void LateUpdate()
    {
        if (!IsOn) return;
        float ahead = Eye.eulerAngles.y;
        if (Player != NetStage.Now.Me) (aside, up) = (Mathf.Clamp(Mathf.DeltaAngle(ahead, Player.transform.eulerAngles.y), -MostAside, MostAside), Player.State.Up);
        Player.Place(Eye.position - Vector3.up * Player.EyeHeight, ahead + aside, up);
        Head.rotation = Eye.rotation * Quaternion.Euler(-up * 0.8f, Mathf.Clamp(aside, -NeckAside, NeckAside), 0f) * headRest;
        // From inside there is no head.
        bool isInside = View.transform.parent == Player.Eye;
        foreach (Renderer part in head) part.forceRenderingOff = isInside;
    }
}
