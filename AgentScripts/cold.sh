#!/bin/bash
# Makes the next play as cold as the first of the day: nothing loaded, every shader new on the graphics chip.
cd "$(dirname "$0")/.."
unity command --project-path . script eval --timeout 600 'UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single); UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(true); int n = 0; foreach (string id in UnityEditor.AssetDatabase.FindAssets("t:Shader", new[] { "Assets" })) { UnityEditor.AssetDatabase.ImportAsset(UnityEditor.AssetDatabase.GUIDToAssetPath(id), UnityEditor.ImportAssetOptions.ForceUpdate); n++; } return n;' </dev/null | head -5
