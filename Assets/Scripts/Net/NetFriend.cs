using System.Collections.Generic;
using UnityEngine;

// On a friend of the computer. Its brain runs only on the computer that decides; for the guest it glides after what was sent.
[DefaultExecutionOrder(-20)]
public class NetFriend : MonoBehaviour
{
    const float Late = 0.12f, Jump = 2f;

    public Behaviour Brain;
    public Gait Gait;

    readonly List<FriendMoved> heard = new List<FriendMoved>();
    float apart;
    NpcBody body;

    CharacterController own;

    void Awake() => (body, own) = (GetComponent<NpcBody>(), GetComponent<CharacterController>());

    // As NpcCast does where it thinks. Every time again, because Unity forgets it as soon as one of the two was off.
    void PassThrough()
    {
        foreach (Player player in NetStage.Now.Bodies)
            if (own.enabled && player.TryGetComponent(out CharacterController person) && person.enabled) Physics.IgnoreCollision(own, person);
    }

    public FriendMoved State => new FriendMoved { Place = transform.position, Turn = transform.eulerAngles.y, LookAt = Gait.LookAt, HasLook = Gait.HasLook, Crouch = Gait.Crouch, InAir = Gait.InAir, Arms = Gait.Arms, Act = body.Act, Seat = body.Seat };

    public void Receive(FriendMoved moved)
    {
        if (heard.Count > 0 && moved.At <= heard[heard.Count - 1].At) return;
        float difference = Time.time - moved.At;
        apart = heard.Count == 0 ? difference : Mathf.Lerp(apart, difference, 0.05f);
        heard.Add(moved);
    }

    void Update()
    {
        if (heard.Count == 0) return;
        PassThrough();
        float at = Time.time - apart - Late;
        while (heard.Count > 1 && heard[1].At <= at) heard.RemoveAt(0);
        FriendMoved a = heard[0], b = heard.Count > 1 ? heard[1] : a;
        float t = b.At > a.At && (b.Place - a.Place).magnitude < Jump ? Mathf.InverseLerp(a.At, b.At, at) : 0f;
        transform.SetPositionAndRotation(Vector3.Lerp(a.Place, b.Place, t), Quaternion.Euler(0f, Mathf.LerpAngle(a.Turn, b.Turn, t), 0f));
        (Gait.LookAt, Gait.HasLook, Gait.Arms) = (Vector3.Lerp(a.LookAt, b.LookAt, t), a.HasLook, a.Arms);
        (body.Act, body.Seat) = (a.Act, a.Seat);
        (Gait.Crouch, Gait.InAir) = (Mathf.Lerp(a.Crouch, b.Crouch, t), a.InAir);
    }
}
