# Multiplayer and voice: research (23 December 2026)

Desk research. Nothing was installed or run. **[fact]** = read in the source linked, **[inference]** = reasoned from facts, **[unknown]** = has to be tested or asked.

## Recommendation
One player hosts. Netcode for GameObjects (NGO) + Multiplayer Services sessions over Relay (join code) + Vivox for voice. Computer players are objects owned by the host that call the existing `Player.Look` and `Player.Move`. Vivox can do both voice ideas. Repeating a friend's voice only after an opt-in by the friend who is recorded.
First step: two capsules in an empty scene that join by code, then voice on a second real computer, only then the hall.

## 1. Packages
[fact] What the installed editor 6000.7.1f1 itself recommends (`Editor/Data/Resources/PackageManager/Editor/manifest.json`), and the newest on packages.unity.com today:

| Package | Editor recommends | Newest | Note |
|---|---|---|---|
| com.unity.netcode.gameobjects | 3.2.1 | 3.3.1 | 3.x needs 6000.7.0b8 or later |
| com.unity.services.multiplayer | 2.5.1 | 2.6.0 | brings authentication, core and transport |
| com.unity.services.vivox | 16.13.0 | 16.14.0 (yesterday) | |
| com.unity.multiplayer.playmode | 3.0.0 | in the editor | testing only |
| com.unity.multiplayer.tools | 2.2.12 | 2.2.13 | optional: simulates a bad connection |

