public static class Open
{
    public static void Scene(string name) => UnityEditor.SceneManagement.EditorSceneManager.OpenScene($"Assets/Scenes/{name}.unity");
}
