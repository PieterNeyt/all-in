using System;
using UnityEngine;

// A friend that is played by the computer. Only on the machine that decides; switched off on any other, where NpcBody is enough.
// The choices are in NpcMind, and NpcCast lets all friends think together.
[RequireComponent(typeof(CharacterController))]
public class Npc : MonoBehaviour, INpc
{
    const float Gravity = 9.81f;

    public Speaker Person;
    public NpcBody View;
    public int Seed;

    NpcCast cast;
    NpcMind mind;
    CharacterController body;
    float fall;

    public Speaker Who => Person;
    public Transform Body => transform;
    public NpcMind Mind => mind;

    public void Join(NpcCast cast, NpcWorld world)
    {
        (this.cast, body) = (cast, GetComponent<CharacterController>());
        var me = new NpcPerson { Who = Person };
        mind = new NpcMind(world, me, Person == Speaker.Bro ? NpcNature.Bro : Person == Speaker.Tourist ? NpcNature.Tourist : throw new ArgumentException($"{Person} is played by a person."), Seed);
        Tell();
        world.People.Add(me);
        world.Friends.Add(mind);
    }

    // They walk through each other rather than being held up; stepping aside keeps it from showing.
    // Again every time, because Unity forgets it as soon as one of the two was off.
    public void PassThrough(Collider other)
    {
        if (body.enabled && other.enabled && other != body) Physics.IgnoreCollision(body, other);
    }

    // Where the body really is.
    public void Tell()
    {
        NpcPerson me = mind.Me;
        (me.Place, me.Turn, me.Eye, me.View) = (transform.position, transform.eulerAngles.y, NpcCast.EyesOf(View.Gait), transform.forward);
    }

    public void Follow(Transform whom) => mind.Follow(whom == null ? null : cast.Of(whom));

    public void GoInto(Vector3 place) => mind.GoInto(place);

    public void Perform(Transform spot, NpcAct act, float seconds) => mind.Perform(spot.position, spot.eulerAngles.y, act, seconds);

    // The floor below the middle of the seat; the turn is the way the chair faces.
    public void SitOn(Vector3 place, float turn, float high) => mind.SitOn(place, turn, high);

    public void Put(Vector3 place, float turn)
    {
        PutThere(place);
        transform.rotation = Quaternion.Euler(0f, turn, 0f);
        Tell();
        mind.Forget();
    }

    void PutThere(Vector3 place)
    {
        body.enabled = false;
        transform.position = place;
        body.enabled = true;
        fall = 0f;
    }

    // What the mind wants, against the real walls.
    public void Move(float delta)
    {
        if (mind.PutAt is Vector3 there)
        {
            PutThere(there);
            mind.PutAt = null;
        }
        else if (mind.Glides)
        {
            body.enabled = false;
            transform.position += mind.Velocity * delta;
        }
        else
        {
            body.enabled = true;
            bool isGrounded = body.isGrounded;
            fall = isGrounded ? 0f : fall + Gravity * delta;
            body.Move(mind.Velocity * delta + Vector3.down * (isGrounded ? 0.3f : fall * delta));
        }
        transform.rotation = Quaternion.Euler(0f, mind.Turn, 0f);
        (View.Gait.LookAt, View.Gait.HasLook, View.Act, View.Seat) = (mind.LookAt, mind.HasLook, mind.Act, mind.Seat);
        Tell();
    }
}
