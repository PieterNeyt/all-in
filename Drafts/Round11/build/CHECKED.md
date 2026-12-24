# Works in the editor, breaks in a build: what was checked
On Merged (= the live scripts) of 24-12-2026, 11:50. Read, and compiled without UNITY_EDITOR as the players get it (0 errors). No build was made and nothing was started.

## Scenes
In: Menu (0), Night (1). Out: Start, Hall, Hunt, Castle, Dinner, Cellar, Below, Escape, Home (they were in the build list), and Arrival and Lineup (never were).
- The only call that loads a scene is LoadSceneAsync in Passage.cs, through Session.Go / Prepare / Take / Home or the name the host sends.
- From the menu and the lobby that name is always NightSave.Scene = "Night". The way back is always "Menu".
- Every other name is written out in seven scripts: Story, Evening, Intro, Dinner, CellarArrive, BelowArrive, EscapeScreen. By guid none of them is in Menu.unity or in any prefab. Story is in the hall, as a root that NightSetup throws away.
- Chapters.Next and ChaptersPage still know the old names; nothing in the menu uses them any more.
- ForFriends.Problem checks this again in the finished Night scene, because that did not exist yet: Night.unity of 11:44 is a copy of Hall, since NightSetup stopped at "Library has 0 places".
- Cellar, Escape and Home are the same file at the moment (copies of the hall). One more reason to leave them out.
- Leaving out Start also takes Opening.mp4 (182 MB) out of the build. All old voices stay (Resources/Voices, 54 MB in the last build), because Resources always goes along.

## Checked
| What | Outcome |
|---|---|
| Component without a file of its own name | 207 components, 7 without: BrightnessPage, TalkMeter, TalkVoice, DevLines, DevLamps, DevHold, DevCamera. No editor script puts one in a scene; they are only added while playing, and that works in a build. All of Night has its own file. ForFriends now looks in the prefabs too. |
| Film grain of the goggles | **PROBLEM**, see FIXES.md. Not a crash. |
| Other effects made while playing (vignette, colours, gamma) | Right: URP does not leave those out. |
| Shader.Find | Only DevShow, not for players. |
| Resources.Load | Net, Passage, fonts, lines, voices and the two Focus shaders are all in Resources. |
| Doorway.hlsl | Right: no keywords, so no variant can go missing. Room numbers are set in House.Awake, on the computer of the player. ClipDistance and user value are the same in a build. How it looks on another graphics card is not proven. |
| Variants of Clay | multi_compile everywhere, and Clay.mat and Blood.mat have instancing on, so those variants stay too. |
| Meshes read while playing (DemonPart) | Right: all 629 mesh files are readable. |
| Editor code in game scripts | Only Menu.Quit and DevMenu, both behind #if. NightHands and NightTour of the tests as well. |
| JsonUtility | All state, asks, RoomSpot and the kept game are [Serializable] with public fields. |
| Stripping | Mono without stripping: whole unused libraries were in the build of 0.5.0. Chapters reads Carried by reflection, fine. |
| Order of Awake | The Night scripts only use each other in Awake where DefaultExecutionOrder puts them in order. |
| Names of scenes over the line | Numbers of scenes come from the build and are the same for everybody with 0.6.0. A 0.5.0 is refused by its version. |

## Not a build problem, but it stops the release
- AgentScripts/hotfix.sh starts the players' exe with a size of 800x450, and Unity remembers that on this computer. Use exe.sh players.
- exe.sh solo and two do not work any more: ExeTour calls Menu.Go, which is gone, and walks the old chapters. night-exe.sh of the tests is the one to use.
