using UnityEngine;

public enum Ending { None, Home, Breakfast }

// How the last game ended. The menu remembers it.
public static class Endings
{
    const string Key = "Ending";

    public static Ending Last => (Ending)PlayerPrefs.GetInt(Key, 0);

    public static void Reach(Ending ending)
    {
        PlayerPrefs.SetInt(Key, (int)ending);
        PlayerPrefs.Save();
    }
}
