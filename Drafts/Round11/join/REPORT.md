# Why friends could not join (24-12-2026)
Line numbers: `Session.cs`, `Lobby.cs` and others of `Drafts/Round11/Merged/Assets/Scripts`, unless v0.5.0 is named. 0.5.0 joins in the same way. Nothing was played with two computers; no log or picture of a friend was available. What really happened today is therefore **not known**. One question decides: **what red words did the friend read, and which address did they type?**

## Likely causes, in order
1. **The host only shows its Tailscale address, also to a friend on the same Wi-Fi.** Session.cs 345-352: with Tailscale on, that address is the only one; the Wi-Fi address is never shown.
   - Measured on this computer with the same code: 0.5.0 shows `100.118.40.81`. The Wi-Fi address is `192.168.1.173`.
   - A friend without a working Tailscale then waits 10 s and reads "Nobody opens at 100.118.40.81." Nothing says that there is another address.
   - Sure: the fault. Suspicion: that the friends met it. **Fix 1.**
2. **Tailscale is off at the friend's.** `tailscale status` here, 13:00: the friend's computer is offline, last seen 24-12 at 00:00. The release is from 09:55. So over Tailscale that computer cannot have played 0.5.0 today, neither as host nor as guest.
   - The sharing itself looks right in both directions. It has to be: by default a shared computer can only be called and cannot call back (tailscale.com/kb/1084/sharing).
   - Whoever is not in the list here (a third or fourth friend) needs a share of their own.
3. **The download was closed.** CHANGES.md: the repository was made public at 12:49 today. The README of 0.5.0 says it was private and that you had to log in. Without access GitHub gives a 404. It works now without logging in (tested: 200, 434 MB). GitHub counted 3 downloads. GitHub's event list also names an earlier moment of going public (23-12, 23:57), so how long it was closed is not sure.
4. **Windows Firewall at the host.** The game listens on UDP 7777 on all adapters (Session.cs 208). Windows then asks once per place of the exe, and the question can be behind the full-screen game.
   - Dismissed: Windows makes a rule that blocks, and does not ask again (from several websites, not tested). The host sees nothing; the guest reads "Nobody opens".
   - Unzipped in another folder means a new question, so also with 0.6.0. A guest needs no permission.
   - On this computer the project's own `Build/All In/All In.exe` is allowed, on Private and Public. The same game unzipped elsewhere is not in the list here. If a friend was host: suspicion. **Fix 2** tells the host.
5. **Both chose OPEN, or the friend knocked before it was open.** Suspicion. The old words did not help. **Fix 1.**

The two logs of the game on this computer today (Player-prev.log 12:51, Player.log 12:58) hold neither "Failed to connect to server" nor "Server failed to bind". In those two runs this computer did not knock in vain and could open its port. Who played them, and whether anybody hosted, is not in the log.

## The path, step by step
| What | How it is | |
|---|---|---|
| Listening | 0.0.0.0, UDP 7777, so Wi-Fi and Tailscale at once | good |
| Address without Tailscale | the one of the route to 8.8.8.8. With a VPN that is probably the VPN's | fixed: only an adapter with a router. Tested on Unity's own Mono here: 192.168.1.173, and not the two virtual ones or Tailscale |
| No network | showed 127.0.0.1, which nobody can use (Session.cs 363-366) | fixed: "No network" |
| Finding a game on the network | does not exist, typing is the only way | not added, too big for now |
| Wrong address | `192.168.1` is taken for 192.168.0.1 (tested) and waits 10 s for nothing | fixed |
| Time-out | 10 tries of 1 s (Net.prefab 97-98), then at most 10 s for the answer (line 58). NEVER MIND stops it | fixed: the wait is told, and afterwards what to do |
| Other version | card with the version (Session.cs 163). 0.5.0 and 0.6.0 refuse each other in words, as long as the text `Different` stays the same | fixed: your own version is shown |
| Very different build | Netcode hangs up without a word (ConnectionRequestMessage.cs 142-151); it read "Nobody opens" | fixed |
| Full | fifth one reads "There are already four of you in there." | good |
| Code | no Unity Cloud, so no button for it (Lobby.cs 97). There was a sentence about Unity Cloud that helps no player | fixed: gone |
| Port taken | was told already | clearer |
| Microphone missing, refused or taken | never stops joining. Told in the lobby and tried again every 3 s (Talk.cs 92-118, 148-152) | good |
| Lobby to night | guest chooses READY, host START. Host loses the line meanwhile: is in Merged already (review-net) | good |

## Left as it is
- Knocking exactly while the host changes scene can still give "Nobody opens". Knock again (review-net 7).
- After START the host waits at the open gate until everybody has loaded, without words (Passage.cs, Leave). With a slow laptop that looks like hanging. It ends when that friend is there or drops out.
- A computer that stands still for 15 s is dropped (Net.prefab 99). Whether loading the night takes that long on a slow laptop: measure.
- Wi-Fi of a hotel or a guest network often keeps computers apart. Then only Tailscale works.

## By hand, not in Assets
- `README.md` and `Drafts/Round11/build/README-part.md`, step 1: take out "This repository is private, so log in to GitHub with an account that has access."
- `HELP.txt` can go beside the exe in the zip and in the release.

## Not proven
Compiles with all parts (0 errors). Not seen: the new words on the sheet in the game (sizes are reckoned), and joining from a second computer. Best test: another computer on the Wi-Fi with Tailscale off, then the same over Tailscale.
