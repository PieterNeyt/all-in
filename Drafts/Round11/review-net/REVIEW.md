# Review: the path of the network, from the exe to a second game
Read only: the merged code of 24-12, Netcode 3.2.1 and the multiplayer package. Nothing was played. FIXES.md fits on Merged of 11:50 (the fixes of review/ are in it already) and compiles with 0 errors.
"Sure" = follows from the code; "suspicion" = has to be seen or measured. Nothing of review/REVIEW.md is repeated.

## 1. High, sure: a guest is stuck in the menu when the host goes away while the castle loads
`Assets/Scripts/Menu.cs`, end of Play; `Assets/Scripts/Net/Session.cs` 143-151.
- How: START, the gate opens on both, and on the guest it is open (2.4 to 4.4 s). The host is still loading Night and crashes, is closed or loses the line.
- What: Session.Update only goes to the menu when another scene stands or Passage is under way. Neither is true: the guest stands in Menu and Passage.going is only filled in Follow, once the host stands in Night. Play has ended already, its Session.Go did nothing for a guest, and `isBusy` stays true. Open gate, no cursor, no buttons, no words. Only Alt+F4 helps.
- Fix 1: Play waits as long as somebody else decides. When the line is gone it goes back to the menu, which says that the castle is gone. The Night that was half loaded passes by behind the cover, as Passage does with every other scene.

## 2. High, sure: at this moment there is no Night to go to
- `ProjectSettings/EditorBuildSettings.asset` has no Night (11:54). `Assets/Scenes/Night.unity` is a copy of the hall: NightSetup.Build saves that first and stopped at 11:45 in LootSetup ("Library has 0 places for 9 pieces of loot", Temp/night.log). It still holds NetStage, Partner, Story and Chain, and no Crew, House or Night.
- An exe made now: every start in the menu throws "There is no scene Night in the build" (Passage.Load) and the menu is stuck, for the guest too. So first `night.sh` to NIGHT DONE, then build.
- It comes back: HallScene.Build (hall.sh, rooms-step.sh, whole.sh, rebuild.sh and others) puts the build list back to Menu, Start, Hall. Without NightSetup after it, Night is out of the build without a word. Fix 2 keeps it in.

## 3. High, sure: a code cannot be used
`cloudProjectId` is empty in ProjectSettings, so `Session.HasCloud` is false. There is no OPEN WITH A CODE, and a code that is typed gives "Codes do not work yet". Only the address works: the same network, or Tailscale on both. The lobby says so. Whoever owns the Unity account has to link the project; no code can fix it. The way with a code has therefore never run.

## 4. Medium, sure: every exe calls itself 0.5.0
`AgentScripts/ForFriends.cs` line 13 writes bundleVersion "0.5.0" at every build. The old 0.5.0 is still refused with words, because its card has two lines and the new one three. Two builds of the NEW game with a different line are not: they let each other in and then break. Raise it at every build that goes to friends. By hand, fixes.js only takes files in Assets:
`PlayerSettings.bundleVersion = "0.5.0";` becomes `PlayerSettings.bundleVersion = "0.6.0";`

## 5. Medium, sure, a choice: when the host walks out of the front door, the game of everybody ends
`GreatDoor.Leave` calls Session.Home. For a guest that is only himself; for the host it stops the network. The others are thrown out in the middle of the night and read "Your friend's castle is gone, or the way to it is." The plan only says that whoever walks out goes to the menu. Ask the team; nothing changed.

## 6. Low, sure: whoever comes in later hears what is long over
The counters of a new scene begin at 0 and the state of the host does not.
- Tools.cs 189 and 239-249: back after a hit with a broom earlier tonight, you stagger; horn and broom sound once for whoever stands near.
- GreatDoor.cs 78: is the front door open, then the great bang comes again.
- Shop.cs 220 and 263: the last words of Gerald and the coins of that load.
Once, at arrival, and nothing is changed by it. Left as it is.

## 7. Low, sure: knocking during a change of scene can fail with the wrong words
The host answers only when Passage is open (Session.cs 146). The knocker gives up after 10 s (ClientConnectionBufferTimeout) and reads "Nobody opens at ...". Knocking again works.

## 8. Low, sure: words of the old game that are still seen
- Settings, keys: "Tug the chain", "Guest book", "Your note", "Suitcase", "Other body, alone", "Point", "Focus" do nothing in the night.
- Who finished the old game sees "Host (position open)." in the lobby and the old reviews on the signpost (Endings.Last).
- README: "Alone, the computer plays your friend".
No button leads to an old scene: every start, CONTINUE and the lobby take NightSave.Scene.

## Suspicion
- UTP drops a computer that stands still for 15 s (DisconnectTimeoutMS). Night puts 8 rooms in place in one frame, and the host then makes the floors of all rooms (House.Start). Measure the longest frame on the slowest laptop: `Passage.Last.longest`.
- With codes only: leaving goes through the service and takes a moment. Whoever presses NEW NIGHT right after LEAVE starts together and is sent back to the menu once.

## Followed and found right
- Lobby: who has which body, swapping, ready, a friend who comes while the gate opens, a full castle, an old exe.
- Loading: the host waits until everybody has Night, goes first, and opens when everybody stands in it. A friend who leaves meanwhile does not hold it up.
- Awake before network: Crew takes its body from NetPlayer, which is there with its number before the scene. A Post asks every second until the host answers; what comes too early is dropped by Netcode without an error and asked again.
- Leaving and coming back: the same body waits (also after a crash, before the host noticed), things fall once, whoever comes during the night waits until the door is shut.
- The host leaves: the guest goes to the menu, the lobby says why and has the address ready. His own kept night is not touched, although he "decides" for a moment: his rules still stand at the locked room.
- Second game in the same exe: Now of every part, Voice, RoomLight, NetPlayer.Everybody, the roster, the guests, the prefab of the world and the approval are all fresh or still right. NightSave.IsGoingOn stays true on somebody who played CONTINUE alone and then visits a friend, but only the host reads it.
- Alone: NEW NIGHT and CONTINUE, also after a game together. Kept things and money come back before the loot of the new night is laid.
