# In this order, from the project folder
1. `node AgentScripts/fixes.js Drafts/Round8/chain/FIXES.md really`, copy `Drafts/Round8/chain/AgentScripts/ChainReach.cs` to `AgentScripts/`, `bash AgentScripts/go.sh`. No room, scene, voice or sound has to be made again.
2. `unity command --project-path . script run --timeout 580 --file AgentScripts/ChainReach.cs --entry ChainReach.Run` lists the distances in Castle and Dinner. Again after the rooms of rooms-a and rooms-b are in.
3. In Play Mode in the Hall: `unity command --project-path . script run --file AgentScripts/TryPull.cs --entry TryPull.Run`. Expected: walking about 1.7 m apart at most, nobody thrown back.
4. rooms-a makes its own ClockGame.cs: there `Beside` has to become 0.6f as well (block 4).
5. By hand: one walks on around a pillar and a table of the library while the other stands still; one before and one behind the pendulum; be late for dinner.
LATER.md is for night and cellar and waits.
