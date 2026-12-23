# exe: the check of the real exe

Copy (no existing file changes, nothing in a scene):

    cp Drafts/Round6/exe/Assets/Scripts/ExeTour.cs Assets/Scripts/
    cp Drafts/Round6/exe/AgentScripts/{exe.sh,TourBuild.cs} AgentScripts/
    bash AgentScripts/go.sh

Then, with the Editor open and not playing:

    bash AgentScripts/exe.sh build            # development build in Temp/TryAll
    bash AgentScripts/exe.sh solo Castle      # until the crash of 23/12
    bash AgentScripts/exe.sh solo             # until Dinner
    bash AgentScripts/exe.sh solo Home        # everything
    bash AgentScripts/exe.sh two Home         # host and guest on this computer
    bash AgentScripts/exe.sh build release    # like the players' build, plus ExeTour; then solo again
    bash AgentScripts/exe.sh players          # only starts Build/All In and stops it by its PID

Before the build goes to friends: `build release`, `solo Home`, `two Home`, then ForFriends, then `players`.

- **Run the release variant too.** `DevMenu` has code that exists only in a development build, so a development build alone is not proof.
- `TourBuild` sets the product name to "All In Tour" while it builds and puts it back. So the test has its own settings and chapters and does not touch the progress of the player. If the Editor dies during the build: check `productName` in ProjectSettings.
- `solo` and `two` check that scenes load and stand, not that the story gets there by itself. ExeTour ends the film early and calls `Session.Go` for each next scene. Hunt is not visited.
- ExeTour uses four private names by reflection: `Menu.Go`, `Menu.Use`, `Intro.isOver`, `RemoteBody.heard`. If one is renamed the tour stops and says which.
- `two` uses port 7777: no other game may be hosting. Windows may ask once about the firewall; the test works without permission.
- `players` cannot see the menu: a release build logs nothing about it. It checks that the engine started and that the window answers for ten seconds. It opens full screen when the player chose that.
- `Check/check.sh` compiles this outside the Editor.
