# Review: where the parts meet
Read on top of Base: castle, net, night, loot, rooms-a, rooms-b, demon, gerald and the real hunter (not the StandIn). Read and compiled only, nothing was played. Not reviewed: light, rooms-bath, rooms-dining, shared.

The blocks are ordered by severity, 1 first. "Sure" = follows from the code; "suspicion" = needs a look while playing.

## 1. Critical, sure: the bags crash as soon as the chosen slot is empty while another one is filled
`Assets/Scripts/Night/Bags.cs` line 394 (Carry). `BagRules.Held` (BagRules.cs 49) gives null when nothing lies in the arms or in the chosen slot.
- How: take a thing, turn the wheel to an empty slot. Or lay down what you hold while something is in another slot. The same for the bag of another player.
- What: NullReferenceException in Bags.LateUpdate, every frame, on every computer. Everything after that thing in the list is no longer shown or moved.

OLD
```
        bool isHeld = rules.Held(now.Body).Id == now.Id && IsSeen(now.Body);
```
NEW
```
        bool isHeld = rules.Held(now.Body)?.Id == now.Id && IsSeen(now.Body);
```

## 2. Critical, sure: the last one who is caught never comes to the bedroom; alone or as host he can never walk again
`Assets/Scripts/Night/NightTied.cs` line 34, with NightRules.cs 64-72 and Hunter.cs 168-180.
- How: `Night.Tie` is called in Hunter.Update (order 43). In the next frame Night.Update (-40) sees `loose == 0` and GoHome clears Tied, before NightTied (-25) has seen it. Nobody is brought to the bed, and guests never get the tied state.
- Host or alone: in the frame of the catch Hunter.cs 179 leaves `Seated` alone because he is tied then. Nobody clears it later, and Player.Move does nothing while Seated > 0. He sits in the ring room for ever.
- Guest: he can walk, but stands in the ring room at Home, with fresh loot, no clock and no demon.
- The fix looks at where he is and not at the moment, because on a guest the state of the hunter can come after that of the night. Side effect: the developer buttons "Night/Go to" do nothing at Home.

OLD
```
        if (isTied[Crew.Now.Me]) Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
```
NEW
```
        if (isTied[Crew.Now.Me]) Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
        // The last one who is caught ends the night before anybody sees him tied.
        else if (Night.Now.State.Phase == NightPhase.Home && House.Now.Here != Night.Now.Bedroom)
        {
            Crew.Now.Mine.Seated = 0f;
            Bring(Beside[Crew.Now.Me], 0f);
        }
```

## 3. Medium: before the first night the demon stands in the middle of the bedroom
`Assets/Scripts/Night/Hunter.cs` line 45. Sure: NightSetup puts him at 0,0,0, where the bedroom stands, and Hunter.LateUpdate (186) returns during Locked and Stare without switching him off. Suspicion: how much of him is seen; only the room number in the shader hides him.

OLD
```
        castle = new HunterCastle(House.Now);
```
NEW
```
        castle = new HunterCastle(House.Now);
        Look.gameObject.SetActive(false);
```

## 4. Low to medium, sure: the pause page gives control back while the hunter has you (with two or more)
`Assets/Scripts/Pause.cs` lines 20-24 and 47. Open the page while walking, get caught, close it: you can walk and touch during the scare and the drag. It ends by itself.

`Assets/Scripts/Night/Hunter.cs`

OLD
```
    bool HoldsMe =>
```
NEW
```
    public bool HoldsMe =>
```

`Assets/Scripts/Pause.cs`

OLD
```
    static bool IsHeldByStory => NetStage.Now != null && NetStage.Now.Story != null && NetStage.Now.Story.State.IsHeld;
```
NEW
```
    static bool IsHeldByStory => NetStage.Now != null && NetStage.Now.Story != null && NetStage.Now.Story.State.IsHeld || Hunter.Now != null && Hunter.Now.HoldsMe;
```

## 5. Low, sure: an error when the scene is left
`Assets/Scripts/Night/NightStare.cs` line 32. When Night is destroyed first, `Night.Now` is null. NightScares.cs 27 does check.

OLD
```
    void OnDestroy() => Night.Now.Turned -= Turn;
```
NEW
```
    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Turned -= Turn;
    }
```

## 6. Low, sure in the code, only on a slow computer: the first line is lost with an error
`Assets/Scripts/Night/NightWords.cs` line 78. A guest who has not heard the body of the first player after 1.5 s has no `Voice.Of` for him. Wait for it.

OLD
```
Crew.Now.Playing.Count > 0 && (untilFirst
```
NEW
```
Crew.Now.Playing.Count > 0 && Voice.Of((Speaker)Crew.Now.Playing[0]) != null && (untilFirst
```

## Without a fix
- Low, sure: when the host vanishes, `Session.Decides` becomes true on the guest until the menu is there, and Hunter.Decide throws because it has no `rules`. Only errors in the log.
- Low, sure: what lies unpaid in the basket is not in the bags when NightSave.Keep runs. Quit the game right after that, and it is gone. Buying and selling at Home is only kept at the next save; money and things then go back together.
- Suspicion: `HunterSight.Solids` is made once per room with the loot that lies there at that moment, so loot that was taken can still block his sight.
- Suspicion: GreatDoor.Leave wants `House.Here == Hall` while you stand 1.3 m outside. RoomAt keeps the last room, so it is probably right.

## Followed through the code and found right
Two people taking, buying or selling at once; leaving or being caught with a full bag; joining late and coming back while tied; the second night (loot, doors, clock, lamps, batteries); the night without NetStage; places over the network are places in a room.
