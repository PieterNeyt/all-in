# Needs of rejoin
The order: copy Assets/, apply FIXES.md, then the blocks below (same format, so `node AgentScripts/fixes.js Drafts/Round7/rejoin/NEEDS.md really`). FIXES.md works without them.

No scene, prefab, room, voice or sound has to be made again. Only compile: `bash AgentScripts/go.sh`

To try, with two copies of the build on two computers:
1. Host opens, guest READY, START. In the castle: end the game of the guest in Task Manager and start it again within ten seconds. BRING A FRIEND, the address is there already, KNOCK. The guest has to stand in the same room, in the same body.
2. The same, but wait twenty seconds: the host reads that the friend is gone and the other body starts to follow. Press Tab, and let the guest knock: both are back in their own bodies.
3. The same in the hall, at dinner, in the cellar, below and at the gate.
4. End the game of the host: the guest is in the menu within about fifteen seconds, with the reason and KNOCK.
5. Alone: solve a room, walk on, MAIN MENU, CONTINUE. The same room, candles and hour, and the solved room is still solved. NEW NIGHT > THE CASTLE begins at the bed.

## Why the blocks
- Evening: without it the friends in the walls tell their first talks again after CONTINUE.
- ClockGame: without it the music of winning sounds once when a clock room that was solved before is seen again.
- EscapeScreen: at the breakfast ending the host waits for the guest, as at dinner. Without it the guest can read that the castle is gone.

## Assets/Scripts/Evening.cs
OLD
```
        for (int talk = 1; talk <= Talks; talk++)
        {
```
NEW
```
        for (int talk = Now.Talks + 1; talk <= Talks; talk++)
        {
```
OLD
```
            Say($"castle.vent{talk}", 0.7f);
```
NEW
```
            Say($"castle.vent{talk}", 0.7f);
            Now.Talks = talk;
```

## Assets/Scripts/ClockGame.cs
OLD
```
            if (IsDone) Mixer.Here.Sting("Music won");
```
NEW
```
            if (IsDone && !IsCatchingUp) Mixer.Here.Sting("Music won");
```

## Assets/Scripts/Ending/EscapeScreen.cs
OLD
```
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Session.Home();
```
NEW
```
        // The guest leaves first, otherwise it is thrown out by the network.
        for (float t = 0f; t < 3f && Session.Decides && NetPlayer.Everybody.Count > 1; t += Time.unscaledDeltaTime) yield return null;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Session.Home();
```
