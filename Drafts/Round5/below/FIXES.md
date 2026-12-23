# The night, Cellar and Below: found by reading, nothing was run

## 1. Goodnight waits forever for whoever stands in the doorway of the friends
`Door.Shut` does nothing while somebody stands in the door. A player who looks in from the corridor stands in its box, but not in FriendsRoom, so nobody brings him away: the door never shuts, and Sleep never comes until he walks on. After 12 seconds he is now put at the place of the bro, like whoever is in the room.

### Assets/Scripts/Dinner.cs
OLD
```
        while (!FriendsDoor.IsShut)
        {
            FriendsDoor.Shut();
            yield return null;
        }
```
NEW
```
        for (float t = 0f; !FriendsDoor.IsShut; t += Time.deltaTime)
        {
            FriendsDoor.Shut();
            // Whoever stays in the doorway does not hold up the night.
            if (t > 12f)
            {
                t = 0f;
                Bring(Players.FindAll(p => (p.transform.position - FriendsDoor.transform.position).magnitude < 1.6f), BroAtDoor.position, BroAtDoor.eulerAngles.y);
                yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
                State.Fetched = 0;
            }
            yield return null;
        }
```
