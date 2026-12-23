# Testing with two players on one computer

Nothing here has been run yet. Run everything from the project folder, on the main editor unless `--instance` is there.
`<clone>` is the name or `vpId` from `list_instances`. If `unity command --help` does not list `--instance`, use
`--project-path <projectPath of the clone>` instead. Never change the project, recompile or start/stop Play Mode on a clone.

## Once

1. Copy the runtime files to `Assets/Scripts`, `NetSetup.cs` to `Assets/Editor`, then:
   ```bash
   unity command script recompile
   unity command script recompile_status
   unity command script eval --code "NetSetup.MakePrefabs(); return true;"
   ```
2. In the script that builds the hall, after `PlaySetup.AddPartner`: `NetSetup.AddStage(partner, doors, friends, story)`. Build the scene again.
3. The scenes `Menu`, `Start` and `Hall` are in the build list.
4. Both prefabs must have their own number that is not 0:
   ```bash
   unity command script eval --code "string s = \"\"; foreach (var n in new[] { \"Person\", \"World\" }) s += n + \" \" + new UnityEditor.SerializedObject(UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($\"Assets/Net/{n}.prefab\").GetComponent<Unity.Netcode.NetworkObject>()).FindProperty(\"GlobalObjectIdHash\").uintValue + \"  \"; return s;"
   unity command netcode.gameobjects audit
   ```
5. A window without focus must keep running, and a clone only reads the setting of the project:
   ```bash
   unity command settings.player set --settings '{"run-in-background":true}' --confirm true
   ```
6. The scenario:
   ```bash
   unity command editor.playmode create_scenario --name NetTest
   unity command editor.playmode set_active_scenario --path Assets/Settings/PlayMode/NetTest.asset
   unity command editor.playmode add_player --type clone --name Client1
   ```

## Start

Open the scene `Menu` first, and save.
```bash
unity command editor.playmode get_scenario_status      # active is NetTest, isDefaultScenario is false
unity command editor.playmode start_scenario
unity command editor.playmode list_instances           # until the clone is there; the first time takes a minute or more
unity command --instance <clone> editor status         # until playMode: playing and runInBackground: true
```

## 1. Host and knock

By hand: BRING A FRIEND, OPEN FOR THIS NETWORK; in the clone the address `127.0.0.1`, KNOCK. Or:
```bash
unity command script eval --code "Session.Open().Host(false); return Session.Now.Invitation;"
unity command --instance <clone> script eval --code "Session.Open().Join(\"127.0.0.1\"); return true;"
unity command netcode.gameobjects.session wait_ready
unity command netcode.gameobjects list_clients         # two
unity command netcode list_worlds                      # no server world of the other netcode package, so nothing on port 7979
```
Windows may ask whether the editor may use the network. For 127.0.0.1 the answer does not matter; for a second computer it has to be allowed.

## 2. Who is who

```bash
unity command --instance <clone> script eval --code "NetPlayer.Mine.ChooseRpc(Speaker.Nerd); return true;"
unity command script eval --code "return string.Join(\", \", NetPlayer.Everybody.ConvertAll(p => p.OwnerClientId + \" \" + p.Who + \" \" + p.IsReady));"
unity command --instance <clone> script eval --code "return string.Join(\", \", NetPlayer.Everybody.ConvertAll(p => p.OwnerClientId + \" \" + p.Who + \" \" + p.IsReady));"
```
Good: they swapped, and both say the same. Never twice the same character.

## 3. Into the castle

By hand: READY in the clone, START on the host. Straight to the hall:
```bash
unity command script eval --code "Session.Go(\"Hall\"); return true;"
```
Run this on both and compare; the same body may differ a little while it walks:
```bash
unity command script eval --code "var s = NetStage.Now; return s.Me.Who + \" ready \" + s.IsReady + \" partner \" + s.Partner.enabled + \" | \" + s.Bodies[0].transform.position + \" \" + s.Bodies[1].transform.position + \" | chain \" + s.Chain.IsOn + \" | \" + (s.Story == null ? \"no story\" : s.Story.State.Chapter + \" \" + s.Story.State.HostAt);"
```
Good: another `Me` on each, `partner False` on both. Then walk by hand in both windows and look:
- the other one glides, crouches, jumps, looks up and down;
- a door opened by one opens for the other, also when the guest does it; a locked one rattles;
- host character, friends, subtitles and chapter are the same.

## 4. Chain and tug

```bash
unity command script eval --code "NetStage.Now.Chain.Attach(); return true;"
unity command --instance <clone> script eval --code "return NetStage.Now.Chain.IsOn;"
unity command script eval --code "NetStage.Now.Chain.Tug(NetStage.Now.Me); return true;"
unity command --instance <clone> script eval --code "NetStage.Now.Chain.Tug(NetStage.Now.Me); return true;"
```
Good: each time only the other one is pulled, once, and both hear it. Wait a second between two tugs.

## 5. Leaving, coming back, coming late

Write down where the body of the guest is and which doors are open, then:
```bash
unity command --instance <clone> script eval --code "Session.Home(); return true;"
unity command script eval --code "return NetStage.Now.Partner.enabled;"      # true: the computer took it over
unity command --instance <clone> script eval --code "Session.Open().Join(\"127.0.0.1\"); return true;"
```
Good: the guest lands in the hall in the same body, where the computer had walked it, with the same open doors, chain and chapter.
Also press Tab on the host while the guest is away: the guest then comes back as the other one.
Also leave with the host: the guest goes to the menu, and the lobby says "The other computer is gone."
Coming late for the first time: only host, GO IN ALREADY, walk, and join after that.

## 6. A bad connection

```bash
unity command netcode.gameobjects.simulator            # the names of the options
unity command --instance <clone> netcode.gameobjects.simulator set <100 ms delay, 20 ms jitter, 3% loss>
```
Repeat 3 and 4. Bodies may be later, but may not jump. Both pulling at the same moment can cancel out; that is known.

## After

```bash
unity command console get --level error
unity command --instance <clone> console get --level error
unity command editor.playmode stop_scenario
```

## With a code

Only after the project is linked to Unity Cloud: `Session.HasCloud` is true.
```bash
unity command script eval --code "Session.Open().Host(true); return true;"
unity command script eval --code "return Session.Now.Invitation + \" \" + Session.Now.Problem;"
unity command --instance <clone> script eval --code "Session.Open().Join(\"<code>\"); return true;"
```
Then 2 to 5 again. Coming back after closing the window of the clone counts double here: the service must first forget the old guest.
