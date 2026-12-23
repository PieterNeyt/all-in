# What the main session has to do, in this order (from the project folder)

1. `node AgentScripts/fixes.js Drafts/Round7/stuck/FIXES.md really` and `bash AgentScripts/go.sh`. No scene, voice or sound has to be made again. The earlier blocks are in already.
2. The test with two (scenario NetTest, Drafts/Play/Net/net-test.md, parts Start, 1 and 2). When both are in the Hall and can walk, at the same moment, each in its own terminal:
   - `unity command --project-path . script run --file AgentScripts/TryTwo.cs --entry TryTwo.Run --args '[2, 1500]' --timeout 1600`
   - the same with `--instance <clone>`
   Look for HANGS and "walks against something". The game is played at double speed; use 1 when something looks wrong.
   The castle is ended by hand after five rooms, so it tests the way in which the host fetches you. It stops at the way back after dinner.
3. By hand, because the test does not do it:
   - hang the cleaver back while the friend stays in the kitchen
   - walk back through the tunnel door while it shuts
   - stand in the door of the friends for 10 seconds
   - pause during a jump, and while the friend pulls the chain
   - skip the film as the guest
   - host: in the castle walk to another room, MAIN MENU, then BRING A FRIEND, CONTINUE: both stand at the same door
   - end the game of the guest while the tunnel door shuts, and knock again
