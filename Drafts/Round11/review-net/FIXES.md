# Fixes of the network path
On Merged with review/FIXES.md on it. The reasons are in REVIEW.md, with the same numbers.

## 1. A guest is stuck in the menu when the host goes away while the castle loads
`Assets/Scripts/Menu.cs`

OLD
```
        // The host went away while the gate opened.
```
NEW
```
        // A guest is taken along from here, but the host can still go away.
        while (!Session.Decides) yield return null;
```

## 2. Building only the hall takes Night out of the build
`Assets/Editor/HallScene.cs`

OLD
```
        EditorBuildSettings.scenes = new[] { "Assets/Scenes/Menu.unity", StartPath, ScenePath }.Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
```
NEW
```
        EditorBuildSettings.scenes = new[] { "Assets/Scenes/Menu.unity", StartPath, ScenePath }.Select(p => new EditorBuildSettingsScene(p, true)).Concat(EditorBuildSettings.scenes.Where(s => s.path == "Assets/Scenes/Night.unity")).ToArray();
```
