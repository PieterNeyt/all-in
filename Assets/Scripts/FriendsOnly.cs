using UnityEngine;

// A wall that only the friends of the computer walk through: nobody else gets into their room. Before NpcCast, which moves them.
[DefaultExecutionOrder(-11)]
public class FriendsOnly : MonoBehaviour
{
    public Collider Wall;

    // Every time again, because Unity forgets it as soon as their body was off.
    void Update()
    {
        foreach (INpc friend in StoryLinks.Friends)
            if (friend.Body.TryGetComponent(out CharacterController body) && body.enabled) Physics.IgnoreCollision(Wall, body);
    }
}