- Take the "Editor recommends" column. Do not add `services.relay` or `services.lobby`: [deprecated](https://docs.unity.com/en-us/mps-sdk/mps-billing).
- [fact] NGO 3.x also installs `com.unity.netcode` and Entities. [fact, local skill] Turn off the automatic bootstrap of that package, otherwise it can take port 7979 and a join fails.
- [inference] Multiplayer Services asks for transport 2.7.4 and NGO for 6.7.0; the package manager takes the highest. [unknown] That it compiles together in this project.
- [fact] NGO has no prediction with rollback. Fine for trusted co-op: everybody moves their own body.
- [fact] The project is not linked to Unity Cloud (`cloudProjectId` is empty) and its CLAUDE.md says "no packages". So installing needs the user's go-ahead.

### Smallest working setup
1. Scene with `NetworkManager` + `UnityTransport`, a player prefab with `NetworkObject` and `NetworkTransform` (Authority Mode: Owner) ([tutorial](https://docs.unity.com/en-us/mps-sdk/tutorials/build-your-first-session)).
2. `UnityServices.InitializeAsync()`, then `AuthenticationService.Instance.SignInAnonymouslyAsync()`. Players need no account.
3. Host: `CreateSessionAsync(new SessionOptions { MaxPlayers = 4 }.WithRelayNetwork())`, show `session.Code` ([docs](https://docs.unity.com/en-us/mps-sdk/create-session)).
4. Friend: `JoinSessionByCodeAsync(code)` ([docs](https://docs.unity.com/en-us/mps-sdk/join-session)).
5. The session starts NGO by itself: never call `StartHost` or `StartClient` as well (local skill).
- If the host leaves, the game ends for all: sessions have [no ready-made host migration for NGO](https://docs.unity.com/en-us/mps-sdk/session-host-migration) with one host. Accept for now.

### Several players on one computer
- [fact] Multiplayer Play Mode: the editor plus at most 3 extra editor windows = 4 players, on Windows, no build needed (docs inside the editor, package 3.0.0).
- **Window > Play Mode > Scenarios > +**, add 1 to 3 editor instances, choose the scenario in the Play dropdown, press Play. Main editor hosts, the others type the code. Turn on **Run In Background**.
- [fact, local skill] Every window signs in as a different anonymous player. The extra windows are for playing, not for editing.
- [inference] All windows share one microphone and speaker, so voice echoes there. Judge voice with two computers and headphones.

## 2. What only the user can do
[fact] From the docs ([start](https://docs.unity.com/en-us/services/getting-started), [link](https://docs.unity.com/en-us/cloud/projects/configure-project-for-unity-cloud), [Vivox](https://docs.unity.com/en-us/vivox-unity/vivox-unity-first-steps)). [unknown] Whether the buttons are named exactly like this today; I did not sign in.
1. cloud.unity.com, sign in, **Home > Projects > Create project**. Name, and the COPPA question (is it aimed at children under 13). That answer [cannot be changed later](https://docs.unity.com/en-us/cloud/projects/create-project). **Create**.
2. In the project: **Development > Products > Vivox Voice and Text Chat**, follow the steps until there are credentials.
3. In the editor, signed in to the Hub: **Edit > Project Settings > Services > Use an existing cloud project**, choose organisation and project, **Link Unity project to cloud project**.
4. Same window, **Vivox**: check that the credentials are filled in.
5. Now and then: account menu > **Manage organization > Service Usage**.
- [unknown] Whether Relay or Lobby still needs a switch in the dashboard. The current docs name none.

### Free limits ([prices](https://unity.com/products/gaming-services/pricing), read today)
| Service | Free | After that |
|---|---|---|
| Relay | first 50 players online on average over the month (2,160,000 minutes = 36,000 player hours) | $0.16 per extra average player |
| Relay data | 3 GiB per average player, at most 150 GiB a month | $0.09 per GiB in EU/US, $0.16 in Asia/Australia |
| Lobby, sign-in | free (Lobby: fair use) | |
| Vivox | up to 5,000 players at the same time (peak) | $2,000 per 5,000 |

- [inference] Testing with friends costs nothing: four people, 100 hours a month, is 400 of the 36,000 hours.
- [fact] Some services ask for a card first and say so on their page. Over a free limit without a card, [all services are blocked](https://docs.unity.com/en-us/services/pricing-and-billing) until there is one.

## 3. Voice
**Yes, Vivox gives the sound per participant.** [fact] A [Participant Tap](https://docs.unity.com/en-us/vivox-unity/developer-guide/audio-taps/use-audio-taps) puts one friend's voice, mono and without distance fading, on a normal Unity `AudioSource`; a script with [`OnAudioFilterRead`](https://docs.unity.com/en-us/vivox-unity/developer-guide/audio-taps/access-audio-data) gets the samples. Not for yourself (there is a Capture Source Tap for your own microphone) and not on WebGL.

Setup: positional channel named after the session, Vivox output on **No Device** (otherwise you hear every voice twice), one tap per friend on the head of the body, Spatial Blend 1, Doppler 0, Max Distance = `AudibleDistance`. Position at most 10 to 15 times per second.

**(a) Tongue lost.** [inference] One synchronised value `HasTongue` on the body. Every other machine puts an `AudioLowPassFilter` on that voice and lowers the cutoff with distance; Unity does the fading. The victim hears nothing of it, so show it to them. A low-pass sounds "behind a door"; real mumbling probably needs an own filter that smears the consonants. [unknown] Which settings are scary and still just understandable.

**(b) Voice from the empty corridor.** [inference] A script on the tap, above the low-pass, keeps the last seconds in a ring buffer in memory; pieces with speech become an `AudioClip` (`Create`, `SetData`) that plays from an `AudioSource` in the corridor.
- [fact] Beyond `AudibleDistance` the participant leaves the channel and a tap made by Vivox is destroyed. So keep the buffer outside the tap and connect again when they return.
- Each machine only has what it heard itself. Easiest and scariest: one player hears it, from their own memory. No voice over the network, nothing on disk, erased when the session ends.
- [unknown] Whether the samples in `OnAudioFilterRead` already contain Unity's distance volume. Test before building.

### Consent
- [fact] [Unity's terms](https://unity.com/legal/terms-of-service) 17.2(u) forbid collecting or processing data of players "without an End User's opt-in authorization". 8.5 asks for the necessary consents for voice and a visible privacy policy. I found no clause that forbids or allows replaying voice.
- [fact] [Vivox privacy page](https://docs.unity.com/en-us/vivox/privacy/privacy-overview): under GDPR you, the developer, are the controller; opt-in and opt-out have to be made in the game. Vivox itself does not keep the voice.
- [fact] GDPR has an exception for purely personal use, but [recital 18](https://gdpr-info.eu/recitals/no-18/) keeps it applying to whoever provides the means. [inference] So "it stays in memory" is not a safe reason to skip consent. Voice is only biometric data when used [to identify somebody](https://gdpr-info.eu/art-4-gdpr/); we do not do that.
- [secondary source] Belgium: a participant may record [their own conversation](https://www.recordinglaw.com/belgium/recording-laws/recording-a-conversation/); GDPR still counts. Other countries differ.
- **Do:** a separate switch before the first game, off by default: "The castle may remember things you say and repeat them to your friends during this game. Never saved." Synchronise that choice; whoever says no is never buffered. It can be turned off at any time, which erases the buffer.
- [unknown] Legal certainty. Ask a lawyer before a public release, also about minors. For release in the EU, [Unity also requires](https://docs.unity.com/en-us/authentication/dsa-notifications) showing its DSA notifications after sign-in.

**Alternative, not needed now:** [Dissonance](https://assetstore.unity.com/packages/tools/audio/dissonance-voice-chat-70078) (paid, €110 list price today) with a free [NGO add-on](https://assetstore.unity.com/packages/tools/integration/dissonance-for-netcode-for-gameobjects-206514). Voices play through an own prefab with `AudioSource` and can be [copied](https://placeholder-software.github.io/Dissonance/Tutorials/Audio-Cloning.html). Voice would then use Relay data [inference]. [unknown] Whether it works with NGO 3.

## 4. Computer players
- [fact] Only the host can spawn, and what it spawns with `Spawn()` [is its own](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.3/manual/components/core/networkobject-ownership.html). People get `SpawnAsPlayerObject(clientId)`, computer players plain `Spawn()`: same prefab.
- `Drafts/Hall/Player.cs` is ready for this: without `HasControl`, "whoever else drives it calls Look and Move". A `Brain` script, running only on the host, does that.
- **Trap:** on the host `IsOwner` is true for its own body and for all computer players. `HasControl` must come from `IsLocalPlayer`, otherwise one keyboard moves them all.
- On machines that do not own a body: `CharacterController` off, no `Move`; `NetworkTransform` moves it. `Move` also makes the crouching, head bob and footsteps, so those have to be derived there from the movement. Synchronise only look-up angle and crouching.
- Walking around furniture: NavMesh (`com.unity.ai.navigation` 2.0.17 to bake); the brain turns the next corner of the path into a `Move`.
- Version 1: the host fills up to 4 at the start. A player who leaves: [`DontDestroyWithOwner`](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.3/api/Unity.Netcode.NetworkObject.html) gives the body to the host, so a brain can take over with the same lost parts. [unknown] Taking over smoothly: test. Computer players have no voice.

## 5. Horror for one player
Rule: the host decides **what is true and who sees it**; each machine makes **the picture and the sound**.

| Synchronised (host decides) | Local (never sent) |
|---|---|
| lost body parts, health, who holds what | half-blurred view, mumble filter, ringing ears, blinking |
| doors, keys, puzzles, phase, clock when it matters | dust, flicker of a candle, head bob, footsteps |
| monster that can touch somebody: place and state | how it looks to you, its breathing in your ear |
| "player 2 now sees the figure at the clock" (one message) | the figure itself, if nobody else can interact with it |

- One player: `[Rpc(SendTo.SpecifiedInParams)]` with [`RpcTarget.Single(clientId, ...)`](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.3/manual/advanced-topics/message-system/rpc.html). For things that must survive a late join: a `NetworkVariable`.
- A real object that only some may see: [`NetworkHide` / `NetworkShow`](https://docs.unity3d.com/Packages/com.unity.netcode.gameobjects@3.3/manual/basics/object-visibility.html). Hiding destroys it on that machine. The host always has everything, so for the host hide only the picture.
- Tell the host when a player saw something, if the others have to react to it ("you all saw that, right?").
- `Drafts/Hall/Unease.cs` now runs on its own per machine: chairs, clock and figure would differ per player. Decide per item. Same for all: run on the host with the eyes of all players (it now asks for `Camera`s, which the host does not have for friends). Different on purpose: leave local, with only that player as viewer.
