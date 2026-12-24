# In this order, from the project root
Every step only when the one before is right. The long ones in the background.

1. Put `build` after the other parts in the usual merge: `node Drafts/Round11/merge.js <the same parts> tests build`
   (tests brings NightTour and NightHands, needed for step 6).
2. `cp Drafts/Round11/build/AgentScripts/*.cs AgentScripts/ && cp Drafts/Round11/tests/AgentScripts/* AgentScripts/`
3. `bash AgentScripts/go.sh`: no errors.
4. `bash AgentScripts/night.sh scene; tail -5 Temp/night.log`: must end with NIGHT DONE. When rooms or models changed: `night.sh models` or `night.sh rooms`. Then play one night: `bash AgentScripts/night-loop.sh`.
5. Look before building, takes seconds; it says nothing when all is right:
   `unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Problem --timeout 300 </dev/null`
6. Test build of the same two scenes, then a host and a guest play two nights:
   `bash AgentScripts/exe.sh build release && bash AgentScripts/night-exe.sh`: must end with NIGHT EXE OK. Look at the pictures Temp/Shots/nightexe_*.
7. Close All In if it is open. Then the real one; must say `0.6.0 Succeeded`:
   `unity command --project-path . script run --file AgentScripts/ForFriends.cs --entry ForFriends.Make --timeout 1800 </dev/null`
8. `bash AgentScripts/exe.sh players`: PLAYERS OK. It only proves that the menu comes up, so start it once by hand, choose NEW NIGHT and put on goggles.
9. `(cd Build && rm -f "All In.zip" && /c/Windows/System32/tar.exe -a -c -f "All In.zip" --exclude "*DontShip*" "All In" && ls -la "All In.zip")`
10. README: put Drafts/Round11/build/README-part.md in the place of everything above `## Open it in Unity`. Write in CHANGES.md.
11. Only when Pieter says so, after commit and push. The active gh account (pieterneyt-sys) does not see the repository, PieterNeyt does:
    `gh auth switch -u PieterNeyt && gh release create v0.6.0 "Build/All In.zip" --target night-demo --title "All In 0.6.0" --notes "The new nights, for one to four players."; gh auth switch -u pieterneyt-sys`
    GitHub makes All.In.zip of the name, which is what the link in the README wants.
